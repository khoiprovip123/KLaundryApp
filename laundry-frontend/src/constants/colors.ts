/**
 * Bảng màu thống nhất của KLaundryApp — NGUỒN DUY NHẤT cho mọi giá trị màu.
 *
 * - Component Chakra: dùng token Chuakra bình thường (`color="gray.500"`, `colorScheme="blue"`)
 *   — theme.ts import scales từ file này nên token luôn khớp hex ở dưới.
 * - Nơi KHÔNG hiểu Chakra token (recharts/SVG, HTML in, CSS thô): import hex trực tiếp
 *   từ `palette` thay vì viết hex tay.
 *
 * Scales theo Tailwind (đồng bộ aesthetic slate của theme).
 */

export const palette = {
	/** Neutral chính của app (Tailwind slate) — theme map thành Chakra `gray`. */
	slate: {
		50: '#F8FAFC',
		100: '#F1F5F9',
		200: '#E2E8F0',
		300: '#CBD5E1',
		400: '#94A3B8',
		500: '#64748B',
		600: '#475569',
		700: '#334155',
		800: '#1E293B',
		900: '#0F172A',
	},
	/** Accent chính — Chakra `blue` / `brand`. */
	blue: {
		50: '#EFF6FF',
		100: '#DBEAFE',
		200: '#BFDBFE',
		300: '#93C5FD',
		400: '#60A5FA',
		500: '#3B82F6',
		600: '#2563EB',
		700: '#1D4ED8',
		800: '#1E40AF',
		900: '#1E3A8A',
	},
	/** Thành công / tiền đã trả — Chakra `green`. */
	green: {
		50: '#F0FDF4',
		100: '#DCFCE7',
		200: '#BBF7D0',
		300: '#86EFAC',
		400: '#4ADE80',
		500: '#22C55E',
		600: '#16A34A',
		700: '#15803D',
		800: '#166534',
		900: '#14532D',
	},
	/** Lỗi / xoá / nợ — Chakra `red`. */
	red: {
		50: '#FEF2F2',
		100: '#FEE2E2',
		200: '#FECACA',
		300: '#FCA5A5',
		400: '#F87171',
		500: '#EF4444',
		600: '#DC2626',
		700: '#B91C1C',
		800: '#991B1B',
		900: '#7F1D1D',
	},
	/** Cảnh báo / chờ xử lý — Chakra `orange`. */
	orange: {
		50: '#FFF7ED',
		100: '#FFEDD5',
		200: '#FED7AA',
		300: '#FDBA74',
		400: '#FB923C',
		500: '#F97316',
		600: '#EA580C',
		700: '#C2410C',
		800: '#9A3412',
		900: '#7C2D12',
	},
	/** Dữ liệu dùng chung / global — Chakra `purple`. */
	purple: {
		50: '#FAF5FF',
		100: '#F3E8FF',
		200: '#E9D5FF',
		300: '#D8B4FE',
		400: '#C084FC',
		500: '#A855F7',
		600: '#9333EA',
		700: '#7E22CE',
		800: '#6B21A8',
		900: '#581C87',
	},
	/** Xanh ngọc — màu phụ cho biểu đồ đa chuỗi. */
	teal: {
		50: '#F0FDFA',
		100: '#CCFBF1',
		200: '#99F6E4',
		300: '#5EEAD4',
		400: '#2DD4BF',
		500: '#14B8A6',
		600: '#0D9488',
		700: '#0F766E',
		800: '#115E59',
		900: '#134E4A',
	},
} as const;

export type PaletteName = keyof typeof palette;

/** Màu semantic chính — dùng cho chart/logo/illustration khi cần 1 giá trị hex duy nhất. */
export const semanticColors = {
	primary: palette.blue[600], // #2563EB — accent chính
	success: palette.green[600], // #16A34A
	danger: palette.red[600], // #DC2626
	warning: palette.orange[600], // #EA580C
	info: palette.blue[500], // #3B82F6
	muted: palette.slate[400], // #94A3B8 — text phụ/axis
	surface: palette.slate[50], // #F8FAFC — nền page
	border: palette.slate[200], // #E2E8F0 — viền card/lưới chart
} as const;

/** Chuỗi màu cho chart đa chuỗi (recharts) — thứ tự ổn định theo role. */
export const chartSeries = [
	palette.blue[600], // doanh thu / chính
	palette.teal[500], // phụ 1
	palette.orange[500], // phụ 2
	palette.purple[500], // phụ 3
	palette.slate[400], // còn lại / other
] as const;
