import React, { useEffect, useMemo, useState } from 'react';
import {
	Alert,
	AlertIcon,
	Badge,
	Box,
	Button,
	Checkbox,
	Collapse,
	Flex,
	FormControl,
	FormHelperText,
	FormLabel,
	Grid,
	HStack,
	Icon,
	IconButton,
	Input,
	Link,
	NumberInput,
	NumberInputField,
	Select,
	Text,
	Textarea,
	VStack,
	useDisclosure,
} from '@chakra-ui/react';
import {
	FiArrowLeft,
	FiCalendar,
	FiCheck,
	FiChevronDown,
	FiChevronLeft,
	FiChevronRight,
	FiDollarSign,
	FiEye,
	FiFileText,
	FiGift,
	FiInfo,
	FiPercent,
	FiRepeat,
	FiShoppingBag,
	FiSmile,
	FiStar,
	FiTag,
	FiTrendingUp,
	FiUserPlus,
} from 'react-icons/fi';
import { useNavigate, useParams } from 'react-router-dom';
import type { IconType } from 'react-icons';
import { useToast } from '../../hooks/useToast';
import { getServices, type ServiceDto } from '../../api/services';
import { activatePromotion, createPromotion, getPromotionById, updatePromotion } from '../../api/promotions';
import { STATUS_LABELS } from './List';

const formatVnd = (v: number) => new Intl.NumberFormat('vi-VN').format(v);
const fmtDate = (iso: string) => (iso ? new Date(iso).toLocaleDateString('vi-VN') : '');

type FormState = {
	name: string;
	description: string;
	startDate: string;
	endDate: string;
	conditionType: string;
	conditionCount: number | null;
	conditionAmount: number | null;
	conditionPeriodDays: number | null;
	conditionServiceId: string | null;
	weekDays: string[];
	isNewCustomerOnly: boolean;
	isBirthdayOnly: boolean;
	minWeight: number | null;
	minOrderAmount: number | null;
	perCustomerLimit: number | null;
	autoApply: boolean;
	stackable: boolean;
	rewardType: string;
	rewardValue: number;
	rewardMaxAmount: number | null;
	rewardFreeServiceId: string | null;
	rewardFreeMaxWeight: number | null;
	rewardValidityDays: number | null;
	repeatCycle: boolean;
};

const initialState: FormState = {
	name: '',
	description: '',
	startDate: '',
	endDate: '',
	conditionType: 'order_count',
	conditionCount: 10,
	conditionAmount: null,
	conditionPeriodDays: null,
	conditionServiceId: null,
	weekDays: [],
	isNewCustomerOnly: true,
	isBirthdayOnly: false,
	minWeight: null,
	minOrderAmount: null,
	perCustomerLimit: null,
	autoApply: true,
	stackable: false,
	rewardType: 'free_service',
	rewardValue: 0,
	rewardMaxAmount: null,
	rewardFreeServiceId: null,
	rewardFreeMaxWeight: 6,
	rewardValidityDays: 60,
	repeatCycle: true,
};

const WEEKDAYS = ['T2', 'T3', 'T4', 'T5', 'T6', 'T7', 'CN'];

// ── Thẻ chọn loại (icon + label + mô tả) — theo docs/UI-khuyenmai.md ────────

const CONDITION_CARDS: { value: string; label: string; desc: string; icon: IconType }[] = [
	{ value: 'order_count', label: 'Số lượt giặt', desc: 'Hoàn thành N đơn', icon: FiRepeat },
	{ value: 'service_usage', label: 'Số lần dùng dịch vụ', desc: 'Dùng 1 dịch vụ N lần', icon: FiShoppingBag },
	{ value: 'spend_amount', label: 'Chi tiêu tích lũy', desc: 'Đủ X ₫ trong N ngày', icon: FiTrendingUp },
	{ value: 'new_customer', label: 'Khách mới', desc: 'Đơn đầu tiên', icon: FiUserPlus },
	{ value: 'order_min_value', label: 'Đơn tối thiểu', desc: 'Đơn từ X ₫', icon: FiFileText },
	{ value: 'day_of_week', label: 'Ngày trong tuần', desc: 'Chọn T2…CN', icon: FiCalendar },
	{ value: 'birthday', label: 'Tháng sinh nhật', desc: 'Theo tháng của khách', icon: FiSmile },
];

const REWARD_CARDS: { value: string; label: string; desc: string; icon: IconType }[] = [
	{ value: 'percent_off', label: 'Giảm %', desc: 'Có trần tối đa', icon: FiPercent },
	{ value: 'fixed_amount_off', label: 'Giảm tiền', desc: 'Số ₫ cố định', icon: FiDollarSign },
	{ value: 'free_service', label: 'Miễn phí dịch vụ', desc: '1 lượt, giới hạn kg', icon: FiGift },
	{ value: 'points', label: 'Tặng điểm', desc: 'Điểm đổi được quà', icon: FiStar },
	{ value: 'voucher', label: 'Voucher', desc: 'Dùng cho đơn sau', icon: FiTag },
];

const STEPS = ['Thông tin', 'Điều kiện', 'Phần thưởng', 'Quy tắc', 'Xem trước'];

/**
 * Thẻ chọn loại dùng chung (điều kiện + phần thưởng): compact, icon trái,
 * selected ≠ focus (selected = nền xanh + border xanh; focus = ring theo theme).
 */
const OptionCard: React.FC<{
	icon: IconType;
	label: string;
	desc: string;
	selected: boolean;
	onClick: () => void;
}> = ({ icon: Icon, label, desc, selected, onClick }) => (
	<Box
		as="button"
		type="button"
		textAlign="left"
		aria-pressed={selected}
		onClick={onClick}
		h={{ base: 'auto', md: '72px' }}
		p={3}
		borderRadius="md"
		borderWidth="1.5px"
		borderColor={selected ? 'blue.500' : 'gray.200'}
		bg={selected ? 'blue.50' : 'white'}
		_hover={{ borderColor: selected ? 'blue.500' : 'blue.300', bg: selected ? 'blue.50' : 'gray.50' }}
		_focusVisible={{ shadow: '0 0 0 3px rgba(49,130,206,0.35)', borderColor: selected ? 'blue.500' : 'gray.300' }}
		display="flex"
		alignItems="center"
		gap={3}
	>
		<Flex
			align="center"
			justify="center"
			w={8}
			h={8}
			flexShrink={0}
			borderRadius="md"
			bg={selected ? 'blue.100' : 'gray.100'}
			color={selected ? 'blue.600' : 'gray.500'}
		>
			<Icon size={16} />
		</Flex>
		<Box minW={0}>
			<Text fontSize="sm" fontWeight={600} color={selected ? 'blue.700' : 'gray.800'} lineHeight="1.3" noOfLines={1}>
				{label}
			</Text>
			<Text fontSize="xs" color="gray.500" noOfLines={1}>
				{desc}
			</Text>
		</Box>
	</Box>
);

/** Banner tiêu đề từng bước (nền xanh nhạt + icon), đồng bộ với modal dịch vụ. */
const SectionBanner: React.FC<{ icon: IconType; title: string }> = ({ icon: BannerIcon, title }) => (
	<Flex align="center" gap={2.5} bg="blue.50" borderRadius="md" px={4} py={2.5}>
		<Flex w={7} h={7} borderRadius="md" bg="blue.100" color="blue.600" align="center" justify="center" flexShrink={0}>
			<BannerIcon size={15} />
		</Flex>
		<Text fontWeight={700} fontSize="sm" color="gray.800">
			{title}
		</Text>
	</Flex>
);

const Stepper: React.FC<{ step: number; onGo: (s: number) => void }> = ({ step, onGo }) => (
	<Flex px={{ base: 2, md: 6 }} py={{ base: 3, md: 4 }} bg="white" borderBottom="1px solid" borderColor="gray.200">
		{STEPS.map((label, i) => {
			const n = i + 1;
			const done = n < step;
			const current = n === step;
			return (
				<Flex key={label} direction="column" align="center" flex="1" position="relative">
					{i > 0 && <Box position="absolute" top="15px" right="50%" w="100%" h="2px" bg={step >= n ? 'blue.300' : 'gray.200'} />}
					{i < STEPS.length - 1 && <Box position="absolute" top="15px" left="50%" w="100%" h="2px" bg={step > n ? 'blue.300' : 'gray.200'} />}
					<Flex
						as={done ? 'button' : 'div'}
						onClick={done ? () => onGo(n) : undefined}
						zIndex={1}
						w={8}
						h={8}
						borderRadius="full"
						align="center"
						justify="center"
						fontSize="sm"
						fontWeight={600}
						bg={done || current ? 'blue.600' : 'white'}
						color={done || current ? 'white' : 'gray.400'}
						borderWidth={done || current ? 0 : '1px'}
						borderColor="gray.300"
						cursor={done ? 'pointer' : 'default'}
						_focus={{ boxShadow: 'none', outline: 'none' }}
					>
						{done ? <FiCheck size={14} /> : n}
					</Flex>
					<Text
						mt={1.5}
						fontSize={{ base: '10px', md: 'sm' }}
						fontWeight={current ? 700 : 500}
						color={current ? 'blue.600' : done ? 'gray.700' : 'gray.500'}
						whiteSpace="nowrap"
					>
						{label}
					</Text>
				</Flex>
			);
		})}
	</Flex>
);

/** Preview cột phải — bind dữ liệu thực từ form; mobile hiển thị dạng thu gọn. */
const PreviewPanel: React.FC<{
	name: string;
	description: string;
	startDate: string;
	endDate: string;
	statusLabel: string;
	statusColor: string;
}> = ({ name, description, startDate, endDate, statusLabel, statusColor }) => {
	const { isOpen, onToggle } = useDisclosure({ defaultIsOpen: true });
	return (
		<Box
			borderLeft={{ base: 'none', lg: '1px solid' }}
			borderTop={{ base: '1px solid', lg: 'none' }}
			borderColor="gray.200"
			bg="gray.50"
		>
			<Flex align="center" justify="space-between" px={4} py={3}>
				<Flex align="center" gap={1.5} fontSize="sm" fontWeight={700} color="gray.800">
					<FiEye size={15} />
					<Text as="span">Xem trước chương trình</Text>
				</Flex>
				<Button
					display={{ base: 'flex', lg: 'none' }}
					size="xs"
					variant="ghost"
					rightIcon={<FiChevronDown />}
					onClick={onToggle}
					aria-label="Ẩn/hiện xem trước"
				>
					{isOpen ? 'Thu gọn' : 'Mở'}
				</Button>
			</Flex>
			<Collapse in={isOpen}>
				<Box px={4} pb={4}>
					<Box bg="white" borderWidth="1px" borderColor="gray.200" borderRadius="lg" p={4}>
						<Flex align="center" gap={3}>
							<Flex w={10} h={10} borderRadius="full" bg="blue.50" color="blue.600" align="center" justify="center" flexShrink={0}>
								<FiGift size={18} />
							</Flex>
							<Box minW={0} flex="1">
								<Text fontWeight={700} fontSize="sm" color="gray.800" noOfLines={1}>
									{name.trim() || 'Chương trình khuyến mãi'}
								</Text>
							</Box>
							<Badge colorScheme={statusColor} flexShrink={0}>
								{statusLabel}
							</Badge>
						</Flex>
						<Box mt={4}>
							<Text fontSize="xs" fontWeight={600} color="gray.400">
								Mô tả
							</Text>
							<Text fontSize="sm" color={description ? 'gray.700' : 'gray.400'} mt={0.5} noOfLines={3}>
								{description || 'Tuỳ chọn'}
							</Text>
						</Box>
						<VStack align="stretch" spacing={2} mt={4} fontSize="sm">
							<Flex align="center" gap={2}>
								<Icon as={FiCalendar} boxSize={3.5} color="gray.400" />
								<Text as="span" fontWeight={500} color="gray.600" minW="34px">
									Từ:
								</Text>
								<Text as="span" color="gray.800">
									{fmtDate(startDate) || '---'}
								</Text>
							</Flex>
							<Flex align="center" gap={2}>
								<Icon as={FiCalendar} boxSize={3.5} color="gray.400" />
								<Text as="span" fontWeight={500} color="gray.600" minW="34px">
									Đến:
								</Text>
								<Text as="span" color="gray.800">
									{fmtDate(endDate) || '---'}
								</Text>
							</Flex>
						</VStack>
					</Box>
				</Box>
			</Collapse>
		</Box>
	);
};

const PromotionForm: React.FC = () => {
	const { id } = useParams<{ id: string }>();
	const isEdit = !!id;
	const navigate = useNavigate();
	const toast = useToast();
	const [services, setServices] = useState<ServiceDto[]>([]);
	const [servicesLoaded, setServicesLoaded] = useState(false);
	const [form, setForm] = useState<FormState>(initialState);
	const [status, setStatus] = useState('draft');
	const [step, setStep] = useState(1);
	const [saving, setSaving] = useState(false);
	// Sửa chương trình: chỉ cho lưu khi đã tải đủ dữ liệu hiện tại (tránh ghi đè bằng form mặc định).
	const [loaded, setLoaded] = useState(!isEdit);

	useEffect(() => {
		void getServices({ limit: 200, offset: 0 })
			.then((res) => setServices(res.items ?? []))
			.catch(() => setServices([]))
			.finally(() => setServicesLoaded(true));
	}, []);

	useEffect(() => {
		if (id) {
			void getPromotionById(id)
				.then((p) => {
					if (!p) return;
					setForm({
						name: p.name,
						description: p.description ?? '',
						startDate: p.startDate ? p.startDate.slice(0, 10) : '',
						endDate: p.endDate ? p.endDate.slice(0, 10) : '',
						conditionType: p.conditionType,
						conditionCount: p.conditionCount ?? null,
						conditionAmount: p.conditionAmount ?? null,
						conditionPeriodDays: p.conditionPeriodDays ?? null,
						conditionServiceId: p.conditionServiceId ?? null,
						weekDays: p.weekDays ? p.weekDays.split(',').filter(Boolean) : [],
						isNewCustomerOnly: p.isNewCustomerOnly,
						isBirthdayOnly: p.isBirthdayOnly,
						minWeight: p.minWeight ?? null,
						minOrderAmount: p.minOrderAmount ?? null,
						perCustomerLimit: p.perCustomerLimit ?? null,
						autoApply: p.autoApply,
						stackable: p.stackable,
						rewardType: p.rewardType,
						rewardValue: p.rewardValue,
						rewardMaxAmount: p.rewardMaxAmount ?? null,
						rewardFreeServiceId: p.rewardFreeServiceId ?? null,
						rewardFreeMaxWeight: p.rewardFreeMaxWeight ?? null,
						rewardValidityDays: p.rewardValidityDays ?? null,
						repeatCycle: p.repeatCycle,
					});
					setStatus(p.status);
					setLoaded(true);
				})
				.catch(() => undefined);
		}
	}, [id]);

	const set = <K extends keyof FormState>(key: K, value: FormState[K]) => setForm((s) => ({ ...s, [key]: value }));

	const goNext = () => {
		if (step === 1 && !form.name.trim()) {
			toast({ status: 'error', title: 'Nhập tên chương trình' });
			return;
		}
		setStep((s) => Math.min(5, s + 1));
	};

	const conditionCard = CONDITION_CARDS.find((c) => c.value === form.conditionType)!;
	const rewardCard = REWARD_CARDS.find((c) => c.value === form.rewardType)!;
	const serviceName = (sid: string | null) => services.find((s) => s.id === sid)?.name ?? '';

	const condText = useMemo(() => {
		switch (form.conditionType) {
			case 'order_count':
				return `Khách hoàn thành ${form.conditionCount ?? '?'} đơn${form.conditionServiceId ? ` có dịch vụ ${serviceName(form.conditionServiceId)}` : ''}`;
			case 'service_usage':
				return `Khách dùng dịch vụ ${serviceName(form.conditionServiceId) || '…'} đủ ${form.conditionCount ?? '?'} lần`;
			case 'spend_amount':
				return `Khách chi tiêu đủ ${formatVnd(form.conditionAmount ?? 0)}đ trong ${form.conditionPeriodDays ?? '∞'} ngày`;
			case 'new_customer':
				return 'Khách mới có đơn đầu tiên';
			case 'order_min_value':
				return `Đơn từ ${formatVnd(form.conditionAmount ?? 0)}đ`;
			case 'day_of_week':
				return `Đơn vào ${form.weekDays.length ? form.weekDays.map((d) => WEEKDAYS[Number(d) - 1]).join(', ') : '…'}`;
			default:
				return 'Trong tháng sinh nhật của khách';
		}
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [form.conditionType, form.conditionCount, form.conditionAmount, form.conditionPeriodDays, form.conditionServiceId, form.weekDays, services]);

	const rewardText = useMemo(() => {
		switch (form.rewardType) {
			case 'percent_off':
				return `Giảm ${form.rewardValue}%${form.rewardMaxAmount ? ` tối đa ${formatVnd(form.rewardMaxAmount)}đ` : ''}`;
			case 'fixed_amount_off':
				return `Giảm ${formatVnd(form.rewardValue)}đ`;
			case 'free_service':
				return `1 lượt miễn phí dịch vụ ${serviceName(form.rewardFreeServiceId) || '…'}${form.rewardFreeMaxWeight ? ` tối đa ${form.rewardFreeMaxWeight}kg` : ''}`;
			case 'points':
				return `Tặng ${form.rewardValue} điểm`;
			default:
				return `Voucher ${formatVnd(form.rewardValue)}đ${form.rewardMaxAmount ? ` cho đơn từ ${formatVnd(form.rewardMaxAmount)}đ` : ''}`;
		}
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [form.rewardType, form.rewardValue, form.rewardMaxAmount, form.rewardFreeServiceId, form.rewardFreeMaxWeight, services]);

	// Thiếu gì để kích hoạt được — dẫn người dùng quay đúng bước.
	const missing: { step: number; text: string }[] = [];
	if (!form.name.trim()) missing.push({ step: 1, text: 'Chưa đặt tên chương trình' });
	if (form.conditionType === 'day_of_week' && form.weekDays.length === 0) missing.push({ step: 2, text: 'Chưa chọn ngày áp dụng trong tuần' });
	if ((form.conditionType === 'order_count' || form.conditionType === 'service_usage') && !form.conditionCount)
		missing.push({ step: 2, text: 'Chưa nhập số lượt cần tích lũy' });
	if (form.conditionType === 'spend_amount' && !form.conditionAmount) missing.push({ step: 2, text: 'Chưa nhập mức chi tiêu' });
	if (form.rewardType === 'free_service' && !form.rewardFreeServiceId) missing.push({ step: 3, text: 'Chưa chọn dịch vụ miễn phí' });
	if (form.rewardType !== 'free_service' && !form.rewardValue) missing.push({ step: 3, text: 'Chưa nhập giá trị phần thưởng' });

	const buildPayload = () => ({
		name: form.name,
		description: form.description || null,
		startDate: form.startDate ? new Date(form.startDate).toISOString() : null,
		endDate: form.endDate ? new Date(form.endDate).toISOString() : null,
		conditionType: form.conditionType,
		conditionCount: form.conditionCount,
		conditionAmount: form.conditionAmount,
		conditionPeriodDays: form.conditionPeriodDays,
		conditionServiceId: form.conditionServiceId,
		weekDays: form.conditionType === 'day_of_week' ? form.weekDays.join(',') : null,
		isNewCustomerOnly: form.isNewCustomerOnly,
		isBirthdayOnly: form.conditionType === 'birthday',
		minWeight: form.minWeight,
		minOrderAmount: form.minOrderAmount,
		perCustomerLimit: form.perCustomerLimit,
		autoApply: form.autoApply,
		stackable: form.stackable,
		rewardType: form.rewardType,
		rewardValue: form.rewardValue,
		rewardMaxAmount: form.rewardMaxAmount,
		rewardFreeServiceId: form.rewardFreeServiceId,
		rewardFreeMaxWeight: form.rewardFreeMaxWeight,
		rewardValidityDays: form.rewardValidityDays,
		repeatCycle: form.repeatCycle,
	});

	const save = async (activate: boolean) => {
		if (!form.name.trim()) {
			toast({ status: 'error', title: 'Nhập tên chương trình' });
			setStep(1);
			return;
		}
		setSaving(true);
		try {
			if (isEdit) {
				await updatePromotion(id!, buildPayload());
				if (activate) await activatePromotion(id!);
				toast({ status: 'success', title: activate ? 'Đã lưu và kích hoạt' : 'Đã lưu' });
			} else {
				const { id: newId } = await createPromotion({ ...buildPayload(), activate });
				if (activate) void newId;
				toast({ status: 'success', title: activate ? 'Đã tạo và kích hoạt' : 'Đã lưu nháp' });
			}
			navigate('/app/promotions');
		} catch {
			// backend trả lỗi validate nếu cấu hình thiếu
		} finally {
			setSaving(false);
		}
	};

	const serviceSelect = (value: string | null, onChange: (v: string | null) => void, placeholder: string) => (
		<Select value={value ?? ''} onChange={(e) => onChange(e.target.value || null)} placeholder={placeholder} bg="white">
			{services.map((s) => (
				<option key={s.id} value={s.id}>
					{s.name}
				</option>
			))}
		</Select>
	);

	const summaryChips = [
		`${conditionCard.label}${form.conditionType === 'order_count' && form.conditionCount ? ` (${form.conditionCount})` : ''} → ${rewardCard.label}`,
		form.startDate || form.endDate ? `${fmtDate(form.startDate) || '…'} → ${fmtDate(form.endDate) || '…'}` : 'Không giới hạn thời gian',
		form.autoApply ? 'Tự áp dụng' : 'Chọn thủ công',
		form.stackable ? 'Cộng dồn' : 'Không cộng dồn',
	];
	const statusInfo = STATUS_LABELS[status] ?? STATUS_LABELS.draft;

	return (
		<Box w="100%" display="flex" flexDirection="column" gap={4}>
			<Box borderWidth="1px" borderColor="gray.200" borderRadius="lg" bg="white">
				{/* Header — sticky để luôn chuyển bước được khi cuộn */}
				<Flex
					align="center"
					justify="space-between"
					gap={2}
					px={{ base: 4, md: 6 }}
					py={3}
					borderBottom="1px solid"
					borderColor="gray.200"
					// top 64px = chiều cao mobile top bar (AppShell) — đổi cả hai nếu top bar đổi
					position="sticky"
					top={{ base: '64px', lg: 0 }}
					zIndex={10}
					bg="white"
					borderTopRadius="lg"
				>
					<Flex align="center" gap={2} minW={0} flex="1">
						<IconButton aria-label="Quay lại" icon={<FiArrowLeft />} variant="ghost" size="sm" onClick={() => navigate('/app/promotions')} />
						<Box minW={0}>
							<Text fontWeight={600} color="gray.800" noOfLines={1}>
								{isEdit ? 'Sửa chương trình' : 'Tạo chương trình khuyến mãi'}
							</Text>
						</Box>
					</Flex>
					<HStack spacing={2} flexShrink={0}>
						<Button
							size="sm"
							variant="outline"
							leftIcon={<FiChevronLeft />}
							iconSpacing={{ base: 0, sm: 2 }}
							isDisabled={step === 1}
							onClick={() => setStep(step - 1)}
							aria-label="Bước trước"
						>
							<Text as="span" display={{ base: 'none', sm: 'inline' }}>
								Trước
							</Text>
						</Button>
						{step < 5 ? (
							<Button size="sm" colorScheme="blue" rightIcon={<FiChevronRight />} iconSpacing={{ base: 0, sm: 2 }} onClick={goNext} aria-label="Bước tiếp theo">
								<Text as="span" display={{ base: 'none', sm: 'inline' }}>
									Tiếp
								</Text>
							</Button>
						) : (
							<Button
								size="sm"
								colorScheme="blue"
								isLoading={saving}
								isDisabled={!loaded}
								onClick={() => save(true)}
								leftIcon={<FiCheck />}
								aria-label="Hoàn tất"
							>
								<Text as="span" display={{ base: 'none', sm: 'inline' }}>
									Hoàn tất
								</Text>
							</Button>
						)}
						<Button display={{ base: 'none', md: 'inline-flex' }} size="sm" variant="outline" onClick={() => navigate('/app/promotions')}>
							Huỷ
						</Button>
					</HStack>
				</Flex>

				<Stepper step={step} onGo={setStep} />

				<Grid templateColumns={{ base: '1fr', lg: 'minmax(0, 1fr) 340px', xl: 'minmax(0, 1fr) 400px' }}>
					{/* Cột form — giãn hết bề ngang còn lại để không thừa khoảng trống trên desktop */}
					<Box
						p={{ base: 4, md: 6 }}
						display="flex"
						flexDirection="column"
						gap={4}
					>
						{step === 1 && (
							<VStack spacing={4} align="stretch">
								<SectionBanner icon={FiGift} title="Thông tin chương trình" />
								<FormControl isRequired>
									<FormLabel fontSize="sm">Tên chương trình</FormLabel>
									<Input value={form.name} onChange={(e) => set('name', e.target.value)} placeholder="vd: Giặt 10 lần tặng 1 lần" />
									<FormHelperText>Tên ngắn dễ nhớ — hiện ở danh sách và khi áp dụng cho đơn.</FormHelperText>
								</FormControl>
								<FormControl>
									<FormLabel fontSize="sm">Mô tả</FormLabel>
									<Textarea rows={2} value={form.description} onChange={(e) => set('description', e.target.value)} placeholder="Tuỳ chọn" />
								</FormControl>
								<Grid templateColumns={{ base: '1fr', sm: '1fr 1fr' }} gap={4}>
									<FormControl>
										<FormLabel fontSize="sm">Ngày bắt đầu</FormLabel>
										<Input type="date" value={form.startDate} onChange={(e) => set('startDate', e.target.value)} />
									</FormControl>
									<FormControl>
										<FormLabel fontSize="sm">Ngày kết thúc</FormLabel>
										<Input type="date" value={form.endDate} onChange={(e) => set('endDate', e.target.value)} />
										<FormHelperText>Bỏ trống cả hai = chạy không giới hạn thời gian.</FormHelperText>
									</FormControl>
								</Grid>
							</VStack>
						)}

						{step === 2 && (
							<VStack spacing={4} align="stretch">
								<Text fontSize="sm" fontWeight={600}>
									Chọn loại điều kiện
								</Text>
								<Grid templateColumns={{ base: '1fr', sm: 'repeat(2, 1fr)', lg: 'repeat(3, 1fr)' }} gap={2}>
									{CONDITION_CARDS.map((c) => (
										<OptionCard
											key={c.value}
											icon={c.icon}
											label={c.label}
											desc={c.desc}
											selected={form.conditionType === c.value}
											onClick={() => set('conditionType', c.value)}
										/>
									))}
								</Grid>

								<Box borderWidth="1px" borderColor="gray.200" borderRadius="md" bg="gray.50" p={4} display="flex" flexDirection="column" gap={3}>
									<Text fontSize="sm" fontWeight={600} color="gray.600">
										Cấu hình “{conditionCard.label}”
									</Text>
									{(form.conditionType === 'order_count' || form.conditionType === 'service_usage') && (
										<Grid templateColumns={{ base: '1fr', md: '1fr 1fr' }} gap={3}>
											<FormControl isRequired>
												<FormLabel fontSize="sm">{form.conditionType === 'order_count' ? 'Số đơn cần hoàn thành' : 'Số lần dùng dịch vụ'}</FormLabel>
												<NumberInput value={form.conditionCount ?? 1} min={1} onChange={(_, v) => set('conditionCount', Math.round(v) || 1)}>
													<NumberInputField bg="white" />
												</NumberInput>
											</FormControl>
											<FormControl>
												<FormLabel fontSize="sm">{form.conditionType === 'order_count' ? 'Chỉ tính đơn có dịch vụ (tuỳ chọn)' : 'Dịch vụ áp dụng'}</FormLabel>
												{serviceSelect(form.conditionServiceId, (v) => set('conditionServiceId', v), '— Tất cả dịch vụ —')}
											</FormControl>
										</Grid>
									)}

									{form.conditionType === 'spend_amount' && (
										<Grid templateColumns={{ base: '1fr', md: '1fr 1fr' }} gap={3}>
											<FormControl isRequired>
												<FormLabel fontSize="sm">Mức chi tiêu (VND)</FormLabel>
												<NumberInput value={form.conditionAmount ?? 0} min={1} onChange={(_, v) => set('conditionAmount', Math.round(v))}>
													<NumberInputField bg="white" />
												</NumberInput>
											</FormControl>
											<FormControl>
												<FormLabel fontSize="sm">Chu kỳ tính (số ngày)</FormLabel>
												<NumberInput value={form.conditionPeriodDays ?? 0} min={0} onChange={(_, v) => set('conditionPeriodDays', v > 0 ? Math.round(v) : null)}>
													<NumberInputField bg="white" />
												</NumberInput>
												<FormHelperText>Để 0 = cộng dồn vĩnh viễn, không giới hạn thời gian.</FormHelperText>
											</FormControl>
										</Grid>
									)}

									{form.conditionType === 'order_min_value' && (
										<FormControl isRequired maxW="320px">
											<FormLabel fontSize="sm">Giá trị đơn tối thiểu (VND)</FormLabel>
											<NumberInput value={form.conditionAmount ?? 0} min={1} onChange={(_, v) => set('conditionAmount', Math.round(v))}>
												<NumberInputField bg="white" />
											</NumberInput>
										</FormControl>
									)}

									{form.conditionType === 'day_of_week' && (
										<FormControl>
											<FormLabel fontSize="sm">Ngày áp dụng</FormLabel>
											<HStack spacing={2} flexWrap="wrap" rowGap={2}>
												{WEEKDAYS.map((d, i) => {
													const key = String(i + 1);
													const checked = form.weekDays.includes(key);
													return (
														<Button
															key={key}
															size="sm"
															variant={checked ? 'solid' : 'outline'}
															colorScheme={checked ? 'blue' : 'gray'}
															onClick={() => set('weekDays', checked ? form.weekDays.filter((w) => w !== key) : [...form.weekDays, key].sort())}
														>
															{d}
														</Button>
													);
												})}
											</HStack>
											<FormHelperText>Chọn ít nhất 1 ngày để kích hoạt được.</FormHelperText>
										</FormControl>
									)}

									{form.conditionType === 'new_customer' && (
										<Checkbox isChecked={form.isNewCustomerOnly} onChange={(e) => set('isNewCustomerOnly', e.target.checked)}>
											Chỉ áp dụng cho khách mới (chưa có đơn hoàn thành nào)
										</Checkbox>
									)}

									<FormControl maxW="320px">
										<FormLabel fontSize="sm">Khối lượng đơn tối thiểu (kg, tuỳ chọn)</FormLabel>
										<NumberInput value={form.minWeight ?? 0} min={0} onChange={(_, v) => set('minWeight', v > 0 ? v : null)}>
											<NumberInputField bg="white" placeholder="Bỏ trống nếu không giới hạn" />
										</NumberInput>
										<FormHelperText>Để 0 = không giới hạn khối lượng.</FormHelperText>
									</FormControl>
								</Box>
							</VStack>
						)}

						{step === 3 && (
							<VStack spacing={4} align="stretch">
								<Text fontSize="sm" fontWeight={600}>
									Chọn loại phần thưởng
								</Text>
								<Grid templateColumns={{ base: '1fr', sm: 'repeat(2, 1fr)', lg: 'repeat(3, 1fr)' }} gap={2}>
									{REWARD_CARDS.map((c) => (
										<OptionCard
											key={c.value}
											icon={c.icon}
											label={c.label}
											desc={c.desc}
											selected={form.rewardType === c.value}
											onClick={() => set('rewardType', c.value)}
										/>
									))}
								</Grid>

								<Box borderWidth="1px" borderColor="gray.200" borderRadius="md" bg="gray.50" p={4} display="flex" flexDirection="column" gap={3}>
									<Text fontSize="sm" fontWeight={600} color="gray.600">
										Cấu hình “{rewardCard.label}”
									</Text>
									{form.rewardType === 'percent_off' && (
										<Grid templateColumns={{ base: '1fr', md: '1fr 1fr' }} gap={3}>
											<FormControl isRequired>
												<FormLabel fontSize="sm">Phần trăm giảm</FormLabel>
												<NumberInput value={form.rewardValue} min={1} max={100} onChange={(_, v) => set('rewardValue', v)}>
													<NumberInputField bg="white" />
												</NumberInput>
											</FormControl>
											<FormControl>
												<FormLabel fontSize="sm">Giảm tối đa (VND, tuỳ chọn)</FormLabel>
												<NumberInput value={form.rewardMaxAmount ?? 0} min={0} onChange={(_, v) => set('rewardMaxAmount', v > 0 ? Math.round(v) : null)}>
													<NumberInputField bg="white" />
												</NumberInput>
												<FormHelperText>Để 0 = không trần giảm.</FormHelperText>
											</FormControl>
										</Grid>
									)}
									{(form.rewardType === 'fixed_amount_off' || form.rewardType === 'points') && (
										<FormControl isRequired maxW="320px">
											<FormLabel fontSize="sm">{form.rewardType === 'points' ? 'Số điểm tặng' : 'Số tiền giảm (VND)'}</FormLabel>
											<NumberInput value={form.rewardValue} min={1} onChange={(_, v) => set('rewardValue', Math.round(v))}>
												<NumberInputField bg="white" />
											</NumberInput>
										</FormControl>
									)}
									{form.rewardType === 'voucher' && (
										<Grid templateColumns={{ base: '1fr', md: '1fr 1fr' }} gap={3}>
											<FormControl isRequired>
												<FormLabel fontSize="sm">Giá trị voucher (VND)</FormLabel>
												<NumberInput value={form.rewardValue} min={1} onChange={(_, v) => set('rewardValue', Math.round(v))}>
													<NumberInputField bg="white" />
												</NumberInput>
											</FormControl>
											<FormControl>
												<FormLabel fontSize="sm">Giảm tối đa / điều kiện đơn tối thiểu (VND, tuỳ chọn)</FormLabel>
												<NumberInput value={form.rewardMaxAmount ?? 0} min={0} onChange={(_, v) => set('rewardMaxAmount', v > 0 ? Math.round(v) : null)}>
													<NumberInputField bg="white" />
												</NumberInput>
											</FormControl>
										</Grid>
									)}
									{form.rewardType === 'free_service' && (
										<Grid templateColumns={{ base: '1fr', md: '1fr 1fr' }} gap={3}>
											<FormControl isRequired>
												<FormLabel fontSize="sm">Dịch vụ được miễn phí</FormLabel>
												{serviceSelect(form.rewardFreeServiceId, (v) => set('rewardFreeServiceId', v), '— Chọn dịch vụ —')}
												{servicesLoaded && services.length === 0 && (
													<FormHelperText>Không tải được danh sách dịch vụ — thử lại sau.</FormHelperText>
												)}
											</FormControl>
											<FormControl>
												<FormLabel fontSize="sm">Giới hạn khối lượng miễn phí (kg, tuỳ chọn)</FormLabel>
												<NumberInput value={form.rewardFreeMaxWeight ?? 0} min={0} onChange={(_, v) => set('rewardFreeMaxWeight', v > 0 ? v : null)}>
													<NumberInputField bg="white" />
												</NumberInput>
												<FormHelperText>Để 0 = không giới hạn kg. Phần vượt quá tính theo giá dịch vụ hiện hành.</FormHelperText>
											</FormControl>
										</Grid>
									)}

									<Grid templateColumns={{ base: '1fr', md: '1fr 1fr' }} gap={3}>
										<FormControl>
											<FormLabel fontSize="sm">Hạn sử dụng phần thưởng cấp ra (số ngày)</FormLabel>
											<NumberInput value={form.rewardValidityDays ?? 60} min={1} onChange={(_, v) => set('rewardValidityDays', Math.round(v) || 60)}>
												<NumberInputField bg="white" />
											</NumberInput>
										</FormControl>
										<Flex align="flex-end" pb={2}>
											<Checkbox isChecked={form.repeatCycle} onChange={(e) => set('repeatCycle', e.target.checked)}>
												Lặp lại: sau khi nhận thưởng, tích lũy chu kỳ mới
											</Checkbox>
										</Flex>
									</Grid>

									{/* Tóm tắt phần thưởng sau cấu hình — chỉ hiện khi đủ dữ liệu */}
									{form.rewardType !== 'free_service' && form.rewardValue > 0 && (
										<Flex align="center" gap={2} fontSize="sm" color="blue.700" bg="blue.50" borderRadius="md" px={3} py={2}>
											<FiCheck size={14} />
											<Text as="span">{rewardText}</Text>
										</Flex>
									)}
									{form.rewardType === 'free_service' && form.rewardFreeServiceId && (
										<Flex align="center" gap={2} fontSize="sm" color="blue.700" bg="blue.50" borderRadius="md" px={3} py={2}>
											<FiCheck size={14} />
											<Text as="span">{rewardText}</Text>
										</Flex>
									)}
								</Box>
							</VStack>
						)}

						{step === 4 && (
							<VStack spacing={5} align="stretch">
								<Box>
									<Text fontSize="sm" fontWeight={600} mb={3}>
										Giới hạn áp dụng
									</Text>
									<Grid templateColumns={{ base: '1fr', sm: '1fr 1fr' }} gap={4}>
										<FormControl>
											<FormLabel fontSize="sm">Đơn tối thiểu để áp dụng (VND)</FormLabel>
											<NumberInput value={form.minOrderAmount ?? 0} min={0} onChange={(_, v) => set('minOrderAmount', v > 0 ? Math.round(v) : null)}>
												<NumberInputField />
											</NumberInput>
											<FormHelperText>Để 0 = mọi đơn đều được tính.</FormHelperText>
										</FormControl>
										<FormControl>
											<FormLabel fontSize="sm">Số lần nhận thưởng / khách</FormLabel>
											<NumberInput value={form.perCustomerLimit ?? 0} min={0} onChange={(_, v) => set('perCustomerLimit', v > 0 ? Math.round(v) : null)}>
												<NumberInputField />
											</NumberInput>
											<FormHelperText>Để 0 = không giới hạn số lần.</FormHelperText>
										</FormControl>
									</Grid>
								</Box>

								<Box>
									<Text fontSize="sm" fontWeight={600} mb={3}>
										Cách áp dụng
									</Text>
									<VStack spacing={3} align="flex-start">
										<Checkbox isChecked={form.autoApply} onChange={(e) => set('autoApply', e.target.checked)}>
											Tự động áp dụng khi điều kiện thỏa
											<Text as="span" fontSize="xs" color="gray.500">
												{' '}
												— nếu tắt, nhân viên chọn thủ công khi tính đơn
											</Text>
										</Checkbox>
										<Checkbox isChecked={form.stackable} onChange={(e) => set('stackable', e.target.checked)}>
											Cho phép cộng dồn với chương trình khác
										</Checkbox>
										<Flex align="flex-start" gap={1} fontSize="xs" color="gray.500">
											<Box mt="2px">
												<FiInfo size={12} />
											</Box>
											<Text as="span">
												Mặc định một đơn chỉ nhận một chương trình giảm giá tốt nhất. Bật cộng dồn thì giảm giá của chương trình này được tính thêm lên các chương trình khác.
											</Text>
										</Flex>
									</VStack>
								</Box>
							</VStack>
						)}

						{step === 5 && (
							<VStack spacing={4} align="stretch">
								{/* Trạng thái cấu hình */}
								{missing.length > 0 ? (
									<Alert status="warning" borderRadius="md" fontSize="sm">
										<AlertIcon />
										<Box>
											<Text fontWeight={600}>Chưa thể kích hoạt:</Text>
											{missing.map((m) => (
												<Text key={m.text}>
													• {m.text} —{' '}
													<Link color="blue.600" onClick={() => setStep(m.step)} textDecoration="underline">
														sửa ở Bước {m.step}
													</Link>
												</Text>
											))}
										</Box>
									</Alert>
								) : (
									<Alert status="success" borderRadius="md" fontSize="sm">
										<AlertIcon />
										Cấu hình đầy đủ — có thể kích hoạt ngay.
									</Alert>
								)}

								<Box borderWidth="1px" borderColor="gray.200" borderRadius="lg" overflow="hidden">
									<Box bg="blue.50" px={4} py={3} borderBottom="1px solid" borderColor="gray.200">
										<Text fontWeight={600} color="gray.800">
											{form.name || '(chưa đặt tên)'}
										</Text>
										<Flex wrap="wrap" gap={1.5} mt={2}>
											{summaryChips.map((chip) => (
												<Box
													key={chip}
													px={2}
													py={0.5}
													borderRadius="full"
													borderWidth="1px"
													borderColor="gray.200"
													bg="white"
													fontSize="xs"
													color="gray.500"
												>
													{chip}
												</Box>
											))}
										</Flex>
									</Box>
									<Grid templateColumns={{ base: '1fr', md: 'repeat(3, 1fr)' }} p={0}>
										<Box p={3} fontSize="sm" display="flex" flexDirection="column" gap={1}>
											<Flex align="center" justify="space-between">
												<Text fontSize="xs" fontWeight={600} color="gray.500" letterSpacing="0.05em">
													ĐIỀU KIỆN
												</Text>
												<Link fontSize="xs" color="blue.600" onClick={() => setStep(2)}>
													Sửa
												</Link>
											</Flex>
											<Text color="gray.800">{condText}</Text>
										</Box>
										<Box p={3} fontSize="sm" display="flex" flexDirection="column" gap={1} borderLeftWidth={{ base: 0, md: '1px' }} borderLeftColor="gray.200" borderTopWidth={{ base: '1px', md: 0 }} borderTopColor="gray.200">
											<Flex align="center" justify="space-between">
												<Text fontSize="xs" fontWeight={600} color="gray.500" letterSpacing="0.05em">
													PHẦN THƯỞNG
												</Text>
												<Link fontSize="xs" color="blue.600" onClick={() => setStep(3)}>
													Sửa
												</Link>
											</Flex>
											<Text color="gray.800">Sẽ {rewardText}</Text>
										</Box>
										<Box p={3} fontSize="sm" display="flex" flexDirection="column" gap={1} borderLeftWidth={{ base: 0, md: '1px' }} borderLeftColor="gray.200" borderTopWidth={{ base: '1px', md: 0 }} borderTopColor="gray.200">
											<Flex align="center" justify="space-between">
												<Text fontSize="xs" fontWeight={600} color="gray.500" letterSpacing="0.05em">
													QUY TẮC
												</Text>
												<Link fontSize="xs" color="blue.600" onClick={() => setStep(4)}>
													Sửa
												</Link>
											</Flex>
											<Text color="gray.500">
												{form.autoApply ? 'Tự áp dụng' : 'Chọn thủ công'} · {form.stackable ? 'có cộng dồn' : 'không cộng dồn'} ·{' '}
												{form.perCustomerLimit ? `tối đa ${form.perCustomerLimit} lần/khách` : 'không giới hạn số lần/khách'}
												{form.minOrderAmount ? ` · đơn từ ${formatVnd(form.minOrderAmount)}đ` : ''}
											</Text>
										</Box>
									</Grid>
								</Box>

								<HStack spacing={2} flexWrap="wrap">
									<Button variant="outline" onClick={() => save(false)} isLoading={saving} isDisabled={!loaded}>
										Lưu nháp
									</Button>
									<Button colorScheme="blue" onClick={() => save(true)} isLoading={saving} isDisabled={!loaded || missing.length > 0}>
										Kích hoạt ngay
									</Button>
									<Text fontSize="xs" color="gray.500">
										Kích hoạt thất bại nếu cấu hình chưa đủ — hệ thống sẽ báo lỗi cụ thể.
									</Text>
								</HStack>
							</VStack>
						)}
					</Box>

					{/* Cột preview — luôn hiển thị; mobile thu gọn được */}
					<PreviewPanel
						name={form.name}
						description={form.description}
						startDate={form.startDate}
						endDate={form.endDate}
						statusLabel={statusInfo.label}
						statusColor={statusInfo.color}
					/>
				</Grid>

				{/* Dòng trạng thái bước ở đáy khung */}
				<Flex
					align="center"
					px={{ base: 4, md: 6 }}
					py={2.5}
					borderTop="1px solid"
					borderColor="gray.200"
					bg="gray.50"
					borderBottomRadius="lg"
				>
					<Text fontSize="sm" color="gray.500" display={{ base: 'none', md: 'block' }}>
						Bước {step}/5 — {STEPS[step - 1]}
					</Text>
					<Text fontSize="sm" color="gray.500" display={{ base: 'block', md: 'none' }}>
						Bước {step}/5
					</Text>
				</Flex>
			</Box>
		</Box>
	);
};

export default PromotionForm;
