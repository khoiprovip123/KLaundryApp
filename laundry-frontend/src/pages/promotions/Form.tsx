import React, { useEffect, useMemo, useState } from 'react';
import {
	Box,
	Button,
	Checkbox,
	Flex,
	FormControl,
	FormLabel,
	Grid,
	HStack,
	IconButton,
	Input,
	NumberInput,
	NumberInputField,
	Select,
	Text,
	Textarea,
	VStack,
} from '@chakra-ui/react';
import { ArrowBackIcon } from '@chakra-ui/icons';
import {
	FiCalendar,
	FiSmile,
	FiCheck,
	FiDollarSign,
	FiEye,
	FiFileText,
	FiGift,
	FiInfo,
	FiPercent,
	FiRepeat,
	FiShoppingBag,
	FiStar,
	FiTag,
	FiTrendingUp,
	FiUserPlus,
} from 'react-icons/fi';
import { useNavigate, useParams } from 'react-router-dom';
import { useToast } from '../../hooks/useToast';
import { getServices, type ServiceDto } from '../../api/services';
import { activatePromotion, createPromotion, getPromotionById, updatePromotion } from '../../api/promotions';

const formatVnd = (v: number) => new Intl.NumberFormat('vi-VN').format(v);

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

const CONDITION_CARDS: { value: string; label: string; desc: string; icon: React.FC }[] = [
	{ value: 'order_count', label: 'Số lượt giặt', desc: 'Hoàn thành N đơn', icon: FiRepeat },
	{ value: 'service_usage', label: 'Số lần dùng dịch vụ', desc: 'Dùng 1 dịch vụ N lần', icon: FiShoppingBag },
	{ value: 'spend_amount', label: 'Chi tiêu tích lũy', desc: 'Đủ X ₫ trong N ngày', icon: FiTrendingUp },
	{ value: 'new_customer', label: 'Khách mới', desc: 'Đơn đầu tiên', icon: FiUserPlus },
	{ value: 'order_min_value', label: 'Đơn tối thiểu', desc: 'Đơn từ X ₫', icon: FiFileText },
	{ value: 'day_of_week', label: 'Ngày trong tuần', desc: 'Chọn T2…CN', icon: FiCalendar },
	{ value: 'birthday', label: 'Tháng sinh nhật', desc: 'Theo tháng của khách', icon: FiSmile },
];

const REWARD_CARDS: { value: string; label: string; desc: string; icon: React.FC }[] = [
	{ value: 'percent_off', label: 'Giảm %', desc: 'Có trần tối đa', icon: FiPercent },
	{ value: 'fixed_amount_off', label: 'Giảm tiền', desc: 'Số ₫ cố định', icon: FiDollarSign },
	{ value: 'free_service', label: 'Miễn phí dịch vụ', desc: '1 lượt, giới hạn kg', icon: FiGift },
	{ value: 'points', label: 'Tặng điểm', desc: 'Điểm đổi được quà', icon: FiStar },
	{ value: 'voucher', label: 'Voucher', desc: 'Dùng cho đơn sau', icon: FiTag },
];

const STEPS = ['Thông tin', 'Điều kiện', 'Phần thưởng', 'Quy tắc', 'Xem trước'];

const TypeCard: React.FC<{
	icon: React.FC;
	label: string;
	desc: string;
	selected: boolean;
	onClick: () => void;
}> = ({ icon: Icon, label, desc, selected, onClick }) => (
	<Box
		as="button"
		textAlign="left"
		p={3}
		borderRadius="md"
		borderWidth="2px"
		borderColor={selected ? 'blue.500' : 'gray.200'}
		bg={selected ? 'blue.50' : 'gray.50'}
		onClick={onClick}
		_hover={{ borderColor: selected ? 'blue.500' : 'blue.300' }}
		display="flex"
		flexDirection="column"
		alignItems="flex-start"
		gap={1}
	>
		<Box color={selected ? 'blue.600' : 'gray.500'}>
			<Icon />
		</Box>
		<Text fontSize="sm" fontWeight={600} color={selected ? 'blue.700' : 'gray.800'} lineHeight="1.2">
			{label}
		</Text>
		<Text fontSize="xs" color="gray.500">
			{desc}
		</Text>
	</Box>
);

const Stepper: React.FC<{ step: number; onGo: (s: number) => void }> = ({ step, onGo }) => (
	<Flex
		align="center"
		px={{ base: 4, md: 6 }}
		py={3}
		bg="gray.50"
		borderBottom="1px solid"
		borderColor="gray.200"
		gap={1}
		overflowX="auto"
	>
		{STEPS.map((label, i) => {
			const n = i + 1;
			const done = n < step;
			const current = n === step;
			return (
				<React.Fragment key={label}>
					{i > 0 && <Flex flex="1" h="1px" bg="gray.200" minW="12px" mx={1} />}
					<Flex
						align="center"
						gap={1.5}
						as={done ? 'button' : undefined}
						onClick={done ? () => onGo(n) : undefined}
						cursor={done ? 'pointer' : 'default'}
						flexShrink={0}
					>
						<Flex
							w={6}
							h={6}
							borderRadius="full"
							align="center"
							justify="center"
							fontSize="xs"
							bg={done ? 'green.100' : current ? 'blue.600' : 'white'}
							color={done ? 'green.800' : current ? 'white' : 'gray.500'}
							borderWidth={done || current ? 0 : '1px'}
							borderColor="gray.300"
						>
							{done ? <FiCheck size={12} /> : n}
						</Flex>
						<Text
							fontSize="sm"
							color={current ? 'blue.700' : 'gray.500'}
							fontWeight={current ? 600 : 500}
							whiteSpace="nowrap"
							display={{ base: current ? 'block' : 'none', md: 'block' }}
						>
							{label}
						</Text>
					</Flex>
				</React.Fragment>
			);
		})}
	</Flex>
);

const PreviewPanel: React.FC<{ text: string }> = ({ text }) => (
	<Box
		p={{ base: 4, lg: 3 }}
		bg="gray.50"
		borderTop={{ base: '1px solid', lg: 'none' }}
		borderLeft={{ base: 'none', lg: '1px solid' }}
		borderColor="gray.200"
	>
		<Flex align="center" gap={1} fontSize="sm" color="gray.500" mb={2}>
			<FiEye />
			<Text as="span">Xem trước — cập nhật realtime</Text>
		</Flex>
		<Box bg="white" borderWidth="1px" borderColor="gray.200" borderRadius="md" p={3} fontSize="sm" lineHeight="1.7" color="gray.800">
			{text}
		</Box>
		<Flex align="flex-start" gap={1} fontSize="xs" color="gray.500" mt={2}>
			<Box mt="2px">
				<FiInfo size={12} />
			</Box>
			<Text as="span">Câu xem trước sinh trực tiếp từ form — dùng giải thích cho khách.</Text>
		</Flex>
	</Box>
);

const PromotionForm: React.FC = () => {
	const { id } = useParams<{ id: string }>();
	const isEdit = !!id;
	const navigate = useNavigate();
	const toast = useToast();
	const [services, setServices] = useState<ServiceDto[]>([]);
	const [form, setForm] = useState<FormState>(initialState);
	const [step, setStep] = useState(1);
	const [saving, setSaving] = useState(false);
	// Sửa chương trình: chỉ cho lưu khi đã tải đủ dữ liệu hiện tại (tránh ghi đè bằng form mặc định).
	const [loaded, setLoaded] = useState(!isEdit);

	useEffect(() => {
		void getServices({ limit: 200, offset: 0 })
			.then((res) => setServices(res.items ?? []))
			.catch(() => setServices([]));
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

	const previewText = useMemo(() => {
		const cond =
			form.conditionType === 'order_count'
				? `Khách hoàn thành ${form.conditionCount ?? '?'} đơn${form.conditionServiceId ? ` có dịch vụ ${serviceName(form.conditionServiceId)}` : ''}`
				: form.conditionType === 'service_usage'
					? `Khách dùng dịch vụ ${serviceName(form.conditionServiceId) || '…'} đủ ${form.conditionCount ?? '?'} lần`
					: form.conditionType === 'spend_amount'
						? `Khách chi tiêu đủ ${formatVnd(form.conditionAmount ?? 0)}đ trong ${form.conditionPeriodDays ?? '∞'} ngày`
						: form.conditionType === 'new_customer'
							? 'Khách mới có đơn đầu tiên'
							: form.conditionType === 'order_min_value'
								? `Đơn từ ${formatVnd(form.conditionAmount ?? 0)}đ`
								: form.conditionType === 'day_of_week'
									? `Đơn vào ${form.weekDays.length ? form.weekDays.map((d) => WEEKDAYS[Number(d) - 1]).join(', ') : '…'}`
									: 'Trong tháng sinh nhật của khách';

		const reward =
			form.rewardType === 'percent_off'
				? `giảm ${form.rewardValue}%${form.rewardMaxAmount ? ` tối đa ${formatVnd(form.rewardMaxAmount)}đ` : ''}`
				: form.rewardType === 'fixed_amount_off'
					? `giảm ${formatVnd(form.rewardValue)}đ`
					: form.rewardType === 'free_service'
						? `1 lượt miễn phí dịch vụ ${serviceName(form.rewardFreeServiceId) || '…'}${form.rewardFreeMaxWeight ? ` tối đa ${form.rewardFreeMaxWeight}kg` : ''}`
						: form.rewardType === 'points'
							? `tặng ${form.rewardValue} điểm`
							: `voucher ${formatVnd(form.rewardValue)}đ${form.rewardMaxAmount ? ` cho đơn từ ${formatVnd(form.rewardMaxAmount)}đ` : ''}`;

		const expiry = form.rewardValidityDays ? ` Phần thưởng có hạn dùng ${form.rewardValidityDays} ngày.` : '';
		return `${cond} sẽ ${reward}.${expiry}${form.repeatCycle ? ' Sau khi nhận thưởng, tiếp tục tích lũy chu kỳ mới.' : ''}`;
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [form, services]);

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

	const fmtDate = (iso: string) => (iso ? new Date(iso).toLocaleDateString('vi-VN') : '');

	// Summary chips (bước 5)
	const summaryChips = [
		`${conditionCard.label}${form.conditionType === 'order_count' && form.conditionCount ? ` (${form.conditionCount})` : ''} → ${rewardCard.label}`,
		form.startDate || form.endDate ? `${fmtDate(form.startDate) || '…'} → ${fmtDate(form.endDate) || '…'}` : 'Không giới hạn thời gian',
		form.autoApply ? 'Tự áp dụng' : 'Chọn thủ công',
		form.stackable ? 'Cộng dồn' : 'Không cộng dồn',
	];

	return (
		<Box w="100%" display="flex" flexDirection="column" gap={4}>
			{/* Khung wizard: header + stepper + body */}
			<Box borderWidth="1px" borderColor="gray.200" borderRadius="lg" overflow="hidden" bg="white">
				{/* Header */}
				<Flex wrap="wrap" align="center" justify="space-between" gap={2} px={{ base: 4, md: 6 }} pt={4} pb={2} borderBottom="1px solid" borderColor="gray.200">
					<Flex align="center" gap={2} minW={0}>
						<IconButton aria-label="Quay lại" icon={<ArrowBackIcon />} variant="ghost" size="sm" onClick={() => navigate('/app/promotions')} />
						<Box minW={0}>
							<Text fontWeight={600} color="gray.800" noOfLines={1}>
								{isEdit ? 'Sửa chương trình' : 'Tạo chương trình khuyến mãi'}
							</Text>
							<Text fontSize="sm" color="gray.500">
								Bước {step}/5 — {STEPS[step - 1]}
							</Text>
						</Box>
					</Flex>
					<HStack spacing={2}>
						<Button size="sm" variant="outline" onClick={() => navigate('/app/promotions')}>
							Huỷ
						</Button>
						{step > 1 && (
							<Button size="sm" variant="outline" onClick={() => setStep(step - 1)}>
								← Trước
							</Button>
						)}
						{step < 5 && (
							<Button size="sm" colorScheme="blue" onClick={goNext}>
								Tiếp →
							</Button>
						)}
					</HStack>
				</Flex>

				<Stepper step={step} onGo={setStep} />

				<Grid templateColumns={{ base: '1fr', lg: step >= 2 ? 'minmax(0, 1fr) 380px' : '1fr' }}>
					{/* Cột form */}
					<Box p={{ base: 4, md: 6 }} display="flex" flexDirection="column" gap={4}>
						{step === 1 && (
							<VStack spacing={4} align="stretch">
								<FormControl isRequired>
									<FormLabel fontSize="sm">Tên chương trình</FormLabel>
									<Input value={form.name} onChange={(e) => set('name', e.target.value)} placeholder="vd: Giặt 10 lần tặng 1 lần" />
								</FormControl>
								<FormControl>
									<FormLabel fontSize="sm">Mô tả</FormLabel>
									<Textarea rows={2} value={form.description} onChange={(e) => set('description', e.target.value)} placeholder="Tuỳ chọn" />
								</FormControl>
								<HStack spacing={4}>
									<FormControl>
										<FormLabel fontSize="sm">Ngày bắt đầu</FormLabel>
										<Input type="date" value={form.startDate} onChange={(e) => set('startDate', e.target.value)} />
									</FormControl>
									<FormControl>
										<FormLabel fontSize="sm">Ngày kết thúc</FormLabel>
										<Input type="date" value={form.endDate} onChange={(e) => set('endDate', e.target.value)} />
									</FormControl>
								</HStack>
							</VStack>
						)}

						{step === 2 && (
							<VStack spacing={4} align="stretch">
								<Text fontSize="sm" fontWeight={600}>
									Chọn loại điều kiện
								</Text>
								<Grid templateColumns={{ base: 'repeat(2, 1fr)', md: 'repeat(3, 1fr)' }} gap={2}>
									{CONDITION_CARDS.map((c) => (
										<TypeCard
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
									<Text fontSize="sm" fontWeight={600} color="gray.500">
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
												<FormLabel fontSize="sm">
													{form.conditionType === 'order_count' ? 'Chỉ tính đơn có dịch vụ (tuỳ chọn)' : 'Dịch vụ áp dụng'}
												</FormLabel>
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
												<FormLabel fontSize="sm">Chu kỳ tính (số ngày, trống = không giới hạn)</FormLabel>
												<NumberInput value={form.conditionPeriodDays ?? 0} min={0} onChange={(_, v) => set('conditionPeriodDays', v > 0 ? Math.round(v) : null)}>
													<NumberInputField bg="white" />
												</NumberInput>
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
									</FormControl>
								</Box>
							</VStack>
						)}

						{step === 3 && (
							<VStack spacing={4} align="stretch">
								<Text fontSize="sm" fontWeight={600}>
									Chọn loại phần thưởng
								</Text>
								<Grid templateColumns={{ base: 'repeat(2, 1fr)', md: 'repeat(5, 1fr)' }} gap={2}>
									{REWARD_CARDS.map((c) => (
										<TypeCard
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
									<Text fontSize="sm" fontWeight={600} color="gray.500">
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
											</FormControl>
											<FormControl>
												<FormLabel fontSize="sm">Giới hạn khối lượng miễn phí (kg, tuỳ chọn)</FormLabel>
												<NumberInput value={form.rewardFreeMaxWeight ?? 0} min={0} onChange={(_, v) => set('rewardFreeMaxWeight', v > 0 ? v : null)}>
													<NumberInputField bg="white" />
												</NumberInput>
												<Text fontSize="xs" color="gray.500" mt={1}>
													Phần vượt quá giới hạn tính theo giá dịch vụ hiện hành.
												</Text>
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
								</Box>
							</VStack>
						)}

						{step === 4 && (
							<VStack spacing={4} align="stretch" maxW="560px">
								<FormControl>
									<FormLabel fontSize="sm">Giá trị đơn tối thiểu để áp dụng (VND, tuỳ chọn)</FormLabel>
									<NumberInput value={form.minOrderAmount ?? 0} min={0} onChange={(_, v) => set('minOrderAmount', v > 0 ? Math.round(v) : null)}>
										<NumberInputField />
									</NumberInput>
								</FormControl>
								<FormControl>
									<FormLabel fontSize="sm">Giới hạn số lần nhận thưởng / khách (trống = không giới hạn)</FormLabel>
									<NumberInput value={form.perCustomerLimit ?? 0} min={0} onChange={(_, v) => set('perCustomerLimit', v > 0 ? Math.round(v) : null)}>
										<NumberInputField />
									</NumberInput>
								</FormControl>
								<Checkbox isChecked={form.autoApply} onChange={(e) => set('autoApply', e.target.checked)}>
									Tự động áp dụng khi điều kiện thỏa (nếu tắt, nhân viên chọn thủ công)
								</Checkbox>
								<Checkbox isChecked={form.stackable} onChange={(e) => set('stackable', e.target.checked)}>
									Cho phép cộng dồn với chương trình khác
								</Checkbox>
								<Text fontSize="xs" color="gray.500">
									Mặc định một đơn chỉ nhận một chương trình giảm giá tốt nhất.
								</Text>
							</VStack>
						)}

						{step === 5 && (
							<VStack spacing={4} align="stretch">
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
									<Grid templateColumns={{ base: '1fr', md: 'repeat(3, 1fr)' }} gap={{ base: 3, md: 0 }} p={{ base: 3, md: 0 }}>
										<Box p={3} fontSize="sm" display="flex" flexDirection="column" gap={1}>
											<Text fontSize="xs" fontWeight={600} color="green.600">
												ĐIỀU KIỆN
											</Text>
											<Text color="gray.800">{previewText.split(' sẽ ')[0]}</Text>
										</Box>
										<Box p={3} fontSize="sm" display="flex" flexDirection="column" gap={1} borderLeftWidth={{ base: 0, md: '1px' }} borderLeftColor="gray.200">
											<Text fontSize="xs" fontWeight={600} color="purple.600">
												PHẦN THƯỞNG
											</Text>
											<Text color="gray.800">
												{previewText.includes(' sẽ ') ? `Sẽ ${previewText.split(' sẽ ')[1]?.split('. Phần thưởng')[0] ?? ''}` : ''}
											</Text>
										</Box>
										<Box p={3} fontSize="sm" display="flex" flexDirection="column" gap={1} borderLeftWidth={{ base: 0, md: '1px' }} borderLeftColor="gray.200">
											<Text fontSize="xs" fontWeight={600} color="teal.600">
												QUY TẮC
											</Text>
											<Text color="gray.500">
												{form.autoApply ? 'Tự áp dụng' : 'Chọn thủ công'} · {form.stackable ? 'có cộng dồn' : 'không cộng dồn'} ·{' '}
												{form.perCustomerLimit ? `tối đa ${form.perCustomerLimit} lần/khách` : 'không giới hạn số lần/khách'}
												{form.minOrderAmount ? ` · đơn từ ${formatVnd(form.minOrderAmount)}đ` : ''}
											</Text>
										</Box>
									</Grid>
								</Box>

								<HStack spacing={2}>
									<Button variant="outline" onClick={() => save(false)} isLoading={saving} isDisabled={!loaded}>
										Lưu nháp
									</Button>
									<Button colorScheme="blue" onClick={() => save(true)} isLoading={saving} isDisabled={!loaded}>
										Kích hoạt ngay
									</Button>
									<Text fontSize="xs" color="gray.500">
										Kích hoạt thất bại nếu cấu hình chưa đủ — hệ thống sẽ báo lỗi cụ thể.
									</Text>
								</HStack>
							</VStack>
						)}
					</Box>

					{/* Cột preview — hiện từ bước 2 */}
					{step >= 2 && <PreviewPanel text={previewText} />}
				</Grid>
			</Box>
		</Box>
	);
};

export default PromotionForm;
