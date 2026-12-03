# 01 · Product Overview – Tổng quan sản phẩm

## 1. Hệ thống là gì

**KLaundryApp** là hệ thống web quản lý hoạt động của tiệm giặt ủi, đóng gói dưới dạng **SaaS multi-tenant**: một hệ thống phục vụ nhiều cửa hàng, dữ liệu mỗi cửa hàng hoàn toàn cách ly với nhau.

- Backend: ASP.NET Core 9 + PostgreSQL
- Frontend: React + TypeScript (Chakra UI)
- Người dùng truy cập qua trình duyệt; có hỗ trợ responsive cho điện thoại

## 2. Bài toán nghiệp vụ giải quyết

Tiệm giặt ủi hằng ngày phải: nhận đồ của khách, cân/weigh, ghi dịch vụ (giặt khô, giặt ướt, ủi, giặt ghế sofa…), theo dõi đồ đang giặt, giao trả khách và thu tiền (thường thu từng phần, không phải một lần). Các bài toán cụ thể:

| Bài toán | KLaundryApp giải quyết bằng |
|---|---|
| Ghi nhận đơn nhận đồ, tính tiền theo cân (kg) hoặc theo món | Đơn hàng (Order) + Dịch vụ (Service) có giá theo đơn vị / theo kg |
| Tìm khách nhanh (khách thường không nhớ mã) | Khách hàng có "3 số cuối SĐT", tìm theo tên / SĐT / mã |
| Theo dõi đồ đang ở đâu trong quy trình | 4 trạng thái đơn: Đã nhận → Đang giặt → Đã giặt xong → Đã giao |
| Thu tiền nhiều lần, nhiều hình thức | Phiếu thu (Payment) được phân bổ (allocate) vào nhiều đơn |
| Nợ / công nợ khách | Trạng thái thanh toán đơn: unpaid / partially_paid / paid + báo cáo công nợ |
| Báo cáo doanh thu, xuất Excel cho chủ tiệm | Dashboard + Báo cáo doanh thu + Xuất Excel |
| Phân quyền nhân viên | Nhóm quyền (PermissionGroup) với 20 quyền CRUD × 5 nhóm đối tượng |
| Quản trị nền tảng (onboarding cửa hàng mới) | Admin portal riêng cho SuperAdmin |

## 3. Đối tượng sử dụng

| Đối tượng | Vai trò | Đăng nhập ở đâu |
|---|---|---|
| **SuperAdmin** | Quản trị nền tảng — tạo/quản lý cửa hàng (tenant), không thấy dữ liệu nghiệp vụ của cửa hàng | Admin portal `/admin` |
| **UserRoot (Chủ cửa hàng)** | Owner của 1 cửa hàng — toàn quyền trong cửa hàng mình, tạo tài khoản nhân viên, cấu hình dịch vụ, nhóm quyền | App portal `/app` |
| **Manager / Employee** | Nhân viên cửa hàng — nhận đơn, cập nhật trạng thái, thu tiền theo nhóm quyền được gán | App portal `/app` |
| **Customer (Khách)** | Đối tượng *được quản lý* (bản ghi Partner), hiện **chưa có** giao diện tự phục vụ — khách không đăng nhập được app | — |

## 4. Phạm vi hệ thống

**Trong phạm vi (đã có):**
- Quản lý cửa hàng (tenant) bởi SuperAdmin
- Quản lý khách hàng, dịch vụ, đơn hàng, thanh toán/phân bổ thanh toán
- Vòng đời đơn 4 trạng thái, in phiếu nhận/phiếu giao (template HTML)
- Dashboard tổng quan, báo cáo doanh thu, xuất Excel
- Quản lý nhân viên + nhóm quyền (phân quyền theo cửa hàng)
- Đăng nhập JWT + refresh token (2 scheme tách biệt Admin/App)
- Cách ly dữ liệu multi-tenant (đọc + ghi)

**Ngoài phạm vi hiện tại (chưa có trong code):**
- App/giao diện cho khách hàng cuối (khách chỉ là dữ liệu)
- Chiết khấu / khuyến mãi (không có trường discount nào)
- Ngày hẹn trả đồ (không có trường trên Order → không có cảnh báo quá hạn thực)
- Đơn vị tính ngoài kg/món là do cửa hàng tự nhập, không có quản lý kho vật tư
- Tích hợp thanh toán điện tử, SMS/ZNS thông báo khách

## 5. Các module chính

```mermaid
graph TD
    A[Admin Portal<br/>SuperAdmin] -->|quản lý| C[Company - Cửa hàng]
    C --> B[App Portal - Cửa hàng]
    B --> O[Đơn hàng]
    B --> P[Khách hàng Partner]
    B --> S[Dịch vụ]
    O --> PI[Chi tiết đơn OrderItem]
    PM[Phiếu thu Payment] --> PO[Phân bổ PaymentOrder]
    PO --> O
    B --> E[Nhân viên + Nhóm quyền]
    B --> R[Dashboard + Báo cáo + Excel]
```

Chi tiết từng module: xem [02 · Module Map](02-module-map.md).

## 6. Thuật ngữ nghiệp vụ

| Thuật ngữ | Tiếng Anh trong hệ thống | Ý nghĩa |
|---|---|---|
| Cửa hàng / Tenant | **Company** | Một tiệm giặt = 1 tenant dữ liệu. Mọi dữ liệu nghiệp vụ đều gắn `CompanyId` |
| Khách hàng | **Partner** (`IsCustomer=true`) | Người gửi đồ giặt. Một entity duy nhất dùng cho cả khách và đối tác; module "Khách hàng" chỉ thao tác các Partner là khách |
| Đơn hàng | **Order** | Phiếu nhận đồ của khách, có mã tự sinh dạng `ORD00001` |
| Dòng dịch vụ | **OrderItem** | Một dòng trong đơn: dịch vụ + số lượng/cân nặng + thành tiền. **Lưu giá và tên dịch vụ tại thời điểm tạo đơn** (snapshot) — đổi giá dịch vụ sau đó không ảnh hưởng đơn cũ |
| Dịch vụ | **Service** | Mặt hàng dịch vụ của tiệm (giặt khô, ủi…), có giá/đơn vị, có thể tính theo kg với mức cân tối thiểu / giá tối thiểu |
| Phiếu thu | **Payment** | Một lần thu tiền của khách, có mã `PAY00001`. Một phiếu thu có thể **phân bổ vào nhiều đơn** |
| Phân bổ | **PaymentOrder** | Ghi nhận phiếu thu X được áp vào đơn Y bao nhiêu tiền (`AmountAllocated`) |
| Còn lại / Công nợ | **Residual** | `Tổng tiền đơn − Đã phân bổ`. Đơn hết Residual = đã trả đủ |
| Trạng thái đơn | **OrderStatus** | `Received` → `Processing` → `Completed` → `Delivered` (xem [05](05-state-transition.md)) |
| Trạng thái thanh toán | **PaymentStatus** | `unpaid` / `partially_paid` / `paid` |
| Nhóm quyền | **PermissionGroup** | Gói 20 quyền CRUD gán cho nhiều nhân viên; lưu dạng JSON |
| Chuỗi mã | **IRSequence** | Bộ đếm sinh mã tài liệu (Order, Payment) theo từng cửa hàng, dạng `{Prefix}{5 số}` |
| Khoá kỳ | **PeriodLockDate** | Ngày hết hạn gói dịch vụ của cửa hàng; quá ngày → chủ cửa hàng không đăng nhập được |
| Phiếu nhận / phiếu giao | PrintTemplate `Receive` / `Delivery` | Template HTML in cho khách, hỗ trợ template dùng chung toàn nền tảng (`CompanyId = null`) |
