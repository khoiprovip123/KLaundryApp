# Responsive

Breakpoints Chakra mặc định — các mốc app thực sự dùng: **`md` (768)** và **`lg` (992)**.

| Mốc | Layout |
|---|---|
| < 768 (375–430 phone) | Card list (qua DataTable), sidebar → Drawer, PageHeader actions stack dọc, Pagination thu gọn "Trang x/y", form 1 cột |
| 768–991 (tablet) | Vẫn card list của DataTable (không phải table ép nhỏ), content max-width sidebar co |
| ≥ 992 (laptop/desktop) | Sidebar cố định (AppShell), table sticky-header, filter bar ngang, 1440+ content tự nhiên co giãn |

## Quy tắc

- **Danh sách = `DataTable`** — tự lo table↔card. Không tự viết display-switch.
- Chiều ngang: không bao giờ scroll ngang trang (`overflow-x hidden` đã ở body, `min-width 320`); cột dư chỗ dùng `noOfLines={1}` + `maxW`.
- Filter bar: `flexWrap` + `flex base '1 1 100%'` cho ô tìm kiếm, DateRange cố định 240px.
- Nút bấm cảm ứng: IconButton `size="sm"` trở lên (32px tối thiểu trong table; ngoài table dùng md 40px).
- Tabs filter nhiều trạng thái: `overflowX auto` + `className="no-scrollbar"`.
- Giá trị spacing responsive chuẩn: page padding `px { base: 4, md: 5 }`, gap 2–3.
- Kiểm tra khi làm UI mới: 375 / 768 / 1024 / 1440.
