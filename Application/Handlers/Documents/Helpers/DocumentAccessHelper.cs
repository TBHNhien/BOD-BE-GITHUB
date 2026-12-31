using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;

namespace Application.Handlers.Documents.Helpers;

public static class DocumentAccessHelper
{
    public static DocumentAccessLevel GetUserMaxLevel(ICurrentUserService currentUser)
    {
        if (currentUser.IsSuperAdministrator) return DocumentAccessLevel.SUPER_ADMIN;
        if (currentUser.IsAdmin) return DocumentAccessLevel.ADMIN;
        if (currentUser.IsManager) return DocumentAccessLevel.MANAGER;
        return DocumentAccessLevel.ALL;
    }

    public static Dictionary<ulong, DocumentAccessLevel> ComputeEffectiveLevels(IReadOnlyList<DocumentFolder> allFolders)
    {
        var byId = allFolders.ToDictionary(x => x.Id);
        var memo = new Dictionary<ulong, DocumentAccessLevel>(allFolders.Count);

        foreach (var folder in allFolders)
            ResolveLevel(folder.Id, byId, memo, []);

        return memo;
    }

    private static DocumentAccessLevel ResolveLevel(
        ulong folderId,
        IReadOnlyDictionary<ulong, DocumentFolder> byId,
        Dictionary<ulong, DocumentAccessLevel> memo,
        HashSet<ulong> visiting)
    {
        if (memo.TryGetValue(folderId, out var cached))
            return cached;

        if (!byId.TryGetValue(folderId, out var folder))
            return DocumentAccessLevel.ALL;

        if (!visiting.Add(folderId))
            return folder.AccessLevel;

        var effective = folder.AccessLevel;
        if (folder.ParentId.HasValue && byId.ContainsKey(folder.ParentId.Value))
        {
            var parentLevel = ResolveLevel(folder.ParentId.Value, byId, memo, visiting);
            if ((int)parentLevel > (int)effective)
                effective = parentLevel;
        }

        visiting.Remove(folderId);
        memo[folderId] = effective;
        return effective;
    }

    /// <summary>Each folder's own language, or the one of its nearest tagged ancestor.</summary>
    public static Dictionary<ulong, DocumentLanguage> ComputeEffectiveLanguages(IReadOnlyList<DocumentFolder> allFolders)
    {
        var byId = allFolders.ToDictionary(x => x.Id);
        return allFolders.ToDictionary(x => x.Id, folder =>
        {
            var visited = new HashSet<ulong>();
            var current = folder;
            while (current.Language == DocumentLanguage.NONE
                && visited.Add(current.Id)
                && current.ParentId.HasValue
                && byId.TryGetValue(current.ParentId.Value, out var parent))
            {
                current = parent;
            }
            return current.Language;
        });
    }

    public static HashSet<ulong> GetAccessibleFolderIds(
        IReadOnlyList<DocumentFolder> allFolders,
        DocumentAccessLevel userMaxLevel,
        bool activeOnly = false)
    {
        var effectiveLevels = ComputeEffectiveLevels(allFolders);
        var byId = allFolders.ToDictionary(x => x.Id);
        var result = new HashSet<ulong>();

        foreach (var folder in allFolders)
        {
            if (!effectiveLevels.TryGetValue(folder.Id, out var eff) || !userMaxLevel.CanAccess(eff))
                continue;

            if (activeOnly && !IsChainActive(folder, byId))
                continue;

            result.Add(folder.Id);
        }

        return result;
    }

    private static bool IsChainActive(DocumentFolder folder, IReadOnlyDictionary<ulong, DocumentFolder> byId)
    {
        var visited = new HashSet<ulong>();
        var current = folder;
        while (current != null)
        {
            if (!current.IsActive) return false;
            if (!visited.Add(current.Id)) break;
            if (!current.ParentId.HasValue || !byId.TryGetValue(current.ParentId.Value, out current))
                break;
        }
        return true;
    }

    public static HashSet<ulong> GetSubtreeFolderIds(
        IReadOnlyList<DocumentFolder> allFolders,
        ulong rootFolderId,
        HashSet<ulong> accessibleFolderIds)
    {
        var result = new HashSet<ulong>();
        if (!accessibleFolderIds.Contains(rootFolderId))
            return result;

        var childrenLookup = allFolders
            .Where(f => f.ParentId.HasValue && accessibleFolderIds.Contains(f.Id))
            .ToLookup(f => f.ParentId!.Value, f => f.Id);

        var queue = new Queue<ulong>();
        queue.Enqueue(rootFolderId);
        result.Add(rootFolderId);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var childId in childrenLookup[current])
            {
                if (result.Add(childId))
                    queue.Enqueue(childId);
            }
        }

        return result;
    }

    public static bool WouldCreateCycle(IReadOnlyList<DocumentFolder> allFolders, ulong folderId, ulong newParentId)
    {
        if (folderId == newParentId) return true;
        var byId = allFolders.ToDictionary(x => x.Id);
        var visited = new HashSet<ulong> { folderId };
        ulong? cursor = newParentId;

        while (cursor.HasValue)
        {
            if (!visited.Add(cursor.Value))
                return true;
            if (!byId.TryGetValue(cursor.Value, out var parent))
                break;
            cursor = parent.ParentId;
        }

        return false;
    }
}
