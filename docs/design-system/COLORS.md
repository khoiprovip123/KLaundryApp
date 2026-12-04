# Colors

Nguồn duy nhất: `src/constants/colors.ts`. `theme.ts` map các scale này vào Chakra token — hex ở đây luôn khớp Chakra token và recharts.

## Neutral — slate (Chakra `gray`)

Nền page `gray.50` (#F8FAFC) · surface/card `white` · viền `gray.200` (#E2E8F0) · text chính `gray.800`, phụ `gray.600`, chi tiết `gray.400/500`.

## Accent chính — blue (`brand` = blue)

Hành động chính, link, focus: **`blue.600` #2563EB** (`semanticColors.primary`). Hover đậm hơn 700. Nền nhấn `blue.50`.

## Semantic

| Token | Hex | Dùng cho |
|---|---|---|
| `green.600` / `success` | #16A34A | Thành công, đã thanh toán, hoạt động |
| `red.600` / `danger` | #DC2626 | Lỗi, xoá, tiền còn nợ |
| `orange.600` / `warning` | #EA580C | Chờ xử lý, thanh toán một phần |
| `blue.500` / `info` | #3B82F6 | Thông tin |
| `purple` | scale đầy | Dữ liệu global / dùng chung (portal admin) |
| `teal.500` | #14B8A6 | Chuỗi phụ biểu đồ |

Quy ước: badge trạng thái = `colorScheme` trên `Badge`/`OrderStatusBadge`; tiền "còn lại" > 0 → `red.600`, = 0 → `green.600`.

## Charts

`chartSeries` (thứ tự cố định): `blue.600, teal.500, orange.500, purple.500, slate.400`. Màu một giá trị: `semanticColors.muted` (axis), `border` (gridline).

## Quy tắc

- Không gradient, không hex tay trong component. Nơi không hiểu Chakra token (SVG, HTML in) import từ `constants/colors.ts`.
- Chữ trên nền màu phải đạt contrast ≥ 4.5:1 (badge dùng scale 50/100 nền + 700 chữ).
