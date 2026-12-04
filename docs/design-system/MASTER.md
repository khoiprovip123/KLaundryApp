# KLaundryApp Design System — MASTER

Single source of truth cho mọi phát triển frontend sau này. Đọc file này trước khi đụng vào UI.

## Stack (không thêm dependency mới khi chưa cần)

- **React 18 + TypeScript + Vite**, React Router v6 (lazy-load mọi page).
- **Chakra UI v2** là component library duy nhất: Button, Input, Select, Textarea, Checkbox, Radio, Switch, Modal, Drawer, Popover, Menu (dropdown), Tooltip, Card, Badge, Tabs, Skeleton, Toast… **dùng trực tiếp Chakra đã được theme** — không tự viết wrapper trừ khi có trong `src/components/ui/`.
- **Icons: `react-icons/fi` (Feather)** — icon duy nhất của app. Không dùng @chakra-ui/icons (đã gỡ), không dùng emoji làm icon, không thêm lucide-react (Feather ≈ Lucide).
- **recharts** cho biểu đồ, màu lấy từ `chartSeries`.
- Tailwind chỉ dùng utility class nhỏ lẻ (`.tabular-nums`, `.no-scrollbar` đã có sẵn); **preflight TẮT** vì Chakra owns the reset. Màu không bao giờ viết hex tay trong component — dùng token Chakra hoặc import `palette`/`semanticColors` từ `constants/colors.ts`.

## Nguồn token

| Cái gì | Ở đâu |
|---|---|
| Màu (nguồn duy nhất) | `src/constants/colors.ts` → xem [COLORS.md](COLORS.md) |
| Chakra theme (map palette, radius, shadow, component defaults) | `src/theme.ts` |
| Typography | Inter qua Google Fonts, cấu hình trong `theme.ts` → [TYPOGRAPHY.md](TYPOGRAPHY.md) |
| Breakpoints | Chakra mặc định (sm 480 / md 768 / lg 992 / xl 1280) → [RESPONSIVE.md](RESPONSIVE.md) |
| Component dùng lại | `src/components/ui/*` → [COMPONENTS.md](COMPONENTS.md) |

## Nguyên tắc bắt buộc

1. **Light-only** — quyết định có chủ đích (màn hình rẻ ở tiệm giặt). Không thêm dark mode.
2. Màu qua token Chakra (`color="gray.600"`, `colorScheme="blue"`); hex tay chỉ cho phép trong `constants/colors.ts` và bản in HTML.
3. Icon một thư viện: `react-icons/fi`, đặt `aria-label` cho IconButton.
4. Mọi danh sách dùng **`DataTable`** + `Pagination` + `EmptyState` — không tự viết table/card responsive.
5. Xác nhận phá hoại dùng **`ConfirmModal`**, không dùng `window.confirm`.
6. Mọi page: `PageHeader` (title + description + actions) → nội dung trong `Card`.
7. State 4 loại bắt buộc: loading (Skeleton/`isLoading`), empty (`EmptyState`), error (toast tự động bởi http wrapper — không che cả trang), success (toast).
8. Focus ring chuẩn đã ở theme (boxShadow xanh 3px). Không `outline: none` không thay thế.
9. Vietnamese-first copy; số tiền `Intl.NumberFormat('vi-VN', VND)` + `className="tabular-nums"`.

## Cấu trúc trang chuẩn

```
Box (flex column, w 100%)
├── PageHeader(title, description, actions?)   ← breadcrumbs nếu là trang detail/edit
└── Card (flex column, minH 0)
    ├── filter bar (SearchInput, Tabs, DateRangePicker…)
    ├── DataTable (table md+ / card mobile / skeleton / empty)
    └── Pagination
```

Layout shell: `components/layout/AppShell` — sidebar cố định từ `lg`, Drawer mobile; nav lọc theo permission.
