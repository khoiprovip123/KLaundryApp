# Typography

**Font duy nhất: Inter** (Google Fonts, weights 400/500/600/700), heading và body chung một family. Fallback system stack. Vietnamese-first: Inter có dấu tiếng Việt tốt, `lineHeight` body 1.6.

## Thang kích thước (Chakra token)

| Token | Size | Dùng cho |
|---|---|---|
| `xs` | 12px | Badge, meta nhỏ, table header (uppercase + letterspacing 0.06em) |
| `sm` | 14px | **Body mặc định của app** — table cell, form label, nút |
| `md` | 16px | Heading phụ, input lớn |
| `lg` | 18px | Tiêu đề modal/drawer |
| `xl`–`2xl` | 20–24px | `PageHeader` title (h1, mỗi trang đúng 1) |

## Quy ước

- `Heading` mặc định `fontWeight 600`, `letterSpacing -0.01em`, màu `gray.900`.
- `FormLabel`: `sm`, 600, `gray.700` (đã set trong theme).
- Số tiền, mã đơn, số lượng: `className="tabular-nums"` (đã có trong `style.css`).
- Trọng số phân cấp: 700 tiêu đề card mobile → 600 tiêu đề/nút/link mã → 500 tên hiển thị → 400 body → màu `gray.400-600` cho phần phụ.
- Không chữ < 12px. Độ dài dòng mô tả dùng `maxW="sm"` trong EmptyState.
