import { extendTheme, type ThemeConfig } from '@chakra-ui/react';
import { palette } from './constants/colors';

/**
 * KLaundry design system.
 * - Neutral "slate" surfaces + a single restrained blue accent.
 * - Màu nguồn duy nhất ở `constants/colors.ts` — theme chỉ map scales đó vào Chakra,
 *   vì vậy token Chakra (`gray.500`, `blue.600`…) luôn khớp hex dùng ở recharts/print.
 * - Typography tuned for Vietnamese readability (Inter).
 * - Light-only: operational tooling must be legible on cheap shop monitors.
 */
const config: ThemeConfig = {
	initialColorMode: 'light',
	useSystemColorMode: false,
};

const focusRing = '0 0 0 3px rgba(37, 99, 235, 0.35)';

const theme = extendTheme({
	config,
	colors: {
		gray: palette.slate,
		blue: palette.blue,
		brand: palette.blue,
		green: palette.green,
		red: palette.red,
		orange: palette.orange,
		purple: palette.purple,
		teal: palette.teal,
	},
	fonts: {
		heading: "'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif",
		body: "'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif",
	},
	styles: {
		global: {
			'html, body, #root': { minHeight: '100%' },
			body: {
				bg: 'gray.50',
				color: 'gray.800',
				lineHeight: 1.6,
				WebkitFontSmoothing: 'antialiased',
				MozOsxFontSmoothing: 'grayscale',
			},
			'*': { WebkitTapHighlightColor: 'transparent' },
			'::selection': { bg: 'blue.100', color: 'blue.900' },
			// Thin, unobtrusive scrollbars for dense tables.
			'*::-webkit-scrollbar': { width: '10px', height: '10px' },
			'*::-webkit-scrollbar-thumb': {
				bg: 'gray.300',
				borderRadius: 'full',
				border: '2px solid transparent',
				backgroundClip: 'content-box',
			},
			'*::-webkit-scrollbar-thumb:hover': { bg: 'gray.400', backgroundClip: 'content-box' },
			'*::-webkit-scrollbar-track': { bg: 'transparent' },
		},
	},
	shadows: {
		xs: '0 1px 2px 0 rgba(15, 23, 42, 0.04)',
		sm: '0 1px 3px 0 rgba(15, 23, 42, 0.06), 0 1px 2px -1px rgba(15, 23, 42, 0.06)',
		md: '0 4px 12px -2px rgba(15, 23, 42, 0.08), 0 2px 6px -2px rgba(15, 23, 42, 0.05)',
		lg: '0 12px 24px -6px rgba(15, 23, 42, 0.10)',
	},
	components: {
		Button: {
			baseStyle: {
				borderRadius: 'md',
				fontWeight: 600,
				_focusVisible: { outline: 'none', boxShadow: focusRing },
			},
			sizes: {
				sm: { h: '8', px: '3', fontSize: 'sm' },
				md: { h: '10', px: '4', fontSize: 'sm' },
				lg: { h: '12', px: '5', fontSize: 'md' },
			},
		},
		Input: {
			defaultProps: { focusBorderColor: 'blue.500', errorBorderColor: 'red.400' },
			baseStyle: {
				field: {
					borderRadius: 'md',
					borderColor: 'gray.300',
					bg: 'white',
					_hover: { borderColor: 'gray.400' },
					_focusVisible: { borderColor: 'blue.500', boxShadow: focusRing },
				},
			},
			// Longhand sau shorthand `border: 1px solid` của variant outline gốc —
			// không thì màu viền bị reset về currentColor (viền đen). Select/Textarea kế thừa Input.
			variants: {
				outline: {
					field: {
						borderTopColor: 'gray.300',
						borderRightColor: 'gray.300',
						borderBottomColor: 'gray.300',
						borderLeftColor: 'gray.300',
					},
				},
			},
		},
		Select: {
			defaultProps: { focusBorderColor: 'blue.500', errorBorderColor: 'red.400' },
			baseStyle: {
				field: {
					borderRadius: 'md',
					borderColor: 'gray.300',
					bg: 'white',
					_hover: { borderColor: 'gray.400' },
					_focusVisible: { borderColor: 'blue.500', boxShadow: focusRing },
				},
			},
			// Như Input — Select dùng trực tiếp variants của Input gốc (không nhận override Input).
			variants: {
				outline: {
					field: {
						borderTopColor: 'gray.300',
						borderRightColor: 'gray.300',
						borderBottomColor: 'gray.300',
						borderLeftColor: 'gray.300',
					},
				},
			},
		},
		Textarea: {
			defaultProps: { focusBorderColor: 'blue.500', errorBorderColor: 'red.400' },
			baseStyle: {
				borderRadius: 'md',
				borderColor: 'gray.300',
				bg: 'white',
				_hover: { borderColor: 'gray.400' },
				_focusVisible: { borderColor: 'blue.500', boxShadow: focusRing },
			},
			// Textarea gom variant outline từ Input gốc lúc load module → phải override riêng (không có .field).
			variants: {
				outline: {
					borderTopColor: 'gray.300',
					borderRightColor: 'gray.300',
					borderBottomColor: 'gray.300',
					borderLeftColor: 'gray.300',
				},
			},
		},
		FormLabel: {
			baseStyle: { fontSize: 'sm', fontWeight: 600, color: 'gray.700', mb: 2 },
		},
		Heading: {
			baseStyle: { fontWeight: 600, letterSpacing: '-0.01em', color: 'gray.900' },
		},
		Card: {
			baseStyle: {
				container: {
					borderWidth: '1px',
					borderColor: 'gray.200',
					borderRadius: 'lg',
					boxShadow: 'none',
					overflow: 'hidden',
				},
				header: { px: { base: 4, md: 5 }, py: 4 },
				body: { px: { base: 4, md: 5 }, py: 4 },
				footer: { px: { base: 4, md: 5 }, py: 4 },
			},
		},
		Badge: {
			baseStyle: {
				textTransform: 'none',
				fontWeight: 600,
				borderRadius: 'full',
				px: 2.5,
				py: 0.5,
				fontSize: 'xs',
			},
		},
		Table: {
			baseStyle: {
				th: {
					bg: 'gray.50',
					color: 'gray.500',
					fontSize: 'xs',
					fontWeight: 600,
					letterSpacing: '0.06em',
					textTransform: 'uppercase',
					borderColor: 'gray.200',
					py: 3,
					whiteSpace: 'nowrap',
				},
				td: { borderColor: 'gray.100', py: 3 },
				tbody: { tr: { _hover: { bg: 'gray.50' } } },
			},
			variants: {
				simple: {
					th: {
						bg: 'gray.50',
						color: 'gray.500',
						fontSize: 'xs',
						fontWeight: 600,
						letterSpacing: '0.06em',
						textTransform: 'uppercase',
						borderColor: 'gray.200',
						// Longhand sau shorthand `borderBottom` của variant gốc — không thì màu bị reset về currentColor (viền đen)
						borderBottomColor: 'gray.200',
					},
					td: { borderColor: 'gray.100', borderBottomColor: 'gray.100' },
				},
			},
		},
		Modal: {
			baseStyle: { dialog: { borderRadius: 'xl', boxShadow: 'lg' } },
		},
		Drawer: {
			baseStyle: { dialog: { bg: 'white' } },
		},
		Menu: {
			baseStyle: {
				list: {
					borderRadius: 'lg',
					borderColor: 'gray.200',
					boxShadow: 'md',
					py: 1,
				},
				item: { borderRadius: 'md', mx: 1, fontWeight: 500 },
			},
		},
		Tabs: {
			baseStyle: { tab: { fontWeight: 600, fontSize: 'sm' } },
		},
		Tooltip: {
			baseStyle: {
				bg: 'gray.800',
				color: 'white',
				borderRadius: 'md',
				fontSize: 'xs',
				px: 2,
				py: 1,
			},
		},
	},
});

export default theme;
