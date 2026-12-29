using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Application.Common.Constants;
using Application.Handlers.CrmCustomers.Queries.GetCrmCustomerPortfolio;
using Application.Interfaces.Services;
using Application.Interfaces.Services.AiChat;
using Application.Interfaces.Services.Mcp;
using Infrastructure.EntityFrameworkCore;
using Infrastructure.Services.Mcp;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.AiChat;

/// <summary>
/// BOD Sales tools ("AI hỗ trợ BOD Sales"): a customer's Account Data from CRM, the Mebisoft Solution Standards from the
/// company library synced from SharePoint (its folder tree) with the subscription packages, and passage search
/// in that library. Each tool re-checks the caller's policies.
/// </summary>
public sealed class AiSalesToolExecutor(
    MebiCoreDbContext db,
    ICrmQueryService crmQueryService,
    AiKnowledgeService knowledgeService)
{
    public const string SearchCustomersTool = "search_customers";
    public const string GetCustomerProfileTool = "get_customer_profile";
    public const string GetSolutionCatalogTool = "get_solution_catalog";
    public const string SearchKnowledgeTool = "search_knowledge";

    private const int MaxCatalogDocuments = 300;
    private const string LibraryAccessDenied = "Access denied: requires Ai.ReadCompanyDocument and Document.Read or Document.ReadAll.";

    // Vietnamese stays readable: as \uXXXX escapes a passage would cost the model several times the tokens.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    public bool Handles(string toolName) =>
        toolName is SearchCustomersTool or GetCustomerProfileTool or GetSolutionCatalogTool or SearchKnowledgeTool;

    public IEnumerable<AiToolDefinition> GetToolDefinitions(McpCallerPermissions caller)
    {
        if (caller.Has(Permissions.CrmCustomer.ReadAll) || caller.Has(Permissions.CrmLead.ReadAll))
        {
            yield return new AiToolDefinition(
                SearchCustomersTool,
                "Find BOD customers (CRM partners) and leads by company name, contact person, phone, email, tax code or need, optionally by industry. Returns partnerId and leadId for get_customer_profile. Use it first when the user names customers or uploads a customer list.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        query = new { type = "string", description = "One of: part of the company name, of the contact person's name, phone, email, tax code or need. Omit to list recent ones." },
                        industry = new { type = "string", description = "Optional industry name or code." },
                        type = new { type = "string", @enum = new[] { "all", "customer", "lead" }, description = "Default all." },
                        limit = new { type = "integer", minimum = 1, maximum = 20, description = "Maximum results per type (default 10)." }
                    }
                });
        }

        if (caller.Has(Permissions.CrmCustomer.Read) || caller.Has(Permissions.CrmLead.Read))
        {
            yield return new AiToolDefinition(
                GetCustomerProfileTool,
                "Account Data of one customer (partnerId) or lead (leadId): profile, industries, contact, needs, the Mebisoft software already in use (SaaS products and subscriptions, delivered projects), opportunities with their stage, and scenarioHint: upsell when they already use Mebisoft software, roadmap otherwise. Either way the next thing to do is a solution in steps. softwareInUse is never proposed again: the steps connect to it.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        partnerId = new { type = "integer", description = "Customer id from search_customers." },
                        leadId = new { type = "integer", description = "Lead id from search_customers." }
                    }
                });
        }

        if (!knowledgeService.CanReadLibrary(caller))
            yield break;

        yield return new AiToolDefinition(
            GetSolutionCatalogTool,
            "Mebisoft Solution Standards from the company document library synced from SharePoint: the folder tree (solution groups by industry, their subsystems and how they connect, features, product sheets, capability profiles, quotes), each document with its documentId for attachments, plus the documents uploaded to each product (productDocuments) and the subscription packages with prices. A folder or product has no step of its own: the steps belong to the solution you make from it. Call it once before matching needs to solutions.",
            new
            {
                type = "object",
                properties = new
                {
                    folder = new { type = "string", description = "Optional folder name or path: show only that branch." },
                    includeDocuments = new { type = "boolean", description = "List the documents of each folder (default true)." }
                }
            });

        yield return new AiToolDefinition(
            SearchKnowledgeTool,
            "Search inside the company document library (SharePoint) for the passages that answer a need, e.g. 'chatbot for an online shop' or 'kết nối CRM với kho dữ liệu'. Returns the best passages with their documentId and folder. Much faster than reading whole files: use get_document_file only when a passage is not enough.",
            new
            {
                type = "object",
                required = new[] { "query" },
                properties = new
                {
                    query = new { type = "string", description = "The need or question, in the customer's words." },
                    folder = new { type = "string", description = "Optional folder name or path to search in." },
                    limit = new { type = "integer", minimum = 1, maximum = 12, description = "Maximum passages (default 8)." }
                }
            });
    }

    public async Task<AiToolExecutionResult> ExecuteAsync(
        McpCallerPermissions caller,
        string toolName,
        string? argumentsJson,
        CancellationToken cancellationToken)
    {
        JsonObject args;
        try
        {
            args = string.IsNullOrWhiteSpace(argumentsJson)
                ? new JsonObject()
                : JsonNode.Parse(argumentsJson) as JsonObject ?? new JsonObject();
        }
        catch (JsonException)
        {
            return Error("Invalid tool arguments JSON.");
        }

        return toolName switch
        {
            SearchCustomersTool => await SearchCustomersAsync(caller, args, cancellationToken),
            GetCustomerProfileTool => await GetCustomerProfileAsync(caller, args, cancellationToken),
            GetSolutionCatalogTool => await GetSolutionCatalogAsync(caller, args, cancellationToken),
            SearchKnowledgeTool => await SearchKnowledgeAsync(caller, args, cancellationToken),
            _ => Error($"Unknown tool: {toolName}")
        };
    }

    private async Task<AiToolExecutionResult> SearchCustomersAsync(
        McpCallerPermissions caller,
        JsonObject args,
        CancellationToken cancellationToken)
    {
        var term = AiDocumentToolExecutor.GetString(args, "query");
        var industry = AiDocumentToolExecutor.GetString(args, "industry");
        var type = (AiDocumentToolExecutor.GetString(args, "type") ?? "all").ToLowerInvariant();
        var limit = Math.Clamp(AiDocumentToolExecutor.GetInt(args, "limit") ?? 10, 1, 20);
        var wantCustomers = type is "all" or "customer";
        var wantLeads = type is "all" or "lead";

        if (wantCustomers && !wantLeads && !caller.Has(Permissions.CrmCustomer.ReadAll))
            return Error("Access denied: requires CrmCustomer.ReadAll.");
        if (wantLeads && !wantCustomers && !caller.Has(Permissions.CrmLead.ReadAll))
            return Error("Access denied: requires CrmLead.ReadAll.");

        List<ulong>? industryIds = null;
        if (!string.IsNullOrWhiteSpace(industry))
        {
            var pattern = LikePattern(industry);
            industryIds = await db.Industries.AsNoTracking()
                .Where(i => EF.Functions.ILike(i.Name, pattern) || EF.Functions.ILike(i.Code, pattern))
                .Select(i => i.Id)
                .ToListAsync(cancellationToken);
            if (industryIds.Count == 0)
                return Ok(new { customers = Array.Empty<object>(), leads = Array.Empty<object>(), note = $"No industry matches '{industry}'." });
        }

        var found = 0;
        object? customers = null;
        if (wantCustomers && caller.Has(Permissions.CrmCustomer.ReadAll))
        {
            var portfolio = await crmQueryService.GetCustomerPortfolioAsync(new GetCrmCustomerPortfolioQuery
            {
                Q = term,
                IndustryId = industryIds?.FirstOrDefault(),
                Page = 1,
                PageSize = limit
            }, searchContacts: true, cancellationToken);

            found += portfolio.Customers.Items.Count;
            customers = portfolio.Customers.Items.Select(c => new
            {
                partnerId = c.Id,
                c.Code,
                c.Name,
                c.IsCustomer,
                c.PartnerType,
                c.Status,
                industries = c.Industries.Select(i => i.Name),
                province = c.ProvinceName,
                c.RepresentativeName,
                c.Email,
                c.Phone,
                owner = c.OwnerName,
                c.ProjectCount,
                c.SaasProductCount,
                c.OpenOpportunityCount
            }).ToList();
        }

        object? leads = null;
        if (wantLeads && caller.Has(Permissions.CrmLead.ReadAll))
        {
            var query = db.CrmLeads.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(term))
            {
                var pattern = LikePattern(term);
                query = query.Where(l =>
                    EF.Functions.ILike(l.CompanyName, pattern) ||
                    EF.Functions.ILike(l.Code, pattern) ||
                    EF.Functions.ILike(l.NeedDescription, pattern) ||
                    (l.Name != null && EF.Functions.ILike(l.Name, pattern)) ||
                    (l.ContactName != null && EF.Functions.ILike(l.ContactName, pattern)) ||
                    (l.Email != null && EF.Functions.ILike(l.Email, pattern)) ||
                    (l.Phone != null && EF.Functions.ILike(l.Phone, pattern)));
            }

            if (industryIds is not null)
            {
                query = query.Where(l =>
                    (l.IndustryId != null && industryIds.Contains(l.IndustryId.Value)) ||
                    l.LeadIndustries.Any(li => industryIds.Contains(li.IndustryId)));
            }

            var rows = await query
                .OrderByDescending(l => l.CreatedAt)
                .Take(limit)
                .Select(l => new
                {
                    l.Id,
                    l.Code,
                    l.CompanyName,
                    l.Name,
                    l.ContactName,
                    l.Email,
                    l.Phone,
                    l.NeedDescription,
                    l.Priority,
                    l.Status,
                    l.Source,
                    l.PartnerId,
                    Industries = l.LeadIndustries.Select(li => li.Industry.Name).ToList(),
                    OwnerLastName = l.OwnerUser == null ? null : l.OwnerUser.LastName,
                    OwnerFirstName = l.OwnerUser == null ? null : l.OwnerUser.FirstName
                })
                .ToListAsync(cancellationToken);

            found += rows.Count;
            leads = rows.Select(l => new
            {
                leadId = l.Id,
                l.Code,
                l.CompanyName,
                l.Name,
                l.ContactName,
                l.Email,
                l.Phone,
                need = Clip(l.NeedDescription, 300),
                l.Priority,
                l.Status,
                l.Source,
                l.Industries,
                convertedToPartnerId = l.PartnerId,
                owner = FullName(l.OwnerLastName, l.OwnerFirstName)
            }).ToList();
        }

        if (found == 0 && !string.IsNullOrWhiteSpace(term))
        {
            return Ok(new
            {
                customers,
                leads,
                note = "No match in the CRM. Try the company name and the person's name if you have not yet. If the user's message is about a person or company outside Mebisoft, then look them up on the internet in this same turn."
            });
        }

        return Ok(new { customers, leads });
    }

    private async Task<AiToolExecutionResult> GetCustomerProfileAsync(
        McpCallerPermissions caller,
        JsonObject args,
        CancellationToken cancellationToken)
    {
        var partnerId = AiDocumentToolExecutor.GetUlong(args, "partnerId");
        var leadId = AiDocumentToolExecutor.GetUlong(args, "leadId");

        if (partnerId is > 0)
        {
            if (!caller.Has(Permissions.CrmCustomer.Read))
                return Error("Access denied: requires CrmCustomer.Read.");

            var customer = await crmQueryService.GetCustomer360Async(partnerId.Value, cancellationToken);
            if (customer is null)
                return Error($"Customer {partnerId} not found.");

            var subscriptions = caller.Has(Permissions.SaasSubscription.ReadAll)
                ? await db.SaasSubscriptions.AsNoTracking()
                    .Where(s => s.PartnerId == customer.Id)
                    .OrderByDescending(s => s.StartDate)
                    .Take(30)
                    .Select(s => new
                    {
                        s.ProductId,
                        s.ProductName,
                        package = s.SaasCategory == null ? null : s.SaasCategory.Name,
                        s.PlanTier,
                        s.BillingCycle,
                        s.Status,
                        s.StartDate,
                        s.EndDate,
                        s.AccountCount
                    })
                    .ToListAsync(cancellationToken)
                : null;

            var needs = customer.Opportunities
                .Where(o => !string.IsNullOrWhiteSpace(o.NeedDescription) || !string.IsNullOrWhiteSpace(o.NeedDescriptionLabel))
                .Select(o => new { from = "opportunity", name = o.Name, need = o.NeedDescriptionLabel ?? o.NeedDescription, status = o.StageLabel })
                .Concat(customer.Leads
                    .Where(l => !string.IsNullOrWhiteSpace(l.NeedDescription))
                    .Select(l => new { from = "lead", name = l.CompanyName, need = (string?)l.NeedDescription, status = l.Status }))
                .ToList();
            var usesMebisoft = customer.SaasProducts.Count > 0 || customer.Projects.Count > 0;

            return Ok(new
            {
                type = "customer",
                partnerId = customer.Id,
                customer.Code,
                customer.Name,
                customer.IsCustomer,
                customer.PartnerType,
                customer.Status,
                customer.TaxCode,
                industries = customer.Industries.Select(i => i.Name),
                province = customer.ProvinceName,
                customer.Address,
                representativeName = customer.RepresentativeName,
                contact = new { email = customer.Email, phone = customer.Phone },
                contacts = customer.Contacts.Select(c => new { c.Id, c.Name, c.Title, c.Phone, c.Email }),
                owner = customer.OwnerName,
                customer.OnboardedDate,
                customer.Notes,
                needs,
                softwareInUse = new
                {
                    saasProducts = customer.SaasProducts.Select(p => new { p.ProductId, p.Code, p.Name, p.PricingModel, p.Status, p.RelationType }),
                    subscriptions,
                    projects = customer.Projects.Select(p => new { p.ProjectId, p.Code, p.Name, p.Status, p.RelationType, p.StartDate, p.PlannedEndDate })
                },
                opportunities = customer.Opportunities.Select(o => new
                {
                    o.Id,
                    o.Code,
                    o.Name,
                    o.OpportunityType,
                    stage = o.StageLabel,
                    o.ExpectedValue,
                    o.Probability,
                    o.ExpectedCloseDate,
                    o.ClosedAt,
                    need = o.NeedDescriptionLabel ?? o.NeedDescription
                }),
                leads = customer.Leads.Select(l => new { l.Id, l.Code, l.CompanyName, l.NeedDescription, l.Priority, l.Status, l.CreatedAt, l.ConvertedAt }),
                revenue = customer.RevenueSummary,
                scenarioHint = usesMebisoft ? "upsell" : "roadmap",
                scenarioNote = usesMebisoft
                    ? "Already uses Mebisoft software: Step 1 answers the need and connects to what they have; never propose that software again. Steps 2 and 3 only when something fits."
                    : "No Mebisoft software yet: Step 1 covers the needs with the subsystems they require. Steps 2 and 3 only when something fits."
            });
        }

        if (leadId is > 0)
        {
            if (!caller.Has(Permissions.CrmLead.Read))
                return Error("Access denied: requires CrmLead.Read.");

            var lead = await db.CrmLeads.AsNoTracking()
                .Where(l => l.Id == leadId.Value)
                .Select(l => new
                {
                    l.Id,
                    l.Code,
                    l.CompanyName,
                    l.Name,
                    l.ContactName,
                    l.Email,
                    l.Phone,
                    l.Source,
                    l.NeedDescription,
                    l.Priority,
                    l.Status,
                    l.Notes,
                    l.CreatedAt,
                    l.ConvertedAt,
                    l.PartnerId,
                    PrimaryIndustry = l.Industry == null ? null : l.Industry.Name,
                    Industries = l.LeadIndustries.Select(li => li.Industry.Name).ToList(),
                    OwnerLastName = l.OwnerUser == null ? null : l.OwnerUser.LastName,
                    OwnerFirstName = l.OwnerUser == null ? null : l.OwnerUser.FirstName,
                    Opportunities = l.Opportunities
                        .Select(o => new { o.Id, o.Code, o.Name, o.OpportunityType, o.Stage, o.ExpectedValue, o.Probability, o.ExpectedCloseDate, o.NeedDescription })
                        .ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);
            if (lead is null)
                return Error($"Lead {leadId} not found.");

            var industries = lead.Industries.ToList();
            if (lead.PrimaryIndustry is not null && !industries.Contains(lead.PrimaryIndustry))
                industries.Insert(0, lead.PrimaryIndustry);

            return Ok(new
            {
                type = "lead",
                leadId = lead.Id,
                lead.Code,
                lead.CompanyName,
                lead.Name,
                industries,
                contact = new { name = lead.ContactName, email = lead.Email, phone = lead.Phone },
                owner = FullName(lead.OwnerLastName, lead.OwnerFirstName),
                lead.Source,
                lead.Priority,
                lead.Status,
                need = lead.NeedDescription,
                lead.Notes,
                lead.CreatedAt,
                lead.ConvertedAt,
                opportunities = lead.Opportunities,
                convertedToPartnerId = lead.PartnerId,
                scenarioHint = "roadmap",
                scenarioNote = lead.PartnerId is null
                    ? "A lead has no Mebisoft software on record: Step 1 covers the needs with the subsystems they require. Check the notes for systems they already use, which the steps connect to."
                    : $"This lead became customer partnerId {lead.PartnerId}: call get_customer_profile with it to see the software they use."
            });
        }

        return Error("Provide partnerId or leadId from search_customers.");
    }

    private async Task<AiToolExecutionResult> GetSolutionCatalogAsync(
        McpCallerPermissions caller,
        JsonObject args,
        CancellationToken cancellationToken)
    {
        var library = await knowledgeService.LoadLibraryAsync(caller, cancellationToken);
        if (library is null)
            return Error(LibraryAccessDenied);

        var folderTerm = AiDocumentToolExecutor.GetString(args, "folder");
        var includeDocuments = !args.TryGetPropertyValue("includeDocuments", out var includeNode) ||
                               includeNode is not JsonValue includeValue ||
                               !includeValue.TryGetValue<bool>(out var include) ||
                               include;

        var folderIds = library.Folders.Select(f => f.Id).ToHashSet();
        var childrenByParent = library.Folders
            .Where(f => f.ParentId is not null && folderIds.Contains(f.ParentId.Value))
            .GroupBy(f => f.ParentId!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());
        var documentsByFolder = library.Documents
            .GroupBy(d => d.FolderId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var roots = library.Folders.Where(f => f.ParentId is null || !folderIds.Contains(f.ParentId.Value)).ToList();
        string? note = null;
        if (!string.IsNullOrWhiteSpace(folderTerm))
        {
            var matches = library.Folders
                .Where(f => f.Path.Contains(folderTerm, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (matches.Count == 0)
            {
                note = $"No folder is named like '{folderTerm}'. This does not mean the library is empty: it has {library.Documents.Count} documents. " +
                       $"Call again without folder, or with one of: {string.Join("; ", roots.Select(f => f.Name).Take(30))}.";
            }

            var matchIds = matches.Select(f => f.Id).ToHashSet();
            roots = matches.Where(f => f.ParentId is null || !matchIds.Contains(f.ParentId.Value)).ToList();
        }

        var totals = new Dictionary<ulong, int>();
        int CountDocuments(LibraryFolder folder)
        {
            if (totals.TryGetValue(folder.Id, out var known))
                return known;
            var total = documentsByFolder.GetValueOrDefault(folder.Id)?.Count ?? 0;
            total += childrenByParent.GetValueOrDefault(folder.Id)?.Sum(CountDocuments) ?? 0;
            totals[folder.Id] = total;
            return total;
        }

        var listed = 0;
        var truncated = false;
        object Node(LibraryFolder folder)
        {
            object[]? documents = null;
            if (includeDocuments)
            {
                var all = documentsByFolder.GetValueOrDefault(folder.Id) ?? [];
                var shown = all.Take(Math.Max(0, MaxCatalogDocuments - listed)).ToList();
                listed += shown.Count;
                truncated |= shown.Count < all.Count;
                documents = shown.Select(d => (object)new
                {
                    source = "company",
                    documentId = d.Id,
                    d.Title,
                    d.FileType,
                    sizeKb = SizeKb(d.SizeBytes),
                    summary = Clip(d.Summary, 200),
                    d.UpdatedAt,
                    webUrl = d.WebUrl
                }).ToArray();
            }

            return new
            {
                folderId = folder.Id,
                folder.Name,
                folder.Path,
                folder.Description,
                documentCount = CountDocuments(folder),
                documents,
                subfolders = (childrenByParent.GetValueOrDefault(folder.Id) ?? []).Select(Node).ToArray()
            };
        }

        var tree = roots.Select(Node).ToList();
        var productDocuments = includeDocuments && ProductMcpDocumentSource.MayRead(caller)
            ? await LoadProductDocumentsAsync(cancellationToken)
            : null;

        object? subscriptionPackages = null;
        if (caller.Has(Permissions.SaasCategory.ReadAll) || caller.Has(Permissions.Product.ReadAll))
        {
            var packages = await db.SaasCategories.AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.Product.Name).ThenBy(c => c.SortOrder)
                .Select(c => new
                {
                    c.ProductId,
                    ProductName = c.Product.Name,
                    ProductCode = c.Product.Code,
                    c.Product.PricingModel,
                    ProductDescription = c.Product.Description,
                    c.Code,
                    c.Name,
                    c.Description,
                    c.Price,
                    c.BillingCycle
                })
                .ToListAsync(cancellationToken);

            subscriptionPackages = packages
                .GroupBy(p => new { p.ProductId, p.ProductName, p.ProductCode, p.PricingModel, p.ProductDescription })
                .Select(g => new
                {
                    productId = g.Key.ProductId,
                    product = g.Key.ProductName,
                    code = g.Key.ProductCode,
                    pricingModel = g.Key.PricingModel,
                    description = Clip(g.Key.ProductDescription, 300),
                    packages = g.Select(p => new { p.Code, p.Name, description = Clip(p.Description, 200), p.Price, p.BillingCycle })
                })
                .ToList();
        }

        return Ok(new
        {
            steps = "A folder or product has no step of its own. The steps belong to one customer's solution: Step 1 = the subsystems that meet their requirements and the role of each; Step 2 = the first expansion after it, with its benefits; Step 3 = the next one. Steps 2 and 3 only when something here fits.",
            folders = tree,
            note,
            totalDocuments = library.Documents.Count,
            documentsListed = listed,
            truncated,
            productDocuments,
            subscriptionPackages,
            knowledgeSearch = new
            {
                available = knowledgeService.CanSearchPassages,
                indexedDocuments = library.Documents.Count(d => d.IndexId is not null),
                totalDocuments = library.Documents.Count
            }
        });
    }

    /// <summary>The documents uploaded to each product. A subsystem sold as a product often has its specification only here.</summary>
    private async Task<object> LoadProductDocumentsAsync(CancellationToken cancellationToken)
    {
        var rows = await ProductMcpDocumentSource.OpenToAi(db)
            .OrderBy(d => d.Product.Name).ThenBy(d => d.Type).ThenByDescending(d => d.DocumentDate).ThenByDescending(d => d.Id)
            .Take(MaxCatalogDocuments)
            .Select(d => new
            {
                d.Id,
                d.ProductId,
                ProductCode = d.Product.Code,
                ProductName = d.Product.Name,
                d.DisplayName,
                d.Type,
                d.Notes,
                d.FileAttachmentId,
                d.File.FileName,
                d.File.Size
            })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(d => new { d.ProductId, d.ProductCode, d.ProductName })
            .Select(g => new
            {
                productId = g.Key.ProductId,
                product = g.Key.ProductName,
                code = g.Key.ProductCode,
                documents = g.Select(d => new
                {
                    source = ProductMcpDocumentSource.Key,
                    documentId = d.Id,
                    title = d.DisplayName,
                    type = d.Type,
                    fileType = ProductMcpDocumentSource.FileTypeOf(d.FileName),
                    sizeKb = SizeKb(d.Size),
                    summary = Clip(d.Notes, 200),
                    webUrl = ProductMcpDocumentSource.DownloadPath(d.ProductId, d.FileAttachmentId)
                })
            })
            .ToList();
    }

    private async Task<AiToolExecutionResult> SearchKnowledgeAsync(
        McpCallerPermissions caller,
        JsonObject args,
        CancellationToken cancellationToken)
    {
        if (!knowledgeService.CanReadLibrary(caller))
            return Error(LibraryAccessDenied);

        var query = AiDocumentToolExecutor.GetString(args, "query");
        if (string.IsNullOrWhiteSpace(query))
            return Error("query is required.");

        var result = await knowledgeService.SearchAsync(
            caller,
            query,
            AiDocumentToolExecutor.GetString(args, "folder"),
            AiDocumentToolExecutor.GetInt(args, "limit") ?? 8,
            cancellationToken);

        return Ok(new
        {
            mode = result.Mode,
            indexedDocuments = result.IndexedDocuments,
            totalReturned = result.Hits.Count,
            results = result.Hits.Select(h => new
            {
                source = "company",
                documentId = h.DocumentId,
                h.Title,
                h.FolderPath,
                h.FileName,
                h.FileType,
                score = Math.Round(h.Score, 4),
                passage = h.Snippet,
                webUrl = h.WebUrl
            }),
            note = result.Note
        });
    }

    private static string LikePattern(string term) =>
        $"%{term.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";

    private static string? Clip(string? text, int max) =>
        text is null || text.Length <= max ? text : text[..max] + "…";

    /// <summary>Rounded up, or null when the size is not on record.</summary>
    private static long? SizeKb(long bytes) => bytes > 0 ? (bytes + 1023) / 1024 : null;

    private static string? FullName(string? lastName, string? firstName) =>
        $"{lastName} {firstName}".Trim() is { Length: > 0 } name ? name : null;

    private static AiToolExecutionResult Ok(object payload) => new(JsonSerializer.Serialize(payload, JsonOptions));

    private static AiToolExecutionResult Error(string error) => Ok(new { error });
}
