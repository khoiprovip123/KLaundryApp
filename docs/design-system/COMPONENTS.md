# Components

Hai lớp: **Chakra đã theme** (theme.ts) cho mọi primitive, và **`src/components/ui/`** cho pattern riêng của app. Không viết wrapper quanh Chakra khi Chakra + theme đủ dùng.

## `src/components/ui/` (pattern riêng của app)

| Component | Dùng khi | Ghi chú |
|---|---|---|
| `PageHeader` | Đầu mọi page | title (h1) + description + actions (stack dọc trên mobile) + breadcrumb slot |
| `DataTable` | **Mọi danh sách** | Table sticky-header từ `md`, card mobile bên dưới, skeleton khi tải trang đầu (dim 60% khi refresh), empty state qua prop `empty`. Column: `{ key, header, isNumeric?, isActions?, width?, render }`. Card mobile qua `renderMobileCard` (mặc định: danh sách nhãn/giá trị) |
| `Pagination` | Cuối mọi danh sách | Range summary + page size + số trang; tự thu gọn trên phone |
| `EmptyState` | Không có dữ liệu | icon + title + description + action |
| `StatCard` | Số liệu dashboard | |
| `PageLoader` | Load cả page (route-level) | Danh sách dùng skeleton của DataTable thay thế |
| `OrderStatusBadge` | Trạng thái đơn | Badge ngữ nghĩa theo `constants/orderStatus` |

## `src/components/` (domain + form helpers)

`SearchInput` (debounce 300ms), `DateInput`, `DateRangePicker`, `ConfirmModal` (thay `window.confirm` — type `confirm/delete/warning/…`), `Breadcrumb`, `AddressAutocomplete`, `ProtectedButton`/`ProtectedRoute` (permission), `AppErrorBoundary`, `layout/AppShell`, `layout/LoginScreen`.

## Chakra đã theme — dùng trực tiếp

- **Button**: sm (h8) cho table/toolbar, md (h10) mặc định; primary = `colorScheme="blue"`, phụ = `variant="outline"`, trong table = `variant="ghost"`. Icon-only bắt buộc `aria-label` + `title`.
- **Input/Select/Textarea**: `focusBorderColor blue.500`, error `red.400`; label luôn `FormLabel`, không placeholder-as-label.
- **Modal/Drawer**: modal xác nhận `isCentered size="md"`; form lớn / thanh toán = Drawer phải `size="md"`.
- **Card**: viền 1px `gray.200`, radius `lg`, shadow none (elevation bằng viền + nền, không chồng shadow).
- **Badge**: pill, 600, không uppercase — text tiếng Việt hiển thị nguyên văn.
- **Table**: header uppercase `gray.50`/`gray.500`; qua `DataTable`, không dùng trực tiếp.
- **Tabs**: dùng cho filter trạng thái (orders, finance) — unstyled + pill chọn `blue.50`.
- **Skeleton**: trong DataTable; dashboard có thể dùng trực tiếp.
- **Toast**: qua hook `useToast` của app (store riêng), không gọi Chakra toast trực tiếp.

## Radius & Shadow

Radius: `md` control, `lg` card, `xl` modal, `full` badge. Shadow: `xs/sm` card theo mặc định, `md` menu, `lg` modal — không shadow lớn hơn.
