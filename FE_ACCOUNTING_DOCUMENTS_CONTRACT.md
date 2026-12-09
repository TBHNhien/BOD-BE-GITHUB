# Hợp đồng API & Hướng dẫn Mapping UI — Hồ Sơ Kế Toán (Accounting Documents)

Tài liệu này mô tả ý tưởng nghiệp vụ, cách ánh xạ các thành phần giao diện với API backend và chi tiết từng trường dữ liệu cho tính năng **Hồ Sơ Kế Toán** trên nhánh `feat/accounting-documents`.

---

## 1. Ý tưởng tổ chức 2 màn hình

Tính năng gồm **2 điểm chạm riêng biệt** trên giao diện:

1. **Trang Nhập liệu Hồ Sơ Kế Toán (chỗ lưu trữ & quản lý riêng):**
   - Dành cho Kế toán / Admin quản lý toàn bộ file hồ sơ kế toán theo từng **Năm** và từng **Danh mục** (BCTC, BHXH, Thuế và các danh mục mở rộng trong tương lai).
   - Có khu vực quản lý **Danh mục động** (thêm mới, đổi tên, sắp xếp thứ tự hiển thị, tắt/bật danh mục, xóa mềm) để mở rộng loại hồ sơ mà không cần sửa code.
   - Cho phép tạo mới hồ sơ kèm upload file (1 bước), chỉnh sửa metadata/trạng thái, thay file, xem hoặc tải file và xóa hồ sơ.

2. **Widget "Hồ Sơ Kế Toán" trên màn hình Điều Hành (chỉ đọc):**
   - Dành cho BOD xem nhanh hồ sơ kế toán theo **Năm** đang chọn ở góc phải màn hình Điều Hành (ví dụ: `Năm 2026`).
   - Tự động gom nhóm hồ sơ theo từng danh mục (`Báo cáo tài chính (BCTC)`, `Bảo hiểm xã hội (BHXH)`, `Thuế`...) đúng thứ tự `sortOrder`.
   - Danh mục nào chưa có hồ sơ trong năm đang chọn sẽ không xuất hiện trên widget Điều Hành.
   - Mỗi dòng chỉ hiển thị thông tin tóm tắt + nút **Xem / Tải file** (không có nút thêm/sửa/xóa trên màn Điều Hành).

---

## 2. Phân quyền & hiển thị chức năng

| Mã quyền | Phạm vi áp dụng trên UI |
| --- | --- |
| `Dashboard.ExecutiveRead` | Xem widget **Hồ Sơ Kế Toán** và bấm **Xem / Tải file** ngay trên màn hình Điều Hành (không cần quyền nhập liệu). |
| `AccountingDocument.ReadAll` | Truy cập trang Nhập liệu Hồ Sơ Kế Toán, xem danh sách danh mục, danh sách hồ sơ và xem/tải file. |
| `AccountingDocument.Create` | Hiển thị nút **Thêm hồ sơ** và nút **Thêm danh mục**. |
| `AccountingDocument.Update` | Hiển thị nút **Sửa hồ sơ** (đổi thông tin, đổi trạng thái, thay file) và **Sửa danh mục**. |
| `AccountingDocument.Delete` | Hiển thị nút **Xóa hồ sơ** và **Xóa danh mục**. |

---

## 3. Quy ước dữ liệu chung

- **Wrapper response:** Toàn bộ API JSON trả về theo chuẩn `AppResponse<T>`:
  ```json
  {
    "result": true,
    "statusCode": 200,
    "message": "Success",
    "traceId": "...",
    "data": ...
  }
  ```
- **JSON naming:** `camelCase`, enum trả về dạng **chuỗi** (không dùng số).
- **Trạng thái hồ sơ (`status`):**
  | Giá trị API | Nhãn hiển thị gợi ý | Ý nghĩa |
  | --- | --- | --- |
  | `RECONCILING` | Đang đối soát | Hồ sơ đã tải lên, đang trong quá trình kiểm tra/đối soát (mặc định khi tạo mới). |
  | `CLOSED` | Đã chốt sổ | Hồ sơ đã hoàn tất/chốt sổ. |
- **Ràng buộc file:**
  - Nhận `.pdf`, Word (`.doc`, `.docx`), Excel (`.xls`, `.xlsx`), PNG (`.png`) và JPEG (`.jpg`, `.jpeg`). Backend kiểm tra đuôi và nội dung theo định dạng.
  - Dung lượng: `> 0` và `<= 20 MB` (`20,971,520` bytes).
  - Dung lượng trả về là `fileSizeBytes` (số byte) → FE tự định dạng hiển thị (VD: `2.4 MB`, `920 KB`).
- **Ngày tài liệu (`documentDate`):** Chuỗi ISO `YYYY-MM-DD` (VD: `"2026-12-02"`), FE định dạng hiển thị `dd/MM/yyyy` (VD: `02/12/2026`).
- **Bảo mật file:** Hồ sơ kế toán được lưu private, **không có URL public** dưới `/files/*`. Để xem hoặc tải file, FE gọi API stream có đính kèm `Authorization: Bearer <token>`.

---

## 4. Mapping trang Nhập liệu Hồ Sơ Kế Toán

### 4.1. Quản lý Danh mục Hồ Sơ Kế Toán (Danh mục động)

Hệ thống khởi tạo sẵn 3 danh mục mặc định:
1. `BCTC` — `Báo cáo tài chính (BCTC)` (`sortOrder: 10`)
2. `BHXH` — `Bảo hiểm xã hội (BHXH)` (`sortOrder: 20`)
3. `TAX` — `Thuế` (`sortOrder: 30`)

#### A. Lấy danh sách danh mục
- **Endpoint:** `GET /api/accounting-document-categories`
- **Quyền:** `AccountingDocument.ReadAll`
- **Query params:**
  | Field | Kiểu | Bắt buộc | Mục đích |
  | --- | --- | --- | --- |
  | `q` | `string` | Không | Tìm theo mã hoặc tên danh mục (hỗ trợ tiếng Việt không dấu). |
  | `isActive` | `boolean` | Không | Truyền `true` khi load dropdown chọn danh mục cho form **Thêm hồ sơ mới**; bỏ trống khi load bảng quản trị danh mục. |
- **Response `data`:** Danh sách `AccountingDocumentCategoryResponse[]` (đã sắp xếp sẵn theo `sortOrder`, `name`, `id`):
  | Field | Kiểu | Ý nghĩa |
  | --- | --- | --- |
  | `id` | `number` | ID danh mục (dùng làm `categoryId` khi tạo/lọc hồ sơ). |
  | `code` | `string` | Mã duy nhất do hệ thống tự sinh (không sửa được). |
  | `name` | `string` | Tên danh mục hiển thị. |
  | `sortOrder` | `number` | Thứ tự hiển thị (số nhỏ đứng trước). |
  | `isActive` | `boolean` | Trạng thái đang sử dụng / tạm ẩn khi tạo hồ sơ mới. |
  | `createdAt`, `lastModifiedAt` | `string (UTC)` | Thời điểm tạo / cập nhật. |

#### B. Tạo danh mục mới
- **Endpoint:** `POST /api/accounting-document-categories` (`application/json`)
- **Quyền:** `AccountingDocument.Create`
- **Request body:**
  | Field | Kiểu | Bắt buộc | Quy tắc |
  | --- | --- | --- | --- |
  | `name` | `string` | Có | Không rỗng, tối đa 200 ký tự. Backend tự sinh `code` từ `name`. |
  | `sortOrder` | `number` | Không | Số nguyên `>= 0` (mặc định `0`). |
  | `isActive` | `boolean` | Không | Mặc định `true`. |
- **Response:** HTTP `201 Created`, trả về `AccountingDocumentCategoryResponse`.

#### C. Cập nhật danh mục
- **Endpoint:** `PUT /api/accounting-document-categories/{id}` (`application/json`)
- **Quyền:** `AccountingDocument.Update`
- **Request body:** Giống Tạo danh mục mới (`name`, `sortOrder`, `isActive`).
- **Lưu ý nghiệp vụ:** Khi chuyển `isActive = false`, danh mục bị ẩn khỏi dropdown tạo mới nhưng các hồ sơ cũ thuộc danh mục đó vẫn hiển thị bình thường.

#### D. Xóa danh mục
- **Endpoint:** `DELETE /api/accounting-document-categories/{id}`
- **Quyền:** `AccountingDocument.Delete`
- **Lưu ý nghiệp vụ:** Xóa mềm (`soft delete`). Các hồ sơ đã gắn với danh mục này trước đó không bị mất và vẫn giữ nguyên tên danh mục khi hiển thị.

---

### 4.2. Danh sách & Bộ lọc Hồ Sơ Kế Toán (Trang nhập liệu)

- **Endpoint:** `GET /api/accounting-documents`
- **Quyền:** `AccountingDocument.ReadAll`
- **Query params (ánh xạ trực tiếp từ thanh filter trên trang nhập liệu):**
  | Field | Kiểu | Bắt buộc | Quy tắc & Ý nghĩa |
  | --- | --- | --- | --- |
  | `year` | `number` | Không | Lọc theo năm (`2000`–`2100`), VD: `2026`. |
  | `categoryId` | `number` | Không | Lọc theo tab / dropdown danh mục đang chọn. |
  | `status` | `string` | Không | `RECONCILING` hoặc `CLOSED`. |
  | `search` | `string` | Không | Tìm theo tiêu đề hồ sơ, nhãn kỳ (`periodLabel`) hoặc tên file (tối đa 200 ký tự). |
- **Response `data`:** Danh sách `AccountingDocumentResponse[]` (đã sắp theo thứ tự danh mục `sortOrder` → `documentDate` mới nhất → `id` giảm dần):
  | Field | Kiểu | Ánh xạ hiển thị |
  | --- | --- | --- |
  | `id` | `number` | ID hồ sơ (dùng cho Sửa, Xóa, Xem / Tải file). |
  | `categoryId` | `number` | ID danh mục. |
  | `categoryCode` | `string` | Mã danh mục (`BCTC`, `BHXH`, `TAX`...). |
  | `categoryName` | `string` | Tên nhóm danh mục. |
  | `year` | `number` | Năm áp dụng / năm hiển thị trên Điều Hành (VD: `2026`). |
  | `title` | `string` | Tiêu đề chính của dòng hồ sơ (VD: `Báo cáo tài chính Quý 4/2026`). |
  | `periodLabel` | `string \| null` | Nhãn kỳ hiển thị gọn (VD: `Q4/2026`, `T11/2026`, `2025`). Nếu `null` thì ẩn phần nhãn kỳ. |
  | `documentDate` | `string (YYYY-MM-DD)` | Ngày tài liệu / ngày chốt (VD: `2026-12-02` → `02/12/2026`). |
  | `status` | `string` | Badge trạng thái: `RECONCILING` (*Đang đối soát*) / `CLOSED` (*Đã chốt sổ*). |
  | `fileAttachmentId` | `number` | ID bản ghi file đính kèm. |
  | `fileName` | `string` | Tên file hiển thị dòng phụ (VD: `BCTC_Quy_4_2026_Mebisoft.pdf`). |
  | `fileSizeBytes` | `number` | Dung lượng file theo byte → format thành `MB`/`KB`. |
  | `contentType` | `string` | MIME của file lưu trên backend (ví dụ `application/pdf`, `image/png` hoặc `application/vnd.ms-excel`). |
  | `createdAt`, `lastModifiedAt` | `string (UTC)` | Thời gian tạo / cập nhật gần nhất. |

---

### 4.3. Form Tạo mới Hồ Sơ Kế Toán (Upload file)

- **Endpoint:** `POST /api/accounting-documents`
- **Content-Type:** `multipart/form-data`
- **Quyền:** `AccountingDocument.Create`
- **Các field trong form:**
  | Form field | Kiểu | Bắt buộc | Quy tắc & Gợi ý UX |
  | --- | --- | --- | --- |
  | `categoryId` | `number` | **Có** | Chọn từ danh mục đang hoạt động (`GET /api/accounting-document-categories?isActive=true`). |
  | `year` | `number` | **Có** | Năm hiển thị trên bộ lọc Điều Hành (`2000`–`2100`), nên mặc định theo năm đang chọn trên bộ lọc trang. |
  | `title` | `string` | **Có** | Tên hồ sơ, không rỗng, tối đa 250 ký tự. |
  | `periodLabel` | `string` | Không | Nhãn kỳ tự do, tối đa 100 ký tự (VD: `Q4/2026`, `T11/2026`, `2025`). |
  | `documentDate` | `string (YYYY-MM-DD)` | Không | Ngày tài liệu/ngày chốt. Nếu bỏ trống, backend tự lấy ngày hiện tại (UTC). |
  | `status` | `string` | Không | `RECONCILING` hoặc `CLOSED` (mặc định `RECONCILING`). |
  | `file` | `File` | **Có** | File thuộc định dạng hỗ trợ, dung lượng `<= 20 MB`. |
- **Response:** HTTP `201 Created`, `data` là `AccountingDocumentResponse`.

---

### 4.4. Form Cập nhật Hồ Sơ Kế Toán (Sửa thông tin / Đổi trạng thái / Thay file)

- **Endpoint:** `PUT /api/accounting-documents/{id}`
- **Content-Type:** `multipart/form-data`
- **Quyền:** `AccountingDocument.Update`
- **Các field trong form:**
  | Form field | Kiểu | Bắt buộc | Quy tắc & Gợi ý UX |
  | --- | --- | --- | --- |
  | `categoryId` | `number` | **Có** | Cho phép giữ nguyên danh mục cũ (kể cả khi danh mục cũ đã bị tắt `isActive = false`). Nếu đổi sang danh mục mới thì danh mục mới phải đang `isActive = true`. |
  | `year` | `number` | **Có** | `2000`–`2100`. |
  | `title` | `string` | **Có** | Không rỗng, tối đa 250 ký tự. |
  | `periodLabel` | `string` | Không | Truyền rỗng/bỏ trống nếu muốn xóa nhãn kỳ. |
  | `documentDate` | `string (YYYY-MM-DD)` | Không | Nếu không truyền, giữ nguyên `documentDate` hiện có. |
  | `status` | `string` | **Có** | `RECONCILING` hoặc `CLOSED` (cho phép chuyển qua lại trực tiếp). |
  | `file` | `File` | **Không** | Chỉ gửi khi người dùng chọn thay thế file mới; bỏ qua nếu chỉ sửa metadata/trạng thái. Khi thay file mới thành công, backend tự dọn file cũ. |
- **Response:** HTTP `200 OK`, `data` là `AccountingDocumentResponse` mới nhất.

---

### 4.5. Xóa Hồ Sơ Kế Toán

- **Endpoint:** `DELETE /api/accounting-documents/{id}`
- **Quyền:** `AccountingDocument.Delete`
- **Response:** HTTP `200 OK` (xóa mềm, hồ sơ biến mất khỏi cả trang nhập liệu và màn hình Điều Hành).

---

### 4.6. Xem / Tải file từ trang Nhập liệu

- **Endpoint:** `GET /api/accounting-documents/{id}/file?download=false`
- **Quyền:** `AccountingDocument.ReadAll`
- **Hành vi:**
  - `download=false` (mặc định): trả `Content-Type` theo định dạng file. PDF và ảnh PNG/JPEG dùng `Content-Disposition: inline` để xem trực tiếp. Word và Excel dùng `Content-Disposition: attachment` để tải xuống.
  - `download=true`: trả `Content-Disposition: attachment` kèm tên file gốc → tải file xuống máy.
  - Vì endpoint yêu cầu `Authorization: Bearer <token>`, không gắn trực tiếp URL vào `<a href>` hoặc `<iframe src>` thuần nếu trình duyệt không tự gửi header token; FE gọi qua HTTP client có token để lấy binary/blob rồi mở xem hoặc tải xuống.

---

## 5. Mapping Widget "Hồ Sơ Kế Toán" trên màn hình Điều Hành

### 5.1. Lấy danh sách Hồ Sơ Kế Toán đã gom nhóm theo danh mục

- **Endpoint:** `GET /api/v1/dashboard/executive/accounting-documents?year=2026`
- **Quyền:** `Dashboard.ExecutiveRead`
- **Query params:**
  | Field | Kiểu | Bắt buộc | Ý nghĩa |
  | --- | --- | --- | --- |
  | `year` | `number` | Không | Ánh xạ từ dropdown chọn **Năm** ở góc phải màn hình Điều Hành. Nếu không truyền, backend mặc định lấy năm hiện tại. |
- **Response `data`:** Danh sách `AccountingDocumentCategoryGroupResponse[]` (đã gom nhóm và sắp xếp sẵn, FE chỉ cần render trực tiếp theo nhóm):
  ```json
  [
    {
      "categoryId": 1,
      "categoryCode": "BCTC",
      "categoryName": "Báo cáo tài chính (BCTC)",
      "sortOrder": 10,
      "documents": [
        {
          "id": 12,
          "categoryId": 1,
          "categoryCode": "BCTC",
          "categoryName": "Báo cáo tài chính (BCTC)",
          "year": 2026,
          "title": "Báo cáo tài chính Quý 4/2026",
          "periodLabel": "Q4/2026",
          "documentDate": "2026-12-02",
          "status": "RECONCILING",
          "fileAttachmentId": 45,
          "fileName": "BCTC_Quy_4_2026_Mebisoft.pdf",
          "fileSizeBytes": 2516582,
          "contentType": "application/pdf"
        }
      ]
    }
  ]
  ```
- **Ánh xạ từng vị trí trong card Hồ Sơ Kế Toán trên màn Điều Hành:**
  - Tiêu đề nhóm → `group.categoryName`
  - Dòng tiêu đề đậm → `doc.title`
  - Dòng tên file phụ → `doc.fileName`
  - Dòng metadata dưới cùng → `doc.periodLabel` · format(`doc.fileSizeBytes`) · format(`doc.documentDate`, `dd/MM/yyyy`)
  - Badge trạng thái → `doc.status` (`RECONCILING` = vàng *Đang đối soát*, `CLOSED` = xanh *Đã chốt sổ*)
  - Nút **Xem / Tải file** → gọi endpoint ở mục 5.2 bên dưới theo `doc.id`.

### 5.2. Xem / Tải file từ màn hình Điều Hành

- **Endpoint:** `GET /api/v1/dashboard/executive/accounting-documents/{id}/file?download=false`
- **Quyền:** `Dashboard.ExecutiveRead`
- **Lưu ý:** Giống hệt cơ chế mục 4.6, nhưng sử dụng endpoint dưới `/api/v1/dashboard/executive/...` để người dùng chỉ có quyền xem Dashboard Điều Hành vẫn xem hoặc tải được file mà không bị lỗi `403 Forbidden`.

---

## 6. Bảng mã lỗi FE cần xử lý

| HTTP Status | Tình huống thường gặp | Gợi ý phản hồi UI |
| --- | --- | --- |
| `400 Bad Request` | Thiếu field bắt buộc, file sai định dạng, dung lượng `> 20 MB`, `year` ngoài `2000..2100`, chọn danh mục đang ngưng sử dụng (`isActive = false`). | Hiển thị message lỗi theo field từ `ValidationProblemDetails` hoặc `message` của `AppResponse`. |
| `401 Unauthorized` | Hết phiên đăng nhập / thiếu token. | Chuyển về luồng refresh token / đăng nhập. |
| `403 Forbidden` | Thiếu quyền `AccountingDocument.*` hoặc `Dashboard.ExecutiveRead`. | Ẩn nút thao tác theo quyền hoặc thông báo không có quyền truy cập. |
| `404 Not Found` | Danh mục, hồ sơ hoặc file không tồn tại / đã bị xóa. | Thông báo không tìm thấy dữ liệu và tải lại danh sách. |
| `409 Conflict` | Trùng mã danh mục khi tạo đồng thời. | Thông báo trùng dữ liệu và cho phép thử lại. |
