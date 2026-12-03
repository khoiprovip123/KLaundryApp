import React, { useEffect, useMemo, useState } from 'react';
import {
	Box,
	Button,
	Checkbox,
	FormControl,
	FormLabel,
	HStack,
	Input,
	NumberIncrementStepper,
	NumberDecrementStepper,
	NumberInput,
	NumberInputField,
	NumberInputStepper,
	Select,
	Text,
	Textarea,
	VStack,
} from '@chakra-ui/react';
import { useNavigate, useParams } from 'react-router-dom';
import PageHeader from '../../components/ui/PageHeader';
import { useToast } from '../../hooks/useToast';
import { getServices, type ServiceDto } from '../../api/services';
import { activatePromotion, createPromotion, getPromotionById, updatePromotion } from '../../api/promotions';
import { CONDITION_LABELS, REWARD_LABELS } from './List';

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

	const serviceOptions = (
		<Select
			value={form.conditionServiceId ?? ''}
			onChange={(e) => set('conditionServiceId', e.target.value || null)}
			placeholder="— Tất cả dịch vụ —"
		>
			{services.map((s) => (
				<option key={s.id} value={s.id}>
					{s.name}
				</option>
			))}
		</Select>
	);

	const previewText = useMemo(() => {
		const cond =
			form.conditionType === 'order_count'
				? `Khách hoàn thành ${form.conditionCount ?? '?'} đơn${form.conditionServiceId ? ` có dịch vụ ${services.find((s) => s.id === form.conditionServiceId)?.name ?? ''}` : ''}`
				: form.conditionType === 'service_usage'
					? `Khách dùng dịch vụ ${services.find((s) => s.id === form.conditionServiceId)?.name ?? '…'} đủ ${form.conditionCount ?? '?'} lần`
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
						? `1 lượt miễn phí dịch vụ ${services.find((s) => s.id === form.rewardFreeServiceId)?.name ?? '…'}${form.rewardFreeMaxWeight ? ` tối đa ${form.rewardFreeMaxWeight}kg` : ''}`
						: form.rewardType === 'points'
							? `tặng ${form.rewardValue} điểm`
							: `voucher ${formatVnd(form.rewardValue)}đ${form.rewardMaxAmount ? ` cho đơn từ ${formatVnd(form.rewardMaxAmount)}đ` : ''}`;

		const expiry = form.rewardValidityDays ? ` Phần thưởng có hạn dùng ${form.rewardValidityDays} ngày.` : '';
		return `${cond} sẽ ${reward}.${expiry}${form.repeatCycle ? ' Sau khi nhận thưởng, tiếp tục tích lũy chu kỳ mới.' : ''}`;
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

	const steps = ['Thông tin', 'Điều kiện', 'Phần thưởng', 'Quy tắc', 'Xem trước'];

	return (
		<Box w="100%" display="flex" flexDirection="column" gap={4}>
			<PageHeader
				title={isEdit ? 'Sửa chương trình' : 'Tạo chương trình khuyến mãi'}
				description={`Bước ${step}/5: ${steps[step - 1]}`}
				actions={
					<HStack>
						<Button variant="outline" onClick={() => navigate('/app/promotions')}>
							Hủy
						</Button>
						{step > 1 && (
							<Button variant="outline" onClick={() => setStep(step - 1)}>
								← Trước
							</Button>
						)}
						{step < 5 && (
							<Button colorScheme="blue" onClick={() => setStep(step + 1)}>
								Tiếp →
							</Button>
						)}
					</HStack>
				}
			/>

			<Box maxW="720px">
				{step === 1 && (
					<VStack spacing={4} align="stretch">
						<FormControl isRequired>
							<FormLabel>Tên chương trình</FormLabel>
							<Input value={form.name} onChange={(e) => set('name', e.target.value)} placeholder="vd: Giặt 10 lần tặng 1 lần" />
						</FormControl>
						<FormControl>
							<FormLabel>Mô tả</FormLabel>
							<Textarea rows={2} value={form.description} onChange={(e) => set('description', e.target.value)} placeholder="Tùy chọn" />
						</FormControl>
						<HStack>
							<FormControl>
								<FormLabel>Ngày bắt đầu</FormLabel>
								<Input type="date" value={form.startDate} onChange={(e) => set('startDate', e.target.value)} />
							</FormControl>
							<FormControl>
								<FormLabel>Ngày kết thúc</FormLabel>
								<Input type="date" value={form.endDate} onChange={(e) => set('endDate', e.target.value)} />
							</FormControl>
						</HStack>
					</VStack>
				)}

				{step === 2 && (
					<VStack spacing={4} align="stretch">
						<FormControl isRequired>
							<FormLabel>Loại điều kiện</FormLabel>
							<Select value={form.conditionType} onChange={(e) => set('conditionType', e.target.value)}>
								{Object.entries(CONDITION_LABELS).map(([k, v]) => (
									<option key={k} value={k}>
										{v}
									</option>
								))}
							</Select>
						</FormControl>

						{(form.conditionType === 'order_count' || form.conditionType === 'service_usage') && (
							<>
								<FormControl isRequired>
									<FormLabel>{form.conditionType === 'order_count' ? 'Số đơn đủ điều kiện' : 'Số lần dùng dịch vụ'}</FormLabel>
									<NumberInput value={form.conditionCount ?? 1} min={1} onChange={(_, v) => set('conditionCount', Math.round(v) || 1)}>
										<NumberInputField />
										<NumberInputStepper>
											<NumberIncrementStepper />
										<NumberDecrementStepper />
										</NumberInputStepper>
									</NumberInput>
								</FormControl>
								<FormControl>
									<FormLabel>{form.conditionType === 'order_count' ? 'Chỉ tính đơn có dịch vụ (tùy chọn)' : 'Dịch vụ áp dụng'}</FormLabel>
									{serviceOptions}
								</FormControl>
							</>
						)}

						{form.conditionType === 'spend_amount' && (
							<>
								<FormControl isRequired>
									<FormLabel>Mức chi tiêu (VND)</FormLabel>
									<NumberInput value={form.conditionAmount ?? 0} min={1} onChange={(_, v) => set('conditionAmount', Math.round(v))}>
										<NumberInputField />
									</NumberInput>
								</FormControl>
								<FormControl>
									<FormLabel>Chu kỳ tính (số ngày, trống = không giới hạn)</FormLabel>
									<NumberInput value={form.conditionPeriodDays ?? 0} min={0} onChange={(_, v) => set('conditionPeriodDays', v > 0 ? Math.round(v) : null)}>
										<NumberInputField />
									</NumberInput>
								</FormControl>
							</>
						)}

						{form.conditionType === 'order_min_value' && (
							<FormControl isRequired>
								<FormLabel>Giá trị đơn tối thiểu (VND)</FormLabel>
								<NumberInput value={form.conditionAmount ?? 0} min={1} onChange={(_, v) => set('conditionAmount', Math.round(v))}>
									<NumberInputField />
								</NumberInput>
							</FormControl>
						)}

						{form.conditionType === 'day_of_week' && (
							<FormControl>
								<FormLabel>Ngày áp dụng</FormLabel>
								<HStack flexWrap="wrap" gap={2}>
									{WEEKDAYS.map((d, i) => {
										const key = String(i + 1);
										const checked = form.weekDays.includes(key);
										return (
											<Button
												key={key}
												size="sm"
												variant={checked ? 'solid' : 'outline'}
												colorScheme={checked ? 'blue' : 'gray'}
												onClick={() =>
													set('weekDays', checked ? form.weekDays.filter((w) => w !== key) : [...form.weekDays, key].sort())
												}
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

						<FormControl>
							<FormLabel>Khối lượng đơn tối thiểu (kg, tùy chọn)</FormLabel>
							<NumberInput value={form.minWeight ?? 0} min={0} onChange={(_, v) => set('minWeight', v > 0 ? v : null)}>
								<NumberInputField />
							</NumberInput>
						</FormControl>
					</VStack>
				)}

				{step === 3 && (
					<VStack spacing={4} align="stretch">
						<FormControl isRequired>
							<FormLabel>Loại phần thưởng</FormLabel>
							<Select value={form.rewardType} onChange={(e) => set('rewardType', e.target.value)}>
								{Object.entries(REWARD_LABELS).map(([k, v]) => (
									<option key={k} value={k}>
										{v}
									</option>
								))}
							</Select>
						</FormControl>

						{form.rewardType === 'percent_off' && (
							<>
								<FormControl isRequired>
									<FormLabel>Phần trăm giảm</FormLabel>
									<NumberInput value={form.rewardValue} min={1} max={100} onChange={(_, v) => set('rewardValue', v)}>
										<NumberInputField />
									</NumberInput>
								</FormControl>
								<FormControl>
									<FormLabel>Giảm tối đa (VND, tùy chọn)</FormLabel>
									<NumberInput value={form.rewardMaxAmount ?? 0} min={0} onChange={(_, v) => set('rewardMaxAmount', v > 0 ? Math.round(v) : null)}>
										<NumberInputField />
									</NumberInput>
								</FormControl>
							</>
						)}
						{(form.rewardType === 'fixed_amount_off' || form.rewardType === 'points') && (
							<FormControl isRequired>
								<FormLabel>{form.rewardType === 'points' ? 'Số điểm tặng' : 'Số tiền giảm (VND)'}</FormLabel>
								<NumberInput value={form.rewardValue} min={1} onChange={(_, v) => set('rewardValue', Math.round(v))}>
									<NumberInputField />
								</NumberInput>
							</FormControl>
						)}
						{form.rewardType === 'voucher' && (
							<>
								<FormControl isRequired>
									<FormLabel>Giá trị voucher (VND)</FormLabel>
									<NumberInput value={form.rewardValue} min={1} onChange={(_, v) => set('rewardValue', Math.round(v))}>
										<NumberInputField />
									</NumberInput>
								</FormControl>
								<FormControl>
									<FormLabel>Giảm tối đa / điều kiện đơn tối thiểu (VND, tùy chọn)</FormLabel>
									<NumberInput value={form.rewardMaxAmount ?? 0} min={0} onChange={(_, v) => set('rewardMaxAmount', v > 0 ? Math.round(v) : null)}>
										<NumberInputField />
									</NumberInput>
								</FormControl>
							</>
						)}
						{form.rewardType === 'free_service' && (
							<>
								<FormControl isRequired>
									<FormLabel>Dịch vụ được miễn phí</FormLabel>
									<Select value={form.rewardFreeServiceId ?? ''} onChange={(e) => set('rewardFreeServiceId', e.target.value || null)} placeholder="— Chọn dịch vụ —">
										{services.map((s) => (
											<option key={s.id} value={s.id}>
												{s.name}
											</option>
										))}
									</Select>
								</FormControl>
								<FormControl>
									<FormLabel>Giới hạn khối lượng miễn phí (kg, tùy chọn)</FormLabel>
									<NumberInput value={form.rewardFreeMaxWeight ?? 0} min={0} onChange={(_, v) => set('rewardFreeMaxWeight', v > 0 ? v : null)}>
										<NumberInputField />
									</NumberInput>
									<Text fontSize="xs" color="gray.500" mt={1}>
										Phần vượt quá giới hạn tính theo giá dịch vụ hiện hành.
									</Text>
								</FormControl>
							</>
						)}

						<FormControl>
							<FormLabel>Hạn sử dụng phần thưởng cấp ra (số ngày)</FormLabel>
							<NumberInput value={form.rewardValidityDays ?? 60} min={1} onChange={(_, v) => set('rewardValidityDays', Math.round(v) || 60)}>
								<NumberInputField />
							</NumberInput>
						</FormControl>
						<Checkbox isChecked={form.repeatCycle} onChange={(e) => set('repeatCycle', e.target.checked)}>
							Lặp lại: sau khi nhận thưởng, tích lũy chu kỳ mới
						</Checkbox>
					</VStack>
				)}

				{step === 4 && (
					<VStack spacing={4} align="stretch">
						<FormControl>
							<FormLabel>Giá trị đơn tối thiểu để áp dụng (VND, tùy chọn)</FormLabel>
							<NumberInput value={form.minOrderAmount ?? 0} min={0} onChange={(_, v) => set('minOrderAmount', v > 0 ? Math.round(v) : null)}>
								<NumberInputField />
							</NumberInput>
						</FormControl>
						<FormControl>
							<FormLabel>Giới hạn số lần nhận thưởng / khách (trống = không giới hạn)</FormLabel>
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
						<Box borderWidth="1px" borderRadius="lg" p={4} bg="blue.50">
							<Text fontWeight={600}>{form.name || '(chưa đặt tên)'}</Text>
							<Text fontSize="sm" mt={2}>
								{previewText}
							</Text>
						</Box>
						<HStack>
							<Button variant="outline" onClick={() => save(false)} isLoading={saving} isDisabled={!loaded}>
								Lưu nháp
							</Button>
							<Button colorScheme="blue" onClick={() => save(true)} isLoading={saving} isDisabled={!loaded}>
								Kích hoạt ngay
							</Button>
						</HStack>
						<Text fontSize="xs" color="gray.500">
							Kích hoạt thất bại nếu cấu hình chưa đủ — hệ thống sẽ báo lỗi cụ thể.
						</Text>
					</VStack>
				)}
			</Box>
		</Box>
	);
};

export default PromotionForm;
