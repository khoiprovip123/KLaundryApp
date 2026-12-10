# 08 · Data Dictionary – Từ điển dữ liệu nghiệp vụ

Giải thích các trường dữ liệu quan trọng, quan hệ giữa các đối tượng, quy tắc dữ liệu. Kiểu dữ liệu nêu theo ngữ nghĩa nghiệp vụ (PK = Guid, tiền = decimal, thời gian = UTC).

## 0. Trường dùng chung (mọi bảng — `BaseEntity`)

| Trường | Kiểu | Bắt buộc | Ý nghĩa |
|---|---|---|---|
| `Id` | Guid | ✅ | Khóa chính, sinh client-side (GUID) |
| `CreatedById` / `UpdateById` | string | — | User tạo / sửa cuối |
| `DateCreated` / `LastUpdated` | DateTime UTC | ✅ | Thời gian tạo / sửa cuối (UTC) |
| `CompanyId` | Guid | — | **Tenant**. Có trên mọi entity nghiệp vụ (`ICompanyOwnedEntity`); null cho dữ liệu nền tảng (template dùng chung, nhóm quyền hệ thống) |

## 1. QUAN HỆ GIỮA CÁC ĐỐI TƯỢNG

```mermaid
erDiagram
    COMPANY ||--o{ ORDER : "sở hữu (CompanyId)"
    COMPANY ||--o{ PARTNER : ""
    COMPANY ||--o{ SERVICE : ""
    COMPANY ||--o{ PAYMENT : ""
    COMPANY ||--o{ PERMISSION_GROUP : ""
    COMPANY ||--o{ APPLICATION_USER : ""
    COMPANY ||--o{ IR_SEQUENCE : ""
    PARTNER ||--o{ ORDER : "PartnerId"
    ORDER ||--|{ ORDER_ITEM : "OrderId"
    ORDER_ITEM }o--|| SERVICE : "ServiceId (snapshot giá)"
    PARTNER ||--o{ PAYMENT : "PartnerId"
    PAYMENT ||--o{ PAYMENT_ORDER : ""
    ORDER ||--o{ PAYMENT_ORDER : ""
    PERMISSION_GROUP ||--o{ EMPLOYEE_PERMISSION_GROUP : ""
    APPLICATION_USER ||--o{ EMPLOYEE_PERMISSION_GROUP : "EmployeeId"
    APPLICATION_USER |o--o| PARTNER : "PartnerId (tùy chọn)"
```

Điểm quan trọng: **PaymentOrder** là bảng trung gian "phân bổ" — một phiếu thu chia tiền vào nhiều đơn; tổng phân bổ của đơn = `PaidAmount`.

## 2. ORDER — Đơn hàng

| Trường | Kiểu | Bắt buộc | Ý nghĩa / Quy tắc |
|---|---|---|---|
| `Code` | string | ✅ | Mã đơn `ORD00001`, sinh từ IRSequence "Order" từng cửa hàng |
| `PartnerId` | Guid? | — | Khách gửi đồ (FK Partner) |
| `Status` | string | — | `Received` / `Processing` / `Completed` / `Delivered` |
| `PaymentStatus` | string | — | `unpaid` / `partially_paid` / `paid` — tự tính lại, không đặt tay |
| `TotalPrice` | decimal | ✅ | Tổng tiền = Σ dòng (server tính lại) |
| `PaidAmount` | decimal | ✅ | Đã trả = Σ phân bổ |
| `Residual` | decimal | ✅ | Còn lại = Total − Paid. ≤ 0 → coi như trả đủ |
| `ReceivedTime` | DateTime? | — | Thời điểm nhận đồ; chỉ set 1 lần khi tạo / reset về Received |
| `RequestedPickupTime` | DateTime? | — | ⚠️ Giờ khách yêu cầu nhận đồ (chưa dùng làm cảnh báo hẹn) |
| `AddressText` | string? | — | Địa chỉ giao/nhận đồ |
| `Notes` | string? | — | Ghi chú tự do |
| `OrderItems` | collection | — | Dòng dịch vụ |
| `PaymentOrders` | collection | — | Các phân bổ thanh toán |

## 3. ORDER_ITEM — Dòng dịch vụ của đơn

| Trường | Kiểu | Bắt buộc | Ý nghĩa / Quy tắc |
|---|---|---|---|
| `ServiceId` | Guid | ✅ | Dịch vụ gốc |
| `ServiceName` | string | ✅ | **Snapshot** tên dịch vụ lúc tạo đơn |
| `UnitPrice` | decimal | ✅ | **Snapshot** đơn giá (VND) |
| `UnitOfMeasure` | string | — | Đơn vị: `kg`, `cái`, `bộ`… (chép từ Service) |
| `IsWeightBased` | bool | ✅ | Tính theo cân? |
| `Quantity` | decimal | ✅ | Số lượng (hoặc số món). ≥ 0 |
| `WeightInKg` | float? | — | Cân nặng thực (kg) nếu tính theo kg |
| `TotalPrice` | decimal | ✅ | Thành tiền dòng (FE gửi, ≥ 0) |
| `OrderId` | Guid | ✅ | Đơn cha |

## 4. SERVICE — Dịch vụ

| Trường | Kiểu | Bắt buộc | Ý nghĩa / Quy tắc |
|---|---|---|---|
| `Name` | string | ✅ | Tên dịch vụ |
| `DefaultCode` | string | ✅ | Mã dịch vụ — **không sửa được** sau tạo |
| `UnitPrice` | decimal | ✅ | Giá/đơn vị (VND) |
| `UnitOfMeasure` | string | — | Mặc định `kg` |
| `IsWeightBased` | bool | — | Mặc định false |
| `MinimumWeight` | decimal? | — | Số kg tối thiểu tính tiền (khi tính theo kg) |
| `MinimumPrice` | decimal? | — | Giá sàn VND (FE tự áp, có thể chỉnh khi tạo đơn) |
| `Description` | string | ✅ | Mô tả |
| `Active` | bool | ✅ | Tắt → không chọn được khi tạo đơn |

## 5. PARTNER — Khách hàng

| Trường | Kiểu | Bắt buộc | Ý nghĩa / Quy tắc |
|---|---|---|---|
| `Name` | string | ✅ | Tên khách |
| `Ref` | string | ✅ | Mã khách (có thể nhúng số thứ tự) |
| `DisplayName` | string | ✅ | **Tự sinh**: `[Ref] Tên - 3sốcuốiSĐT`; dùng khi tìm |
| `NameNoSign` | string | ✅ | Tên không dấu (tìm kiếm bỏ dấu) |
| `Phone` | string | — | SĐT; đổi SĐT → DisplayName cập nhật |
| `PhoneLastThreeDigits` | string? | — | 3 số cuối SĐT — **tự trích** nếu không nhập; dùng tìm nhanh |
| `IsCustomer` / `IsCompany` | bool | — | Phân loại: khách hàng / cửa hàng (module Khách chỉ hiện IsCustomer) |
| `Address`, `CityCode/Name`, `DistrictCode/Name`, `WardCode/Name` | string? | — | Địa chỉ 3 cấp |
| `SequencePrefix` / `SequenceNumber` | string / int? | — | Tách từ Ref để sort |
| `Active` | bool | ✅ | Mặc định true |
| `UserId` | string? | — | Tài khoản app liên kết (tùy chọn) |
| `Notes` | string? | — | Ghi chú |

## 6. PAYMENT — Phiếu thu

| Trường | Kiểu | Bắt buộc | Ý nghĩa / Quy tắc |
|---|---|---|---|
| `PaymentCode` | string | ✅ | `PAY00001` từ IRSequence "Payment" |
| `PartnerId` | Guid? | — | Khách nộp tiền |
| `Amount` | decimal | ✅ | Số tiền thực nhận (> 0) |
| `PaymentMethod` | string | ✅ | Chuỗi tự do; FE chuẩn hóa: `Cash`, `BankTransfer`, `Bank`, `Card`, `Other` |
| `PaymentDate` | DateTime? | — | Ngày thu |
| `Note` | string? | — | Ghi chú; khi hủy thêm `[Hủy: yyyy-MM-dd HH:mm:ss] lý do` |

> Không có trường "trạng thái" — hủy thể hiện qua phân bổ âm (PaymentOrder).

## 7. PAYMENT_ORDER — Phân bổ thanh toán (bảng nối)

| Trường | Kiểu | Ý nghĩa |
|---|---|---|
| `PaymentId` | Guid | Phiếu thu |
| `OrderId` | Guid | Đơn được áp tiền |
| `AmountAllocated` | decimal | Số tiền phân bổ; **có thể âm** (dòng hủy) |

## 8. COMPANY — Cửa hàng (tenant)

| Trường | Kiểu | Bắt buộc | Ý nghĩa / Quy tắc |
|---|---|---|---|
| `CompanyName` | string | ✅ | Tên cửa hàng (hiển thị trên app) |
| `OwnerName` | string | ✅ | Tên chủ |
| `Phone` | string | ✅ | SĐT liên hệ |
| `SubscriptionStartDate` | DateTime | ✅ | Ngày bắt đầu dùng dịch vụ |
| `PeriodLockDate` | DateTime? | — | **Ngày hết hạn gói**. `< hôm nay` → chủ cửa hàng không đăng nhập được ("Subscription expired") |
| `Active` | bool | ✅ | false = cửa hàng ngừng hoạt động (soft delete) |

## 9. APPLICATION_USER — Tài khoản đăng nhập

| Trường | Kiểu | Ý nghĩa / Quy tắc |
|---|---|---|
| `UserName` / `Email` | string | Định danh đăng nhập; chủ cửa hàng: username = email |
| `CompanyId` | Guid? | null → **không đăng nhập được app** |
| `PartnerId` | Guid? | Liên kết khách (tùy chọn) |
| `IsUserRoot` | bool | Chủ cửa hàng — toàn quyền trong cửa hàng mình; chỉ SuperAdmin tạo |
| `IsSuperAdmin` | bool | Quản trị nền tảng |
| `Active` | bool | false → không đăng nhập được |
| (Identity) | — | PasswordHash, lockout… do ASP.NET Identity quản |

## 10. PERMISSION_GROUP — Nhóm quyền

| Trường | Kiểu | Ý nghĩa / Quy tắc |
|---|---|---|
| `Name` / `Description` | string | Tên / mô tả nhóm |
| `Permissions` | JSON | **Cột JSON**: `Items` = danh sách mã quyền (từ 20 quyền chuẩn) |
| `CompanyId` | Guid? | null = nhóm hệ thống |
| `Active` | bool | Nhóm inactive → không đóng góp quyền cho thành viên |
| (nối) `EmployeePermissionGroup` | bảng | `EmployeeId` (string = user id) + `PermissionGroupId` — nhiều-nhiều user ↔ nhóm |

Quyền hiệu lực của user = union các nhóm Active của user; `IsUserRoot`/`IsSuperAdmin` bỏ qua.

## 11. REFRESH_TOKEN

| Trường | Kiểu | Ý nghĩa |
|---|---|---|
| `Token` | string | Chuỗi ngẫu nhiên (32 bytes base64) |
| `TokenType` | string | `admin` hoặc `app` — không dùng chéo |
| `UserId` / `CompanyId` | string / Guid | Chủ sở hữu |
| `ExpiresAt` | DateTime | 14 ngày từ lúc cấp |
| `RevokedAt` | DateTime? | Set khi rotate; `IsActive = RevokedAt == null && ExpiresAt > now` |

## 12. IR_SEQUENCE — Chuỗi mã tài liệu

| Trường | Kiểu | Ý nghĩa / Quy tắc |
|---|---|---|
| `Code` | string | Loại tài liệu: `Order`, `Payment`… |
| `Prefix` | string | Mặc định 3 chữ cái đầu Code uppercase (ORD, PAY) |
| `Padding` | int | Mặc định 5 → `ORD00001` |
| `NumberNext` | int | Số tiếp theo |
| `NumberIncrement` | int | Bước nhảy (1) |
| `Implementation` | string | `no_gap` — số tiêu kể cả giao dịch lỗi |

## 13. PRINT_TEMPLATE — Template phiếu in

| Trường | Kiểu | Ý nghĩa / Quy tắc |
|---|---|---|
| `TemplateType` | string | `Receive` (phiếu nhận) / `Delivery` (phiếu giao) |
| `HtmlTemplate` | string | HTML với placeholder `{{companyName}}`, `{{orderCode}}`… |
| `CssStyles` | string | CSS đi kèm |
| `IsActive` / `IsDefault` | bool | Chọn template khi in |
| `CompanyId` | Guid? | **null = dùng chung toàn nền tảng** |

## 14. Bảng giá trị chuẩn (quick reference)

**OrderStatus**: `Received` · `Processing` · `Completed` · `Delivered`
**PaymentStatus**: `unpaid` · `partially_paid` · `paid`
**PaymentMethod (FE)**: `Cash` · `BankTransfer` · `Bank` · `Card` · `Other`
**Roles**: `SuperAdmin` · `UserRoot` · `Admin` · `Manager` · `Employee` · `Customer`
**Permissions**: `{Companies|Partners|Services|Orders|Payments}.{View|Create|Update|Delete}` (20 mã)
**RefreshToken TokenType**: `admin` · `app`
**PrintTemplate Type**: `Receive` · `Delivery`
