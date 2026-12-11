import React, { useEffect, useMemo, useRef, useState } from 'react';
import { Box, Input, Text } from '@chakra-ui/react';

/**
 * Ô địa chỉ khách hàng có gợi ý phường/xã — nguồn dữ liệu: snapshot của
 * diachiviet.com (34 tỉnh + 3.321 phường/xã chính thức sau sáp nhập + 10.067
 * phường/xã cũ và map về tên mới). Chỉ dùng để SEARCH + GỢI Ý: chọn gợi ý
 * chỉ điền text vào ô địa chỉ, không lưu code/liên kết vào DB.
 *
 * Không cần API key, chạy offline trên trình duyệt (search trong memory).
 */
type Province = { name: string };

type SuggestItem = { label: string; sub: string; composed: string; haystack: string };

type Dataset = {
	/** Tỉnh/thành mới: [tên, slug, prefix bưu chính]. */
	p: [string, string, string][];
	/** Phường/xã mới: [tên (kèm "Phường"/"Xã"), index tỉnh, mã bưu chính]. */
	w: [string, number, string][];
	/** Phường/xã cũ: [tên, index tỉnh, index huyện cũ, [index phường mới]]. */
	o: [string, number, number, number[]][];
	/** Phường cũ đổi tên đặc biệt: [tên, index tỉnh, "huyện cũ, tỉnh cũ", [index phường mới], …]. */
	x?: [string, number, string, number[], string, string][];
};

// ponytail: snapshot tĩnh 1 lần (v3) — diachiviet.com cập nhật dataset (số hiệu
// ?v= mới trên site) thì tải lại file public/data/diachiviet-suggest.json.
const DATA_URL = '/data/diachiviet-suggest.json';
let cache: Promise<SuggestItem[]> | null = null;

/** Bỏ dấu + lowercase — khớp "ben nghe" → "Phường Bến Nghé". */
const fold = (s: string) =>
	s.normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/đ/g, 'd').replace(/Đ/g, 'D').toLowerCase();

async function loadItems(): Promise<SuggestItem[]> {
	const res = await fetch(DATA_URL);
	const data: Dataset = await res.json();
	const provinces: Province[] = data.p.map((p) => ({ name: p[0] }));
	const items: SuggestItem[] = [];
	const composedOf = (wardIdx: number) => `${data.w[wardIdx][0]}, ${provinces[data.w[wardIdx][1]]?.name ?? ''}`;

	// Phường/xã mới — nguồn chính.
	data.w.forEach((w) => {
		const province = provinces[w[1]]?.name ?? '';
		items.push({
			label: w[0],
			sub: province,
			composed: `${w[0]}, ${province}`,
			haystack: `${fold(w[0])} ${fold(province)}`,
		});
	});

	// Phường/xã cũ (trước sáp nhập) — khách hay ghi địa chỉ cũ.
	// Chọn gợi ý cũ vẫn điền tên phường MỚI chính thức.
	data.o.forEach((old) => {
		const targets = (old[3] ?? []).filter((i) => data.w[i]);
		if (targets.length === 0) return;
		const province = provinces[old[1]]?.name ?? '';
		const targetNames = targets.map((i) => data.w[i][0]).join(', ');
		items.push({
			label: old[0],
			sub: `cũ · nay thuộc ${targetNames} · ${province}`,
			composed: composedOf(targets[0]),
			haystack: `${fold(old[0])} ${fold(province)} ${fold(targetNames)}`,
		});
	});

	(data.x ?? []).forEach((old) => {
		const targets = (old[3] ?? []).filter((i) => data.w[i]);
		if (targets.length === 0) return;
		const province = provinces[old[1]]?.name ?? '';
		const targetNames = targets.map((i) => data.w[i][0]).join(', ');
		items.push({
			label: old[0],
			sub: `cũ (${old[2]}) · nay thuộc ${targetNames}`,
			composed: composedOf(targets[0]),
			haystack: `${fold(old[0])} ${fold(province)} ${fold(targetNames)}`,
		});
	});

	provinces.forEach((p) => {
		items.push({ label: p.name, sub: 'Tỉnh, thành phố', composed: p.name, haystack: fold(p.name) });
	});
	return items;
}

const getItems = () => (cache ??= loadItems());

const AddressSuggest: React.FC<{
	value: string;
	onChange: (value: string) => void;
	placeholder?: string;
}> = ({ value, onChange, placeholder }) => {
	const [items, setItems] = useState<SuggestItem[]>([]);
	const [open, setOpen] = useState(false);
	const [highlight, setHighlight] = useState(0);
	const wrapRef = useRef<HTMLDivElement>(null);
	const inputRef = useRef<HTMLInputElement>(null);

	// Lazy load lần đầu khi focus — 635KB, không kéo vào bundle chính.
	useEffect(() => {
		if (items.length === 0 && !cache) {
			getItems().then((it) => setItems(it)).catch(() => undefined);
		}
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, []);

	const suggestions = useMemo(() => {
		const q = fold(value).trim();
		if (!q || items.length === 0) return [];
		const words = q.split(/\s+/);
		const matches = items.filter((it) => words.every((w) => it.haystack.includes(w)));
		// Phường/xã trước tỉnh; khớp từ đầu tên (label) trước khớp lửng.
		const starts = matches.filter((m) => words.every((w) => fold(m.label).includes(w)));
		return [...starts, ...matches.filter((m) => !starts.includes(m))].slice(0, 8);
	}, [value, items]);

	useEffect(() => setHighlight(0), [value, items.length]);

	// Đóng khi click ra ngoài.
	useEffect(() => {
		const onDocClick = (e: MouseEvent) => {
			if (!wrapRef.current?.contains(e.target as Node)) setOpen(false);
		};
		document.addEventListener('mousedown', onDocClick);
		return () => document.removeEventListener('mousedown', onDocClick);
	}, []);

	const pick = (item: SuggestItem) => {
		onChange(item.composed);
		setOpen(false);
		inputRef.current?.blur();
	};

	const onKeyDown = (e: React.KeyboardEvent) => {
		if (!open || suggestions.length === 0) return;
		if (e.key === 'ArrowDown') {
			e.preventDefault();
			setHighlight((h) => Math.min(h + 1, suggestions.length - 1));
		} else if (e.key === 'ArrowUp') {
			e.preventDefault();
			setHighlight((h) => Math.max(h - 1, 0));
		} else if (e.key === 'Enter') {
			e.preventDefault();
			pick(suggestions[highlight]);
		} else if (e.key === 'Escape') {
			setOpen(false);
		}
	};

	return (
		<Box ref={wrapRef} position="relative" w="full">
			<Input
				ref={inputRef}
				value={value}
				onChange={(e) => {
					onChange(e.target.value);
					setOpen(true);
				}}
				onFocus={() => setOpen(true)}
				onKeyDown={onKeyDown}
				placeholder={placeholder}
				autoComplete="off"
				role="combobox"
				aria-expanded={open && suggestions.length > 0}
			/>
			{open && suggestions.length > 0 && (
				<Box
					position="absolute"
					top="100%"
					left={0}
					right={0}
					zIndex={20}
					mt={1}
					bg="white"
					borderWidth="1px"
					borderColor="gray.200"
					borderRadius="md"
					boxShadow="md"
					overflow="hidden"
					as="ul"
					listStyleType="none"
					m={0}
					p={0}
					role="listbox"
				>
					{suggestions.map((item, i) => (
						<Box
							as="li"
							key={`${item.composed}-${i}`}
							px={3}
							py={2}
							cursor="pointer"
							bg={i === highlight ? 'blue.50' : 'white'}
							_hover={{ bg: 'blue.50' }}
							onMouseDown={(e: React.MouseEvent) => e.preventDefault()} // giữ focus để Enter vẫn điều khiển list
							onClick={() => pick(item)}
							role="option"
							aria-selected={i === highlight}
						>
							<Text fontSize="sm" color="gray.800" noOfLines={1}>
								{item.label}
							</Text>
							<Text fontSize="xs" color="gray.500" noOfLines={1}>
								{item.sub}
							</Text>
						</Box>
					))}
				</Box>
			)}
		</Box>
	);
};

export default AddressSuggest;
