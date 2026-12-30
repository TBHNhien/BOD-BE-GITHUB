# Ngữ cảnh dự án Source-BOD

**Đối chiếu mã nguồn ngày 01/12/2026** · nhánh `update/project`, gồm thay đổi Project Base trong workspace. Solution `CoreApi.sln` là backend **ASP.NET Core Minimal API trên .NET 10**, tổ chức theo **Clean Architecture** với bốn project. Tên `CoreApi` và `MebiCore` còn xuất hiện trong tên solution, DbContext và cấu hình. Backend có nền tảng tài khoản, xác thực, phân quyền, danh mục địa chỉ và các chức năng dùng chung. BOD Dashboard có API quản lý dự án, sản phẩm, lĩnh vực, đối tác và dashboard điều hành. Dùng Products làm mẫu tổ chức thư mục cho use case mới và chọn mẫu nghiệp vụ ở mục 5.

## 1. Cấu trúc và hướng phụ thuộc

| Project | Trách nhiệm và vị trí code |
| --- | --- |
| `Domain` | `Entities/System` chứa user, role, nhóm, quyền, OTP, file, cấu hình, thông báo và địa chỉ. `Entities/Business` chứa entity BOD Dashboard. `Entities/Base` định nghĩa ID, thông tin tạo/sửa và soft delete. `Enums` và `Exceptions` chứa kiểu dữ liệu và lỗi dùng chung. `ApplicationUser`, `ApplicationRole` và `ApplicationUserRole` kế thừa các kiểu ASP.NET Core Identity. |
| `Application` | `Handlers/<TínhNăng>` chứa request, command/query handler, DTO và validator. `Interfaces/Repositories`, `Interfaces/Services`, `Interfaces/Persistence` là các hợp đồng để handler dùng qua DI. `Common` chứa `AppResponse`, validation behavior, phân trang, Mapster, mã quyền và resource tiếng Việt/Anh. `Jobs` và `Consumers/Queue` chứa tác vụ nền. |
| `Infrastructure` | `EntityFrameworkCore` chứa `MebiCoreDbContext`, resolver và unit of work. `Configurations/System` và `Configurations/Business` chứa mapping EF Core, `Repositories` triển khai đọc/ghi, `Migrations` quản lý schema. `Security` và `Services` chứa triển khai xác thực, RBAC, cache, Dapper, file, mail và các adapter bên ngoài. |
| `WebApi` | Host và composition root. `Program.cs` và `ConfigureServices.cs` đăng ký DI, cấu hình middleware và khởi động. `Endpoints` chứa Minimal API theo module, `Extensions` đăng ký endpoint và chuyển response thành HTTP result. `Services`, `Middlewares`, `Hubs`, `SignalR` xử lý ngữ cảnh HTTP và realtime. `SeedData` và `EmailTemplates` là tài nguyên runtime. |

Hướng tham chiếu project là `Application → Domain`, `Infrastructure → Application, Domain` và `WebApi → Application, Infrastructure, Domain`. Các tham chiếu thực nằm trong từng `.csproj`. [`CoreApi.sln`](CoreApi.sln)

```text
Source-BOD/
├── CoreApi.sln
├── Domain/
│   ├── Entities/Base/
│   ├── Entities/Business/
│   ├── Entities/System/
│   ├── Enums/
│   └── Exceptions/
├── Application/
│   ├── Common/                 # Configs, Models, Behaviors, Resources, Helpers, Constants...
│   ├── Handlers/
│   │   ├── Auth/               # Commands và Validators, một số handler nằm cùng file request
│   │   ├── Users/              # Commands, Queries và Validators
│   │   ├── Products/           # Commands/<UseCase>, Queries/<UseCase> và DTOs
│   │   ├── Projects/            # Dự án, tiến độ, tài chính và các liên kết
│   │   ├── Dashboard/           # Tổng quan và danh mục dự án điều hành
│   │   ├── Industries/
│   │   ├── Partners/
│   │   ├── Roles/
│   │   ├── UserGroups/
│   │   ├── Addresses/
│   │   ├── FileAttachments/
│   │   ├── Notifications/
│   │   ├── Common/
│   │   ├── Seeders/
│   │   └── AuditLogs/
│   ├── Interfaces/             # Repositories, Services, Persistence, Paginate
│   ├── Consumers/Queue/
│   ├── Jobs/
│   ├── ConfigureServices.cs
│   └── MassTransitConfiguration.cs
├── Infrastructure/
│   ├── Configurations/Business/
│   ├── Configurations/System/
│   ├── EntityFrameworkCore/
│   ├── Repositories/           # Business, System và BaseRepository
│   ├── Services/
│   ├── Security/Authorization/
│   ├── Migrations/
│   ├── Interceptors/
│   ├── Common/
│   ├── Paginate/
│   └── Scripts/
└── WebApi/
    ├── Endpoints/
    ├── Extensions/
    ├── Middlewares/
    ├── Services/
    ├── Hubs/
    ├── SignalR/
    ├── SeedData/
    ├── EmailTemplates/
    ├── Assets/
    ├── Properties/launchSettings.json
    ├── Program.cs
    ├── ConfigureServices.cs
    ├── appsettings*.json
    └── Dockerfile
```

Các thư viện chính đang tham chiếu gồm EF Core/Npgsql provider `10.0.1`, Npgsql `10.0.2`, OpenIddict `7.5.0`, MediatR `12.5.0`, FluentValidation `12.1.1`, Mapster `7.4.0`, Dapper `2.1.66`, MassTransit `8.5.7`, Quartz `3.15.1`, Scalar `2.14.11`, ClosedXML `0.105.0` và ImageSharp `3.1.12`. `Infrastructure/Services/ExcelService.cs` dùng ClosedXML. Các `.csproj` là nguồn đối chiếu phiên bản khi nâng dependency. Bốn project đều target `net10.0`, bật nullable và implicit usings. [Application.csproj](Application/Application.csproj) · [Infrastructure.csproj](Infrastructure/Infrastructure.csproj) · [WebApi.csproj](WebApi/WebApi.csproj)

### Tổ chức use case MediatR

Mỗi use case mới mặc định có **ba file riêng cùng thư mục và namespace**. Đặt thao tác ghi trong `Application/Handlers/<Module>/Commands/<UseCase>` và thao tác đọc trong `Application/Handlers/<Module>/Queries/<UseCase>`. Quy ước và ngoại lệ nằm ở mục 9 của skill `source-bod-conventions`.

| Thư mục ví dụ trong Products | Ba file |
| --- | --- |
| [Commands/CreateProduct](Application/Handlers/Products/Commands/CreateProduct) | `CreateProductCommand.cs`, `CreateProductCommandHandler.cs`, `CreateProductCommandValidator.cs` |
| [Queries/GetProducts](Application/Handlers/Products/Queries/GetProducts) | `GetProductsQuery.cs`, `GetProductsQueryHandler.cs`, `GetProductsQueryValidator.cs` |

`UpdateProduct`, `DeleteProduct` và `GetProductDetails` theo cùng mẫu. DTO dùng chung nằm trong `DTOs` của module. Ví dụ ngoại lệ là query không có input cần kiểm tra, khi đó có thể bỏ validator. Chỉ sắp xếp lại các use case cũ khi task yêu cầu.

### Luồng một request

```text
HTTP → Minimal API (IEndpoint) → IMediator.Send(request)
     → ValidationBehavior → Command/Query Handler
     → Interface repository/service → Infrastructure → PostgreSQL hoặc dịch vụ ngoài
     → AppResponse / kết quả chuyên biệt → HTTP response
```

- `ModuleRegisterExtension` quét các class public triển khai `IEndpoint` trong assembly của `Program`. Mỗi module cung cấp `MapEndpoints` và `AddServices`. `MapEndpoints` hiện được gọi trên `app`, nên các route như `/users` và `/roles` nằm ngay dưới root của host. Route thực tế nằm ở các lệnh `MapGroup` và `MapGet`/`MapPost`/`MapPatch`/`MapDelete`. `ApiEndPointConstants` còn chứa hằng `/api/v1` và một số route từ template như nhân sự, dự án và chat. [`IEndpoint`](WebApi/Endpoints/IEndpoint.cs) · [Đăng ký endpoint](WebApi/Extensions/ModuleRegisterExtension.cs) · [Hằng route](Application/Common/Constants/ApiEndPointConstants.cs)
- `Application/ConfigureServices.cs` đăng ký MediatR và FluentValidation theo assembly, thêm `ValidationBehavior` và quét cấu hình Mapster. Handler thường dùng `AppResponse`/`AppResponse<T>`, rồi endpoint gọi `ToResult()`. Luồng tải file và OAuth trả kết quả HTTP theo đặc thù của chúng. `GlobalExceptionHandler` chuyển lỗi validation thành `ValidationProblemDetails` và xử lý lỗi ứng dụng. [`ConfigureServices`](Application/ConfigureServices.cs) · [`ToResult`](WebApi/Extensions/EndpointResultExtensions.cs) · [Xử lý lỗi](WebApi/Middlewares/GlobalExceptionHandler.cs)
- `BaseRepository<T>` hỗ trợ predicate, include, projection và các kiểu phân trang thường/DataTables. Các thao tác ghi nhiều phần dùng `IUnitOfWork.ExecuteInTransactionAsync` ở những handler như tạo user và tạo/sửa role. `EfUnitOfWork` mở transaction trên DbContext dùng chung trong scope, `SaveChangesAsync` và commit ở lần gọi ngoài cùng. `IDapperService` cũng được đăng ký dưới key `Default` cho SQL trực tiếp. [Repository](Infrastructure/Repositories/BaseRepository.cs) · [Unit of work](Infrastructure/EntityFrameworkCore/EfUnitOfWork.cs) · [Đăng ký hạ tầng](Infrastructure/ConfigureServices.cs)
- JSON API dùng `camelCase`, enum chuỗi và converter ngày giờ UTC. `AppResponse<T>` có `result`, `statusCode`, `message`, `traceId`, `data`. Với `AppResponse` thành công dạng không generic, `ToResult` trả HTTP status. Phân trang thường dùng `Page`, `PageSize` và `IPaginate<T>` với `size`, `page`, `total`, `totalPages`, `items`. API DataTables dùng hợp đồng `DatatablesRequest`/`DatatablesResponse<T>`. [AppResponse](Application/Common/Models/AppResponse.cs) · [Phân trang](Application/Common/Models/PaginationReqRes.cs) · [DataTables](Application/Common/Models/DatatablesReqRes.cs)

## 2. API và nơi vào code

| Chức năng | Route đã đăng ký | Điểm vào |
| --- | --- | --- |
| Xác thực, tài khoản hiện tại | `/auth/login`, `/auth/refresh-token`, `/auth/logout`, `/auth/me`, `/auth/register`, các route xác minh email và đặt lại mật khẩu | [AuthEndpoint](WebApi/Endpoints/AuthEndpoint.cs) · [Handlers/Auth](Application/Handlers/Auth) |
| OpenIddict | `POST /connect/token`, `GET /connect/authorize`. Cấu hình server khai báo thêm discovery, JWKS, revocation, userinfo và logout. | [OpenIddictEndpoint](WebApi/Endpoints/OpenIddictEndpoint.cs) · [Cấu hình server](WebApi/ConfigureServices.cs) |
| Người dùng | `/users`, `/users/datatable`, `/users/{id}`, `/users/me`, `/users/me/change-password` | [UserEndpoint](WebApi/Endpoints/UserEndpoint.cs) · [Handlers/Users](Application/Handlers/Users) · [UserAccountService](Infrastructure/Services/UserAccountService.cs) |
| Vai trò và quyền | `/roles`, `/roles/{id}`, `/roles/policy` | [RoleEndpoint](WebApi/Endpoints/RoleEndpoint.cs) · [Handlers/Roles](Application/Handlers/Roles) |
| Dự án | CRUD dưới `/api/projects`, cùng `/lookups` và `/status-counts`. Dưới `/{id}` có `/status`, `/progress-reports`, `/finances`, `/finances/latest`, `/products` và `/partners`. | [ProjectEndpoint](WebApi/Endpoints/ProjectEndpoint.cs) · [Handlers/Projects](Application/Handlers/Projects) |
| Project Base | Dưới `/api/projects/{id}` có `/contract`, `/phases`, `/phases/{phaseId}` và các route `/phases/{phaseId}/finances`, `/phases/{phaseId}/finances/latest`. | [Route Project Base](WebApi/Endpoints/ProjectEndpoint.ProjectBase.cs) · [Hướng dẫn FE](FE_PROJECT_BASE_CONTRACT.md) |
| Sản phẩm | CRUD dưới `/api/products`, cùng `/lookups` và `/analytics`. Dưới `/{id}` có `/partners`, `/ai-models`, `/ai-usages` và `/ai-analytics`. | [ProductEndpoint](WebApi/Endpoints/ProductEndpoint.cs) · [Handlers/Products](Application/Handlers/Products) |
| Lĩnh vực | CRUD dưới `/api/industries`, cùng `GET /api/industries/management` | [IndustryEndpoint](WebApi/Endpoints/IndustryEndpoint.cs) · [Handlers/Industries](Application/Handlers/Industries) |
| Đối tác | CRUD dưới `/api/partners`, cùng `GET /api/partners/{id}/products` | [PartnerEndpoint](WebApi/Endpoints/PartnerEndpoint.cs) · [Handlers/Partners](Application/Handlers/Partners) |
| Dashboard điều hành | `GET /api/v1/dashboard/executive/overview`, `GET /api/v1/dashboard/executive/portfolio`. Cả hai dùng `Dashboard.ExecutiveRead`. | [DashboardEndpoint](WebApi/Endpoints/DashboardEndpoint.cs) · [Handlers/Dashboard](Application/Handlers/Dashboard) |
| Nhật ký hệ thống | `GET /audits`, `GET /audits/filters`, `GET /audits/{changeSetId:guid}` | [AuditLogEndpoint](WebApi/Endpoints/AuditLogEndpoint.cs) · [Handlers/AuditLogs](Application/Handlers/AuditLogs) |
| Nhóm | `/user-groups`, `/user-groups/datatable`, `/user-groups/{id}`. Luồng cập nhật nhóm nhận danh sách `UserIds` và `RoleIds` để thay danh sách thành viên và vai trò. | [UserGroupEndpoint](WebApi/Endpoints/UserGroupEndpoint.cs) · [Handlers/UserGroups](Application/Handlers/UserGroups) |
| Địa chỉ | `GET /provinces`, `GET /provinces/{provinceId}/wards` | [AddressEndpoint](WebApi/Endpoints/AddressEndpoint.cs) · [Handlers/Addresses](Application/Handlers/Addresses) |
| File | `/files` và các route con upload base64, download, lấy URL, proxy và tạo thumbnail | [FileAttachmentEndpoint](WebApi/Endpoints/FileAttachmentEndpoint.cs) · [Handlers/FileAttachments](Application/Handlers/FileAttachments) |
| Thông báo | `/notifications` và các route đánh dấu đã đọc/xóa. SignalR ở `/notification-hub`. | [NotificationEndpoint](WebApi/Endpoints/NotificationEndpoint.cs) · [NotificationHub](WebApi/Hubs/NotificationHub.cs) |
| Cấu hình | `GET`/`POST /common/settings`, `GET /admin/mail/config` | [CommonEndpoint](WebApi/Endpoints/CommonEndpoint.cs) · [MailEndpoint](WebApi/Endpoints/MailEndpoint.cs) |
| Vận hành API | `/health`, OpenAPI `/openapi/v1.json` và Scalar `/scalar/v1`. OpenAPI/Scalar được map trong Development, Testing và Staging. | [WebApi/ConfigureServices.cs](WebApi/ConfigureServices.cs) |

### Project Base

- **Khách hàng chính.** Project mới yêu cầu `customerPartnerId` của Partner có `IsCustomer = true` và chưa xóa mềm. Project cũ thiếu khách hàng vẫn có thể đọc và bổ sung lần đầu. Khóa việc thay khách hàng sau khi hợp đồng đã ký hoặc có Finance. Gán khách hàng và xóa Partner dùng khóa cùng dòng Partner. Backend trả `409` nếu Partner còn là khách hàng chính của Project chưa xóa. `project_partners` lưu các bên tham gia. Danh sách và `/status-counts` cùng hỗ trợ lọc `customerPartnerId`. [Tạo Project](Application/Handlers/Projects/Commands/CreateProject/CreateProjectCommandHandler.cs) · [Xóa Partner](Application/Handlers/Partners/Commands/DeletePartner/DeletePartnerCommandHandler.cs) · [Bộ lọc](Application/Handlers/Projects/DTOs/ProjectFilters.cs)
- **Triển khai và nghiệm thu.** Chuyển Project sang `IN_PROGRESS` cần khách hàng hợp lệ, hợp đồng `SIGNED` hoặc `EFFECTIVE` đủ điều kiện ngày và ít nhất một Phase chưa hủy. Nghiệm thu cần hợp đồng hợp lệ, ít nhất một Phase chưa hủy, tất cả Phase chưa hủy đã `ACCEPTED` và tổng phân bổ đầy đủ, khớp hợp đồng. Thành phần và trạng thái Phase được khóa sau nghiệm thu. Phase đã nghiệm thu vẫn ghi được Finance. Danh sách và chi tiết trả tóm tắt hợp đồng. Cả danh sách và `/status-counts` lọc khoảng giá trị từ `project_contracts`. [Handler đổi trạng thái](Application/Handlers/Projects/Commands/UpdateProjectStatus/UpdateProjectStatusCommandHandler.cs) · [Bộ lọc danh sách](Application/Handlers/Projects/DTOs/ProjectFilters.cs) · [DTO Project](Application/Handlers/Projects/DTOs/ProjectResponse.cs)
- **Route và quyền.** PUT hợp đồng cập nhật tài nguyên duy nhất của Project, ghi audit và khóa tiền tệ sau khi có Finance. Các route đọc Contract, Phase và Phase Finance dùng `Project.Read`, còn ghi dùng `Project.Update`. Danh sách Project, thống kê trạng thái và lookup dùng `Project.ReadAll`. Lookup trả mã enum và Partner đủ điều kiện làm khách hàng. [Route Project Base](WebApi/Endpoints/ProjectEndpoint.ProjectBase.cs) · [Lookup](Application/Handlers/Projects/Queries/GetProjectLookups/GetProjectLookupsQueryHandler.cs)

### Xác thực, token và kiểm tra quyền

1. **Đăng nhập chính** · `/auth/login` chạy `LoginCommand`, gọi `IAuthService` để gửi password grant tới `Jwt:TokenEndpoint`. Bên `/connect/token`, Identity `UserManager` kiểm tra mật khẩu. `OpenIddictEndpoint` tạo các claim như `sub`, `name`, `email`, `role`, `role_id`, `role_code` từ tài khoản và vai trò. `/auth/refresh-token` dùng refresh grant, lúc này vai trò được đọc lại từ DB để ghi vào token mới, tài khoản bị xóa hoặc vô hiệu hóa thì bị từ chối. `/auth/logout` gọi revocation cho refresh token và đưa access token của request vào blacklist theo thời hạn. [LoginCommand](Application/Handlers/Auth/Commands/LoginCommand.cs) · [AuthService](Infrastructure/Services/AuthService.cs) · [OpenIddictEndpoint](WebApi/Endpoints/OpenIddictEndpoint.cs)
2. **JWT riêng** · `JwtTokenService` tạo token bằng `AppConfig.SecretKey`, gộp role ID gán trực tiếp và qua nhóm, và lưu refresh token trong `jwt_refresh_tokens`. `SocialLoginCommand` gọi service này. Handler social login hiện có trong Application, còn route social login chưa được map trong `AuthEndpoint`. Khi sửa auth, kiểm tra endpoint đang dùng luồng nào và claim nào thực sự có trong token. [JwtTokenService](Infrastructure/Security/JwtTokenService.cs) · [SocialLoginCommand](Application/Handlers/Auth/Commands/SocialLoginCommand.cs)
3. **RBAC** · Endpoint như `/users` và `/roles` gọi `RequireAuthorization(Permissions.*)`. `PermissionAuthorizationPolicyProvider` tạo policy động. `PermissionAuthorizationHandler` có nhánh cho SuperAdministrator dựa trên `role_id`. Với các trường hợp còn lại, nó đọc user ID từ `sub`/name identifier, tra cache `user_policies:{userId}` hoặc truy vấn lại qua `PolicyRepository`. `CurrentUserService` lấy cờ như `IsSuperAdministrator` từ `role_code`. Khi sửa role, sửa user hoặc xóa user, handler gọi `IUserPolicyCache.ClearAsync` để xóa cache quyền; luồng mới có đổi quyền cũng cần gọi. Cờ và `role_id` trong access token cũ vẫn còn hiệu lực đến khi token hết hạn (30 phút). `IDistributedCache` hiện dùng `AddDistributedMemoryCache`, nên cache quyền chạy trong từng process. Blacklist access token và cache refresh token riêng cũng dùng memory của process. [Mã quyền](Application/Common/Constants/Permissions.cs) · [Kiểm tra quyền](Infrastructure/Security/Authorization/PermissionAuthorizationHandler.cs) · [CurrentUserService](WebApi/Services/CurrentUserService.cs)
4. **Quyền gán qua nhóm** · Schema hỗ trợ `user → nhóm → role`. JWT riêng dùng đường này khi tạo `role_id`. Truy vấn mã quyền hiện tại của `PolicyRepository.GetAllPoliciesByUserId` đi qua vai trò gán trực tiếp trong `AspNetUserRoles`. Route `/user-groups` hiện dùng các mã `Permissions.User.*`. [PolicyRepository](Infrastructure/Repositories/System/PolicyRepository.cs) · [UserGroupEndpoint](WebApi/Endpoints/UserGroupEndpoint.cs)
5. **Claim lưu sẵn** · `AspNetUserClaims` và `AspNetRoleClaims` là các bảng mặc định được giữ trong `IdentityDbContext`. Claim trong token của hai luồng trên được dựng bằng code. Quyền chi tiết như `User.Read` đến từ `role_policies` và `policies`. [MebiCoreDbContext](Infrastructure/EntityFrameworkCore/MebiCoreDbContext.cs) · [PolicyRepository](Infrastructure/Repositories/System/PolicyRepository.cs)
6. **Quyền trong AI chat** · Mọi route `/api/ai/chat` và `/mcp` lấy quyền của người đăng nhập qua `IMcpCallerResolver`, tức là đọc vai trò, trạng thái và mã quyền từ DB ở mỗi request, không dựa vào claim trong token. Tool chỉ chạy khi đã được đưa cho AI theo quyền đó. Trên route không stream, tool cần duyệt như `send_email` không chạy. `search_users` chỉ trả thông tin nhân sự khi có `Hr.Read`. [McpCallerResolver](Infrastructure/Services/Mcp/McpCallerResolver.cs) · [AiChatEndpoint](WebApi/Endpoints/AiChatEndpoint.cs)

`AddJwtBearer` là authentication scheme mặc định, dùng authority từ `AppConfig:SelfUrl`, `MapInboundClaims = false` và `ValidateAudience = false`. Riêng `/auth/me` chỉ định scheme validation của OpenIddict. OpenIddict cấu hình password, refresh token và authorization code + PKCE, access token 30 phút và refresh token 7 ngày. Chứng chỉ signing/encryption development được thêm trong nhánh `IsDevelopment()`. Login `/auth/login` có rate limit 5 request/phút theo IP. [Cấu hình xác thực](WebApi/ConfigureServices.cs) · [AuthEndpoint](WebApi/Endpoints/AuthEndpoint.cs)

Các nhóm `/users`, `/roles`, `/user-groups`, `/notifications`, `/common` yêu cầu xác thực. `/admin/mail/config` kiểm tra vai trò SuperAdministrator qua `role_id`. Các route địa chỉ và phần lớn route file có thể được gọi ẩn danh theo metadata hiện tại. `/files/thumbnails` yêu cầu đăng nhập. [FileAttachmentEndpoint](WebApi/Endpoints/FileAttachmentEndpoint.cs) · [AddressEndpoint](WebApi/Endpoints/AddressEndpoint.cs) · [MailEndpoint](WebApi/Endpoints/MailEndpoint.cs)

Khi thêm API cần phân quyền, chọn `Module.Action` theo tài nguyên và thao tác. Dùng `ReadAll` cho danh sách và `Read` cho chi tiết. Xem metadata của endpoint tương tự và đối chiếu `Permissions.GetAll()` cùng `RolePermissionMatrix` khi cần thêm quyền seed. Ví dụ, báo cáo tiến độ dùng `Project.Update` khi ghi, còn dashboard điều hành dùng `Dashboard.ExecutiveRead`. [Permissions](Application/Common/Constants/Permissions.cs) · [ProjectEndpoint](WebApi/Endpoints/ProjectEndpoint.cs) · [DashboardEndpoint](WebApi/Endpoints/DashboardEndpoint.cs)

`UserAccountService` gom chuẩn hóa username/email/điện thoại, kiểm tra trùng tài khoản đang tồn tại và thao tác gán một role trực tiếp ở các luồng quản trị user. Tuy schema cho phép nhiều role/user, luồng tạo/sửa user hiện dùng role đầu tiên hoặc thay một role. `UserNameIndex` hiện là index không unique, nên bước kiểm tra trùng ở service có ý nghĩa với dữ liệu. `ApplicationUser` có `IsActive`, `Status`, `DeletedAt`; luồng xóa tài khoản gọi `Deactivate` để cập nhật trạng thái và thông tin soft delete. [UserAccountService](Infrastructure/Services/UserAccountService.cs) · [Mapping user](Infrastructure/Configurations/System/ApplicationUserConfiguration.cs) · [DeleteUsers](Application/Handlers/Users/Commands/DeleteUsers/DeleteUsersCommandHandler.cs)

### Chức năng dùng chung và tác vụ nền

- **File** · `FileService` chọn `IStorageService` theo `StorageTypeEnum` (`Local`, `External`, `Azure`), hỗ trợ lưu file, đọc stream/base64, tạo URL và thumbnail bằng ImageSharp. DB lưu metadata và đường dẫn. Kiểm tra cả handler upload và cấu hình storage khi đổi cách lưu ảnh. [FileService](Infrastructure/Services/FileService.cs) · [StorageService](Infrastructure/Services/StorageService.cs)
- **Thông báo** · `GenericNotification` đi qua `GlobalNotificationHandler`, lưu `Notification`, sau đó đẩy sự kiện `ReceiveNotification` qua SignalR. `CustomUserIdProvider` định tuyến theo claim `sub`. Hub nhận lựa chọn ngôn ngữ, còn resource nằm trong `Application/Common/Resources`. [GlobalNotificationHandler](Application/Common/Notifications/GlobalNotificationHandler.cs) · [SignalRNotificationSender](WebApi/Services/SignalRNotificationSender.cs)
- **Email** · Luồng quên mật khẩu phát MediatR event, chuyển `EmailData` qua MassTransit tới `EmailConsumer`. Transport mặc định là in-memory. `AzureConfig:ServiceBus` cho phép dùng Azure Service Bus nếu có kết nối phù hợp. DI đang dùng `PostmarkEmailService` (Postmark HTTP API) cho `IEmailService`. [Cấu hình MassTransit](Application/MassTransitConfiguration.cs) · [EmailConsumer](Application/Consumers/Queue/EmailConsumer.cs) · [SendResetPasswordEmailEvent](Application/Handlers/Auth/SendResetPasswordEmailEvent.cs)
- **Địa chỉ** · `SeedAddressDataCommandHandler` đọc hai tệp JSON và thêm mã còn thiếu. Repository tạo `name_search_normalized` phục vụ tìm kiếm tiếng Việt. `AddressSearchNormalizationBackfillService` bổ sung dữ liệu chuẩn hóa còn thiếu khi host khởi động. [Seeder địa chỉ](Application/Handlers/Seeders/Commands/SeedAddressData/SeedAddressDataCommandHandler.cs) · [Chuẩn hóa tìm kiếm](Application/Common/Helpers/SearchNormalizer.cs) · [Backfill](Application/Jobs/AddressSearchNormalizationBackfillService.cs)
- **Vận hành** · `AuditSaveChangesInterceptor` theo dõi thay đổi EF, điền thông tin tạo/sửa và hỗ trợ soft delete. Quartz dùng PostgreSQL qua `ConnectionStrings:Default`, có job dọn dữ liệu audit cũ hơn hai tháng. Serilog được cấu hình trong `Program.cs`. [Interceptor](Infrastructure/Interceptors/AuditSaveChangesInterceptor.cs) · [Lịch chạy Quartz](Application/ConfigureServices.cs) · [Job dọn audit](Application/Jobs/RemoveAuditLogCarryJob.cs)

## 3. Database PostgreSQL

`MebiCoreDbContext` dùng **EF Core + Npgsql**, kế thừa `IdentityDbContext<…>` và đăng ký model OpenIddict. Cấu hình EF dùng tên cột `snake_case`, giữ tên bảng `AspNet*` và `OpenIddict*`. Convention của context ánh xạ ID `ulong` sang PostgreSQL `bigint`, lưu enum dưới dạng chuỗi và đặt `DateTimeKind.Utc` khi đọc. Entity triển khai `IDeletionAuditedEntity` dùng filter `DeletedAt == null`. [DbContext](Infrastructure/EntityFrameworkCore/MebiCoreDbContext.cs) · [Mapping](Infrastructure/Configurations/System)

Migration bắt đầu từ `20261117020848_InitialCreate`. Các migration Project Base được liệt kê theo thứ tự áp dụng tại mục 4. Mỗi mã có file chứa `Up`/`Down` và file `.Designer.cs` chứa metadata của cùng migration. [Danh sách migration](Infrastructure/Migrations) · [Model snapshot](Infrastructure/Migrations/MebiCoreDbContextModelSnapshot.cs)

### Số liệu DB local ghi nhận ngày 17–18/11/2026

Tại mốc 18/11, schema `public` trong `local_dob` trên PostgreSQL 18.6 có 47 bảng sau khi áp dụng `InitialCreate` và `AddBodDashboardTables`. Bảng dưới ghi lại số lượng bản ghi nền ngày 17/11. Trạng thái migration và dữ liệu hiện tại của DB local cần được kiểm tra riêng khi task phụ thuộc vào chúng. [InitialCreate](Infrastructure/Migrations/20261117020848_InitialCreate.cs) · [AddBodDashboardTables](Infrastructure/Migrations/20261118072426_AddBodDashboardTables.cs)

| Nhóm | Bảng | Dữ liệu local đã quan sát |
| --- | --- | --- |
| Tài khoản | `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles` | 1 tài khoản `root`, 3 vai trò `SUPERADMINISTRATOR`, `MANAGER`, `STAFF`, 1 liên kết gán SuperAdministrator cho `root` |
| Quyền | `policies`, `role_policies` | 19 mã quyền, 26 liên kết vai trò–quyền |
| Nhóm | `user_groups`, `user_group_members`, `user_group_roles` | Cả 3 bảng trống |
| Identity bổ sung | `AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens` | Cả 4 bảng trống. `AspNetUserLogins` lưu liên kết tài khoản ngoài, `AspNetUserTokens` lưu token theo user/provider/tên. |
| OTP và JWT riêng | `otp_tokens`, `jwt_refresh_tokens` | Cả 2 bảng trống |
| OAuth / OIDC | `OpenIddictApplications`, `OpenIddictScopes`, `OpenIddictAuthorizations`, `OpenIddictTokens` | 1 client `Core API App`, 5 scope. Bảng authorization và token trống. |
| Địa chỉ | `vietnam_provinces`, `vietnam_wards` | 34 tỉnh/thành và 3.321 đơn vị cấp xã |
| Dữ liệu dùng chung | `settings`, `file_attachments`, `notifications` | 1 cấu hình mặc định. Bảng file và thông báo trống. |
| Audit | `audit_logs` | Lưu thay đổi dữ liệu do `AuditSaveChangesInterceptor` ghi nhận. |

### Quan hệ tài khoản, nhóm và quyền

```mermaid
erDiagram
    AspNetUsers ||--o{ AspNetUserRoles : user_id
    AspNetRoles ||--o{ AspNetUserRoles : role_id
    AspNetUsers ||--o{ user_group_members : user_id
    user_groups ||--o{ user_group_members : user_group_id
    user_groups ||--o{ user_group_roles : user_group_id
    AspNetRoles ||--o{ user_group_roles : role_id
    AspNetRoles ||--o{ role_policies : role_id
    policies ||--o{ role_policies : policy_id
```

- `AspNetUserRoles` dùng khóa chính ghép `(user_id, role_id)`. Các bảng nối nhóm và policy dùng ID riêng và khóa ngoại tới hai đầu quan hệ.
- `AspNetUserClaims.user_id`, `AspNetUserLogins.user_id`, `AspNetUserTokens.user_id` trỏ tới `AspNetUsers.id`. `AspNetRoleClaims.role_id` trỏ tới `AspNetRoles.id`.
- `AspNetUsers.manager_id` tự tham chiếu tới `AspNetUsers.id`. `AspNetUsers.avatar_id` và `settings.logo_id` trỏ tới `file_attachments.id`. `notifications.recipient_id` trỏ tới `AspNetUsers.id`.
- `otp_tokens.verify_account_id` là khóa ngoại tới user cần xác minh. `jwt_refresh_tokens.user_id` là liên kết theo ID ở cấp ứng dụng, chưa có ràng buộc khóa ngoại vật lý.
- `vietnam_wards.province_code` trỏ tới khóa duy nhất `vietnam_provinces.code`, tạo quan hệ một tỉnh/thành có nhiều đơn vị cấp xã. Route nhận `provinceId` số, handler tra tỉnh rồi lọc theo mã tỉnh. [Query cấp xã](Application/Handlers/Addresses/Queries/AddressesV2/GetVietnamNewWardsQuery.cs)
- `OpenIddictAuthorizations.application_id` và `OpenIddictTokens.application_id` có khóa ngoại tới `OpenIddictApplications.id`. `OpenIddictTokens.authorization_id` trỏ tới `OpenIddictAuthorizations.id`. `subject` là định danh dạng chuỗi do OpenIddict dùng, còn `OpenIddictScopes` là danh mục scope riêng.

### Schema nghiệp vụ BOD Dashboard

`MebiCoreDbContext` khai báo `DbSet` cho các entity nghiệp vụ và đăng ký mapping qua `ApplyConfigurationsFromAssembly`. [Entity nghiệp vụ](Domain/Entities/Business) · [Mapping nghiệp vụ](Infrastructure/Configurations/Business) · [DbContext](Infrastructure/EntityFrameworkCore/MebiCoreDbContext.cs)

| Bảng | Quan hệ và khóa |
| --- | --- |
| `projects` | `code` unique. `manager_user_id` tham chiếu `AspNetUsers.id`. `customer_partner_id` tham chiếu `partners.id` và có index riêng. Cả hai FK đều nullable. `status` và `schedule_status` lưu riêng. |
| `project_configurations` | Tối đa một cấu hình mỗi Project. `project_id` là PK kiêm FK. `extra_settings` là `jsonb`, nullable. |
| `project_progress_histories` | Project 1–N lần ghi nhận. `updated_by_user_id` bắt buộc. Index `(project_id, recorded_at DESC)`. |
| `project_contracts` | `project_id` là PK kiêm FK cho hợp đồng chính duy nhất. Lưu giá trị chưa thuế, thuế, tiền tệ, trạng thái và audit tạo/sửa. |
| `project_phases` | Project 1–N Phase. Unique theo `(project_id, code)` và `(project_id, sequence)`. Có ràng buộc ngày, thứ tự và tiến độ. |
| `project_phase_finances` | Phase 1–N snapshot append-only. FK người ghi tới `AspNetUsers`. Index `(phase_id, recorded_at DESC, id DESC)`. Các khoản tiền có thể là `NULL`. |
| `project_finances` | Project 1–N snapshot append-only nguồn `LEGACY_MANUAL` hoặc `PHASE_ROLLUP`. FK người ghi tới `AspNetUsers`. Index `(project_id, recorded_at DESC, id DESC)`. |
| `products` | `code` unique. `owner_user_id` tham chiếu `AspNetUsers.id`, nullable. |
| `project_products` | Project N–N Product. PK `(project_id, product_id, relation_type)`. |
| `industries` | Danh mục lĩnh vực dùng chung, `code` unique và hỗ trợ soft delete. |
| `project_industries` | Project N–N Industry. PK `(project_id, industry_id)`. |
| `product_industries` | Product N–N Industry. PK `(product_id, industry_id)`. |
| `partners` | Danh mục đối tác, `code` unique. |
| `project_partners` | Project N–N Partner. PK `(project_id, partner_id, relation_type)`. |
| `product_partners` | Product N–N Partner. PK `(product_id, partner_id, relation_type)`. |
| `product_ai_models` | Product 1–N AI model. Unique index trên `(product_id, provider, model_name)` với bản ghi chưa xóa mềm. Lưu đơn giá input, cached input và output theo triệu token. |
| `product_ai_usages` | AI model 1–N bản ghi sử dụng. Unique index trên `(product_ai_model_id, usage_date, task_name)`. Lưu token và chi phí theo ba loại tương ứng. |

- **Audit và soft delete.** `Project`, `Product`, `Partner`, `Industry` và `ProductAiModel` kế thừa `DeletionAuditedEntity`. Unique index trên `code` của dự án, sản phẩm, đối tác và lĩnh vực áp dụng cho cả bản ghi đã xóa mềm. Các unique index theo model và external key của `ProductAiModel` có điều kiện `deleted_at IS NULL`. FK nghiệp vụ dùng `ulong` trong C# và `bigint` ở PostgreSQL. Quan hệ dùng `ClientNoAction` hoặc `Restrict`, giữ lịch sử và bảng nối khi xóa mềm. Khi cần tải lịch sử kèm Project hoặc tác giả đã xóa mềm, dùng scope `DisableSoftDelete()`. Với filter mặc định, `Include` navigation bắt buộc có thể lọc bản ghi con theo entity được tham chiếu. [DbContext](Infrastructure/EntityFrameworkCore/MebiCoreDbContext.cs) · [Mapping AI model](Infrastructure/Configurations/Business/ProductAiModelConfiguration.cs) · [Audit interceptor](Infrastructure/Interceptors/AuditSaveChangesInterceptor.cs)
- **Tạo Project.** `CreateProjectCommandHandler` lưu dự án, cấu hình và liên kết lĩnh vực trong cùng transaction. Endpoint trả `201`, `Location` và `data { id, code }`. Validator từ chối `initialFinance`. Khóa chính dùng chung giới hạn số cấu hình mỗi dự án ở mức một. [Handler tạo Project](Application/Handlers/Projects/Commands/CreateProject/CreateProjectCommandHandler.cs) · [Mapping cấu hình Project](Infrastructure/Configurations/Business/ProjectConfigurationConfiguration.cs)
- **Lịch sử tài chính.** Hai trigger `project_finances_append_only` và `project_phase_finances_append_only` chặn `UPDATE` và `DELETE`. API lấy bản mới nhất theo `RecordedAt DESC, Id DESC`. Tài chính mới ghi qua Phase Finance. API Finance tổng hỗ trợ đọc lịch sử `LEGACY_MANUAL` và `PHASE_ROLLUP`. Điều chỉnh phân bổ của Phase đã hủy tạo snapshot mới và giữ các chỉ tiêu từ snapshot trước. Dashboard điều hành hiện đọc nguồn `LEGACY_MANUAL`. [Mapping Finance Project](Infrastructure/Configurations/Business/ProjectFinanceConfiguration.cs) · [Handler Finance Phase](Application/Handlers/Projects/Commands/CreateProjectPhaseFinance/CreateProjectPhaseFinanceCommandHandler.cs) · [Nguồn Finance của Dashboard](Infrastructure/Services/ExecutiveDashboardService.cs)
- **Tổng hợp Finance.** Handler khóa dòng Project qua `GetForUpdateAsync`. Trong cùng transaction, `ProjectFinanceRollup` chọn đúng một snapshot mới nhất cho mỗi Phase tại mốc ghi, giữ số liệu của Phase đã hủy nếu có snapshot và lấy doanh thu hợp đồng, tiền tệ từ hợp đồng chính. Mỗi khoản tổng hợp thiếu dữ liệu được lưu `NULL`. Ghi Finance Phase, sửa giá trị hoặc tiền tệ hợp đồng khi Project đã có Phase, và các thay đổi Phase ảnh hưởng tới bản tổng hợp đang dùng có thể tạo snapshot `PHASE_ROLLUP`. [Repository Project Base](Infrastructure/Repositories/Business/ProjectRepository.ProjectBase.cs) · [Service tổng hợp](Application/Handlers/Projects/Services/ProjectFinanceRollup.cs)
- **Kiểu dữ liệu và validation.** Ngày dự án dùng `date`. `RecordedAt` dùng `timestamp with time zone`. Tiến độ dùng `numeric(5,2)` trong khoảng 0–100, man-month dùng `numeric(12,2)`, và các khoản tiền đầu vào dùng `numeric(19,2)`. Số nhân sự, ngưỡng ngày cảnh báo, man-month, doanh thu hợp đồng và các khoản chi phí có ràng buộc không âm. `ForecastPnL` lưu bằng `numeric(20,2)` để chứa kết quả trừ hai khoản chi phí, có thể âm và cho phép `NULL`. `Currency` mặc định `VND`. Mã trạng thái, phương pháp tiến độ và loại quan hệ là chuỗi có giới hạn độ dài. [Mapping nghiệp vụ](Infrastructure/Configurations/Business)

## 4. Khởi động và làm việc với migration

`Program.cs` bind cấu hình, đăng ký service của ba lớp rồi gọi `ConfigureWebApi()`. Development, Testing và Staging gọi `MigrateAsync` khi khởi động. Production bỏ qua bước auto-migrate. Sau bước đó, host gọi seeder OpenIddict, seeder mặc định và seeder địa chỉ ở mọi môi trường. [Program](WebApi/Program.cs) · [Startup API](WebApi/ConfigureServices.cs) · [DatabaseExtensions](Infrastructure/Common/DatabaseExtensions.cs)

- **Seed xác thực và quyền.** `OpenIddictSeeder` tạo/cập nhật client từ `OpenIddictConfig:Clients:CoreClient` và bảo đảm có các scope mặc định. `SeedDefaultDataCommandHandler` đồng bộ mã quyền theo `Permissions.GetAll()` và liên kết theo `RolePermissionMatrix`. Ma trận hiện khai báo vai trò `SUPERADMINISTRATOR`. Seeder tạo/cập nhật `root`, gán vai trò này, băm lại mật khẩu từ `AppConfig:RootUserPassword` mỗi lần chạy và tạo `settings` khi bảng trống. Luồng riêng tạo tài khoản `admin` và dùng vai trò `ADMIN` khi chưa tìm thấy tài khoản theo username hoặc email, kể cả trong dữ liệu đã xóa mềm. Nếu phải tạo vai trò `ADMIN`, luồng này gán tập quyền từ ma trận `SUPERADMINISTRATOR`. Seeder xóa các policy có mã ngoài danh sách `Permissions.GetAll()`. [OpenIddictSeeder](Infrastructure/Services/OpenIddictSeeder.cs) · [SeedDefaultData](Application/Handlers/Seeders/Commands/SeedDefaultData/SeedDefaultDataCommandHandler.cs) · [Permissions](Application/Common/Constants/Permissions.cs)
- **Khởi động có ghi DB.** Luồng auto-migrate còn tìm script SQL Quartz qua đường dẫn tương đối với output build và thực thi nếu có tệp. Script hiện tái tạo schema lưu trạng thái của Quartz. Seeder và backfill có thể ghi dữ liệu trong DB đích. [DatabaseExtensions](Infrastructure/Common/DatabaseExtensions.cs) · [Script Quartz](Infrastructure/Scripts/quartz_tables_postgres.sql)
- **Cấu hình local.** `WebApi/appsettings.json` và `WebApi/appsettings.Development.json` trong workspace đang trỏ `ConnectionStrings:Default` tới `local_dob`. Các cấu hình ảnh hưởng trực tiếp tới auth là `AppConfig:SelfUrl`, `Jwt:TokenEndpoint` và `OpenIddictConfig:Clients:CoreClient`. Profile `http` của WebApi để cổng `10001`. Biến môi trường ASP.NET Core như `ConnectionStrings__Default` dùng để ghi đè theo môi trường. [Launch profiles](WebApi/Properties/launchSettings.json)
- **Docker.** `WebApi/Dockerfile` publish trên SDK .NET 10, chạy trên image ASP.NET 10 với user riêng, cổng `8080`. `docker-compose.dev.yml`, `docker-compose.stag.yml`, `docker-compose.prod.yml` chạy WebApi cho từng môi trường. `docker-compose.yml` ở gốc khởi tạo SQL Server 2025. Khi chạy WebApi, cung cấp kết nối PostgreSQL cho `ConnectionStrings:Default` vì EF dùng `UseNpgsql`. [Dockerfile](WebApi/Dockerfile) · [Compose gốc](docker-compose.yml) · [Cấu hình EF](Infrastructure/ConfigureServices.cs)

| Cấu hình | Vai trò |
| --- | --- |
| `ConnectionStrings:Default` | Kết nối PostgreSQL của EF Core, Dapper và Quartz. |
| `AppConfig:SelfUrl`, `Jwt:TokenEndpoint` | Issuer/authority của host và địa chỉ HTTP mà `AuthService` gọi để lấy token. Cấu hình local hiện dùng `http://localhost:10001/` và `/connect/token`. |
| `OpenIddictConfig:Clients:CoreClient` | Client ID, secret và scope dùng khi lấy/thu hồi token. |
| `AppConfig:RootUserPassword` | Mật khẩu cấu hình để seeder tạo/cập nhật tài khoản `root`. |
| `AppConfig:SecretKey`, `JwtBearerConfig:App` | Khóa cho luồng JWT riêng, xử lý reset token và thời hạn token của luồng riêng. |
| `AppConfig:DataFolderPath`, `AzureConfig:BlobStorage` | Đường dẫn/cấu hình cho các triển khai storage tương ứng. Handler upload mặc định chọn `Azure`. |
| `MailConfig` | Postmark: `BaseUrl`, `ServerToken`, `MessageStream`, địa chỉ gửi và tên hiển thị. |
| `AzureConfig:ServiceBus` | Chọn transport Azure Service Bus khi có kết nối. |
| `Cors:AllowedOrigins` | Danh sách origin cho nhánh Production. Development, Testing và Staging hiện cho phép origin theo cấu hình middleware ở `ConfigureWebApi`. |

Giá trị credential được đọc từ cấu hình triển khai. Tài liệu dùng tên key để agent tìm nơi sử dụng. `ConnectionStrings:DataKeys` cũng hiện diện trong appsettings, trong khi các nơi đọc connection string trong code hiện dùng `Default`. [Program](WebApi/Program.cs) · [Infrastructure/ConfigureServices](Infrastructure/ConfigureServices.cs) · [Cấu hình MassTransit](Application/MassTransitConfiguration.cs)

Thực hiện các lệnh sau từ gốc repo để restore/build rồi chạy WebApi từ thư mục chứa `SeedData`.

```powershell
dotnet restore CoreApi.sln
dotnet build CoreApi.sln --no-restore
Push-Location WebApi
dotnet run --launch-profile http
Pop-Location
```

**Khi task yêu cầu đổi schema**, migration target là `Infrastructure`, startup project là `WebApi` và context là `MebiCoreDbContext`. Lệnh tạo migration được chạy từ gốc repo.

```powershell
dotnet ef migrations add <TênMigration> --project Infrastructure/Infrastructure.csproj --startup-project WebApi/WebApi.csproj --context MebiCoreDbContext
```

### Migration Project Base

| Migration | Thay đổi |
| --- | --- |
| [`20261201080005_ExpandProjectBase`](Infrastructure/Migrations/20261201080005_ExpandProjectBase.cs) | Thêm FK khách hàng nullable, bảng hợp đồng chính, Phase và lịch sử Finance Phase. Thêm nguồn và bốn khoản lũy kế cho Finance Project. |
| [`20261201083549_StandardizeProjectBaseFinance`](Infrastructure/Migrations/20261201083549_StandardizeProjectBaseFinance.cs) | Chuẩn hóa mã trạng thái Contract/Phase. Cho phép chi phí dự toán và thực tế là `NULL` ở snapshot tổng hợp, giữ hai khoản bắt buộc đối với nguồn thủ công. Down dừng nếu còn snapshot có chi phí `NULL`, để bảo toàn dữ liệu. |

Lần đối chiếu chỉ đọc ngày 01/12/2026 thấy `local_dob` đã áp dụng `ExpandProjectBase`. Migration bổ sung đã được kiểm tra Up, Up lặp lại và Down trên PostgreSQL 18.6 cô lập. Model EF khớp snapshot. Build thành công và 117 ca HTTP với xác thực kiểm thử đã qua, gồm ghi Finance đồng thời, audit hợp đồng và trigger append-only.

## 5. Điểm bắt đầu theo loại thay đổi

| Nếu task liên quan tới | Đọc theo thứ tự |
| --- | --- |
| Thêm API CRUD, tìm kiếm hoặc phân trang | Dùng [ProductEndpoint](WebApi/Endpoints/ProductEndpoint.cs) và [Handlers/Products](Application/Handlers/Products) để lần từ route và policy đến request, validator, handler, DTO và interface repository/service. Đối chiếu hợp đồng của module cần thay đổi. |
| Ghi nhiều entity hoặc bảng nối trong một thao tác | Xem [CreateProjectCommandHandler](Application/Handlers/Projects/Commands/CreateProject/CreateProjectCommandHandler.cs) cho tạo aggregate trong transaction và [ProductPartnerConfiguration](Infrastructure/Configurations/Business/ProductPartnerConfiguration.cs) cho khóa ghép của bảng nối. |
| Đổi nghiệp vụ Project Base hoặc tổng hợp Finance | Lần từ route đến handler, khóa dòng Project và service tổng hợp. Đối chiếu quy tắc snapshot và hợp đồng FE. [Route Project Base](WebApi/Endpoints/ProjectEndpoint.ProjectBase.cs) · [Service tổng hợp](Application/Handlers/Projects/Services/ProjectFinanceRollup.cs) · [Hướng dẫn FE](FE_PROJECT_BASE_CONTRACT.md) |
| Thêm số liệu tổng hợp hoặc biểu đồ | Bắt đầu từ [Handlers/Dashboard](Application/Handlers/Dashboard) hoặc [GetProductDetailAiAnalytics](Application/Handlers/Products/Queries/GetProductDetailAiAnalytics) để xác định nguồn dữ liệu, phạm vi thời gian, công thức và quyền của truy vấn. |
| Thêm entity hoặc quan hệ | `Domain/Entities` → `Infrastructure/Configurations` và `MebiCoreDbContext` → migration và snapshot. Đối chiếu kiểu ID, soft delete và hành vi khóa ngoại. |
| Đổi quyền hoặc vai trò | `Permissions.cs` → metadata `RequireAuthorization` của endpoint → `PolicyRepository` và `PermissionAuthorizationHandler` → seed matrix và luồng tạo claim tương ứng. |
| Đổi tài khoản, login hoặc token | `AuthEndpoint`/`OpenIddictEndpoint` → handler và `AuthService` hoặc `JwtTokenService` → `UserAccountService`, `CurrentUserService` và cấu hình token. |
| Đổi cách chạy local hoặc deploy | `WebApi/Program.cs` → `WebApi/ConfigureServices.cs` → `launchSettings.json`/`appsettings*` hoặc Docker Compose tương ứng. |

**Kiểm tra ngày 18/11/2026.** Build `CoreApi.sln` thành công với 0 lỗi và 22 cảnh báo có sẵn từ package và API OpenAPI lỗi thời. SDK lúc build là `10.0.402`, công cụ `dotnet-ef` là `10.0.6`. Model EF Core đồng bộ với migration mới. Sau khi áp dụng migration, đối chiếu `pg_dump` xác nhận định nghĩa của 36 bảng cũ trùng khớp. Kiểm thử EF Core trên `local_dob` xác nhận navigation hai chiều, PK/FK, tính duy nhất của cấu hình, nhiều snapshot mỗi Project, trigger tài chính và Soft Delete. Transaction kiểm thử đã rollback, cả 11 bảng nghiệp vụ có 0 bản ghi tại mốc kiểm tra. Việc chạy HTTP, gửi email, Azure và deploy container cần được xác minh trong task tương ứng.
