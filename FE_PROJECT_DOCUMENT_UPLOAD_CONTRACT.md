# Upload và thay file tài liệu dự án

Cập nhật 08/12/2026. Áp dụng cho các API hồ sơ tại /api/projects/{id}; cần quyền Project.Update khi upload, tạo hoặc sửa tài liệu.

## Upload file

POST /api/projects/{id}/document-files dùng multipart/form-data:

- OperationId: GUID mới cho mỗi batch nội dung mới; giữ nguyên khi retry cùng nội dung.
- Files: 1–10 file, tối đa 20 MB mỗi file. Nhận `.pdf`, `.doc`, `.docx`, `.xls`, `.xlsx`, `.csv` và các ảnh `.jpg`, `.jpeg`, `.png`, `.gif`, `.webp`, `.svg`.
- Không cần ExpectedProjectRevision. Field revision từ client cũ gửi thêm sẽ được bỏ qua.

Upload chỉ lưu file private và batch retry; không kiểm tra và không tăng revision của Project. Response vẫn giữ data.projectRevision hiện tại để tương thích client, cùng data.files[].fileAttachmentId. Chưa attach thì file chưa tải được qua API hồ sơ.

Retry cùng OperationId và nội dung không upload thêm file. Cùng OperationId nhưng đổi nội dung trả 409; actor khác không được replay batch.

## Sửa tài liệu và thay file

PATCH /api/projects/{id}/documents/{documentId} cho phép gửi fileAttachmentId mới:

```json
{
  "fileAttachmentId": 123,
  "displayName": "Hợp đồng cập nhật"
}
```

File mới phải là file private thuộc cùng Project và chưa gắn vào tài liệu hiện hành khác. Giữ nguyên ID tài liệu; đổi liên kết file và cập nhật metadata được gửi. Không gửi fileAttachmentId thì giữ file hiện tại. Metadata không gửi giữ nguyên; displayName gửi rỗng dùng tên file mới.

POST tạo và PATCH sửa tài liệu không cần expectedProjectRevision; field legacy này trong JSON được nhận diện nhưng bỏ qua. Backend khóa dòng Project và áp dụng các field gửi lên vào dữ liệu hiện tại; nếu hai lần sửa cùng field thì lần lưu sau cùng có hiệu lực. Lưu thành công vẫn tăng revision nội bộ một lần và response giữ data.projectRevision để tương thích các phần khác. API xóa tài liệu và các thao tác ngoài luồng upload/tạo/sửa tài liệu vẫn giữ revision guard hiện có.

FE thực hiện upload -> PATCH với fileAttachmentId mới. Nếu chỉ sửa metadata thì bỏ qua upload. Sau thành công tải lại chi tiết/danh sách để dùng tên và URL file mới.

File cũ không còn tải được qua API hồ sơ nếu không còn gắn vào tài liệu hiện hành nào. Không xóa bytes/file attachment cũ, không tạo quy trình phiên bản hay thay đổi schema.

## Kiểm chứng

Build CoreApi.sln thành công, 0 lỗi; có cảnh báo package/OpenAPI sẵn có trên nhánh nền. 39 kiểm tra đã qua, gồm handler, validator, JSON compatibility và HTTP qua các route Dossier thực tế trên localhost: upload không revision, retry cùng batch, thay file giữ ID/metadata, tạo/sửa không revision, chặn file khác Project/file không private/file đã gắn, và tải file cũ/mới sau thay.

Harness dùng repository và storage bộ nhớ cùng cơ chế xác thực kiểm thử; chưa kiểm chứng transaction/EF persistence trên PostgreSQL, storage thật hoặc phân quyền triển khai. Không khởi động host ứng dụng, không mở DB ứng dụng và không tạo/chạy migration. Harness và tài nguyên kiểm thử tạm đã được dọn, không bổ sung test project vào solution.
