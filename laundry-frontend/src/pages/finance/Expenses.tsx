import React, { useEffect, useState } from 'react';
import { formatPriceInput, parsePriceInput } from '../../utils/currencyFormat';
import {
	Badge,
	Box,
	Button,
	Card,
	Flex,
	FormControl,
	FormLabel,
	IconButton,
	Input,
	Modal,
	ModalBody,
	ModalCloseButton,
	ModalContent,
	ModalFooter,
	ModalHeader,
	ModalOverlay,
	Select,
	Text,
	Textarea,
	useDisclosure,
	VStack,
} from '@chakra-ui/react';
import { FiEdit2, FiPlus } from 'react-icons/fi';
import { FiInbox, FiXCircle } from 'react-icons/fi';
import PageHeader from '../../components/ui/PageHeader';
import FinanceTabs from './FinanceTabs';
import Pagination from '../../components/ui/Pagination';
import EmptyState from '../../components/ui/EmptyState';
import DataTable from '../../components/ui/DataTable';
import SearchInput from '../../components/SearchInput';
import ConfirmModal from '../../components/ConfirmModal';
import { ProtectedButton } from '../../components/ProtectedButton';
import { useSearchParams } from 'react-router-dom';
import { useToast } from '../../hooks/useToast';
import {
	cancelExpense,
	createExpense,
	getExpenses,
	updateExpense,
	getFinanceCategories,
	type ExpenseDto,
	type FinanceCategoryDto,
} from '../../api/finance';
import { Permissions } from '../../constants/permissions';
import { getPaymentMethodLabel, PaymentMethod } from '../../constants/paymentMethod';

const formatCurrency = (amount: number) =>
	new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(amount);
const formatDate = (iso: string) => new Date(iso).toLocaleDateString('vi-VN');

type ExpenseForm = {
	amount: string;
	categoryId: string;
	expenseDate: string;
	paymentMethod: string;
	payee: string;
	note: string;
};

const emptyForm = (): ExpenseForm => ({
	amount: '',
	categoryId: '',
	expenseDate: new Date().toISOString().slice(0, 10),
	paymentMethod: PaymentMethod.Cash,
	payee: '',
	note: '',
});

const Expenses: React.FC = () => {
	const toast = useToast();
	const [items, setItems] = useState<ExpenseDto[]>([]);
	const [totalItems, setTotalItems] = useState(0);
	const [offset, setOffset] = useState(0);
	const [pageSize, setPageSize] = useState(10);
	const [keyword, setKeyword] = useState('');
	const [loading, setLoading] = useState(false);
	const [categories, setCategories] = useState<FinanceCategoryDto[]>([]);

	const { isOpen: isFormOpen, onOpen: onFormOpen, onClose: onFormClose } = useDisclosure();

	// ?new=1 (từ nút "Tạo phiếu ..." trên Sổ giao dịch) → mở sẵn modal ghi mới
	const [searchParams, setSearchParams] = useSearchParams();
	useEffect(() => {
		if (searchParams.get('new') === '1') {
			openCreate();
			searchParams.delete('new');
			setSearchParams(searchParams, { replace: true });
		}
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, []);
	const { isOpen: isCancelOpen, onOpen: onCancelOpen, onClose: onCancelClose } = useDisclosure();
	const [editing, setEditing] = useState<ExpenseDto | null>(null);
	const [form, setForm] = useState<ExpenseForm>(emptyForm());
	const [cancelTarget, setCancelTarget] = useState<ExpenseDto | null>(null);
	const [cancelReason, setCancelReason] = useState('');
	const [saving, setSaving] = useState(false);

	const load = async () => {
		setLoading(true);
		try {
			const res = await getExpenses({ limit: pageSize, offset, search: keyword || undefined });
			setItems(res.items ?? []);
			setTotalItems(res.totalItems ?? 0);
		} catch {
			// handled
		} finally {
			setLoading(false);
		}
	};

	useEffect(() => {
		void load();
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [offset, pageSize, keyword]);

	useEffect(() => {
		void getFinanceCategories('expense')
			.then((res) => setCategories(res.items ?? []))
			.catch(() => setCategories([]));
	}, []);

	const openCreate = () => {
		setEditing(null);
		setForm({ ...emptyForm(), categoryId: categories.find((c) => c.active)?.id ?? '' });
		onFormOpen();
	};

	const openEdit = (e: ExpenseDto) => {
		setEditing(e);
		setForm({
			amount: String(e.amount),
			categoryId: e.categoryId,
			expenseDate: e.expenseDate.slice(0, 10),
			paymentMethod: e.paymentMethod,
			payee: e.payee ?? '',
			note: e.note ?? '',
		});
		onFormOpen();
	};

	const submit = async () => {
		const amount = parsePriceInput(form.amount);
		if (!amount || amount <= 0) {
			toast({ status: 'error', title: 'Số tiền phải lớn hơn 0' });
			return;
		}
		if (!form.categoryId) {
			toast({ status: 'error', title: 'Chọn danh mục chi' });
			return;
		}
		setSaving(true);
		try {
			// Gửi đủ giờ hiện tại (giờ VN) — chỉ gửi ngày thì BE lưu 00:00, sổ giao dịch hiển thị sai giờ.
			const now = new Date();
			const pad = (n: number) => String(n).padStart(2, '0');
			const payload = {
				amount,
				categoryId: form.categoryId,
				expenseDate: `${form.expenseDate}T${pad(now.getHours())}:${pad(now.getMinutes())}:${pad(now.getSeconds())}+07:00`,
				paymentMethod: form.paymentMethod,
				payee: form.payee || null,
				note: form.note || null,
			};
			if (editing) await updateExpense(editing.id, payload);
			else await createExpense(payload);
			toast({ status: 'success', title: editing ? 'Đã cập nhật khoản chi' : 'Đã ghi khoản chi' });
			onFormClose();
			await load();
		} catch {
			// handled
		} finally {
			setSaving(false);
		}
	};

	const submitCancel = async () => {
		if (!cancelTarget) return;
		if (!cancelReason.trim()) {
			toast({ status: 'error', title: 'Nhập lý do hủy' });
			return;
		}
		setSaving(true);
		try {
			await cancelExpense(cancelTarget.id, cancelReason.trim());
			toast({ status: 'success', title: 'Đã hủy khoản chi' });
			onCancelClose();
			setCancelTarget(null);
			setCancelReason('');
			await load();
		} catch {
			// handled
		} finally {
			setSaving(false);
		}
	};

	return (
		<Box w="100%" display="flex" flexDirection="column">
			<PageHeader
				title="Khoản chi"
				description="Ghi chi phí vận hành theo danh mục — không xóa, chỉ hủy có lý do"
				actions={
					<ProtectedButton permission={Permissions.Finance_Expense_Create} leftIcon={<FiPlus />} colorScheme="blue" onClick={openCreate}>
						Ghi khoản chi
					</ProtectedButton>
				}
			/>

			<FinanceTabs />
			<Card overflow="hidden" display="flex" flexDirection="column" flex={{ md: '1' }} minH="0">
				<Box px={{ base: 4, md: 5 }} py={4}>
					<Box maxW={{ md: '420px' }}>
						<SearchInput
							value={keyword}
							onChange={(v) => {
								setKeyword(v);
								setOffset(0);
							}}
							placeholder="Tìm mã, ghi chú, người nhận…"
							debounceMs={300}
						/>
					</Box>
				</Box>

				<DataTable
					items={items}
					rowKey={(e) => e.id}
					loading={loading}
					columns={[
						{
							key: 'date',
							header: 'Ngày',
							render: (e) => (
								<Text fontSize="sm" color="gray.500" whiteSpace="nowrap">
									{formatDate(e.expenseDate)}
								</Text>
							),
						},
						{
							key: 'code',
							header: 'Mã',
							render: (e) => (
								<Text fontSize="sm" fontWeight={600}>
									{e.expenseCode}
								</Text>
							),
						},
						{ key: 'category', header: 'Danh mục', render: (e) => <Text fontSize="sm">{e.categoryName}</Text> },
						{
							key: 'payee',
							header: 'Người nhận',
							render: (e) => (
								<Text fontSize="sm" color="gray.500">
									{e.payee || '—'}
								</Text>
							),
						},
						{ key: 'method', header: 'Phương thức', render: (e) => <Text fontSize="sm">{getPaymentMethodLabel(e.paymentMethod)}</Text> },
						{
							key: 'amount',
							header: 'Số tiền',
							isNumeric: true,
							render: (e) => (
								<Text fontSize="sm" fontWeight={700} className="tabular-nums">
									{formatCurrency(e.amount)}
								</Text>
							),
						},
						{
							key: 'status',
							header: 'Trạng thái',
							render: (e) => (
								<Badge colorScheme={e.status === 'active' ? 'green' : 'red'}>{e.status === 'active' ? 'Hiệu lực' : 'Đã hủy'}</Badge>
							),
						},
						{
							key: 'actions',
							header: 'Thao tác',
							isNumeric: true,
							isActions: true,
							render: (e) => (
								<Flex justify="flex-end" gap={1}>
									{e.status === 'active' && (
										<>
											<ProtectedButton permission={Permissions.Finance_Expense_Update}>
												<IconButton
													aria-label="Sửa"
													title="Sửa"
													icon={<FiEdit2 />}
													size="sm"
													variant="ghost"
													colorScheme="blue"
													onClick={() => openEdit(e)}
												/>
											</ProtectedButton>
											<ProtectedButton permission={Permissions.Finance_Expense_Cancel}>
												<IconButton
													aria-label="Hủy khoản chi"
													title="Hủy khoản chi"
													icon={<FiXCircle />}
													size="sm"
													variant="ghost"
													colorScheme="red"
													onClick={() => {
														setCancelTarget(e);
														onCancelOpen();
													}}
												/>
											</ProtectedButton>
										</>
									)}
								</Flex>
							),
						},
					]}
					renderMobileCard={(e) => (
						<Box opacity={e.status === 'cancelled' ? 0.5 : 1} title={e.cancelReason ?? undefined}>
							<Flex justify="space-between" align="flex-start">
								<Box minW={0}>
									<Text fontSize="sm" fontWeight={700} noOfLines={1}>
										{e.categoryName} — {formatCurrency(e.amount)}
									</Text>
									<Text fontSize="xs" color="gray.400">
										{formatDate(e.expenseDate)} · {e.expenseCode} · {getPaymentMethodLabel(e.paymentMethod)}{e.payee ? ` · ${e.payee}` : ''}
										{e.status === 'cancelled' && e.cancelReason ? ` · Lý do hủy: ${e.cancelReason}` : ''}
									</Text>
								</Box>
								<Badge colorScheme={e.status === 'active' ? 'green' : 'red'}>{e.status === 'active' ? 'Hiệu lực' : 'Đã hủy'}</Badge>
							</Flex>
							{e.status === 'active' && (
								<Flex gap={2} mt={2}>
									<ProtectedButton permission={Permissions.Finance_Expense_Update}>
										<Button size="sm" variant="outline" flex={1} leftIcon={<FiEdit2 />} onClick={() => openEdit(e)}>
											Sửa
										</Button>
									</ProtectedButton>
									<ProtectedButton permission={Permissions.Finance_Expense_Cancel}>
										<Button
											size="sm"
											variant="outline"
											colorScheme="red"
											flex={1}
											leftIcon={<FiXCircle />}
											onClick={() => {
												setCancelTarget(e);
												onCancelOpen();
											}}
										>
											Hủy
										</Button>
									</ProtectedButton>
								</Flex>
							)}
						</Box>
					)}
					empty={<EmptyState icon={<FiInbox />} title="Chưa có khoản chi" description="Ghi nhận khoản chi đầu tiên để theo dõi dòng tiền." />}
				/>

				<Pagination
					totalItems={totalItems}
					pageSize={pageSize}
					offset={offset}
					onPageChange={(page) => setOffset((page - 1) * pageSize)}
					onPageSizeChange={(size) => {
						setPageSize(size);
						setOffset(0);
					}}
					isDisabled={loading}
					itemLabel="khoản chi"
				/>
			</Card>

			{/* Form ghi/sửa khoản chi */}
			<Modal isOpen={isFormOpen} onClose={onFormClose} size="md">
				<ModalOverlay />
				<ModalContent>
					<ModalHeader>{editing ? 'Sửa khoản chi' : 'Ghi khoản chi'}</ModalHeader>
					<ModalCloseButton />
					<ModalBody>
						<VStack spacing={3} align="stretch">
							<FormControl isRequired>
								<FormLabel>Số tiền (VND)</FormLabel>
								<Input
									inputMode="numeric"
									placeholder="Nhập khoản chi"
									value={form.amount ? formatPriceInput(form.amount) : ''}
									onChange={(e) =>
										setForm((s) => ({
											...s,
											amount: e.target.value === '' ? '' : String(parsePriceInput(e.target.value)),
										}))
									}
									textAlign="right"
									className="tabular-nums"
								/>
							</FormControl>
							<FormControl isRequired>
								<FormLabel>Danh mục</FormLabel>
								<Select value={form.categoryId} onChange={(e) => setForm((s) => ({ ...s, categoryId: e.target.value }))}>
									<option value="">— Chọn danh mục —</option>
									{categories.filter((c) => c.active).map((c) => (
										<option key={c.id} value={c.id}>
											{c.name}
										</option>
									))}
								</Select>
							</FormControl>
							<FormControl isRequired>
								<FormLabel>Ngày chi</FormLabel>
								<Input type="date" value={form.expenseDate} onChange={(e) => setForm((s) => ({ ...s, expenseDate: e.target.value }))} />
							</FormControl>
							<FormControl>
								<FormLabel>Phương thức chi</FormLabel>
								<Select value={form.paymentMethod} onChange={(e) => setForm((s) => ({ ...s, paymentMethod: e.target.value }))}>
									<option value={PaymentMethod.Cash}>Tiền mặt</option>
									<option value={PaymentMethod.BankTransfer}>Chuyển khoản</option>
									<option value={PaymentMethod.Card}>Thẻ</option>
									<option value={PaymentMethod.Other}>Khác</option>
								</Select>
							</FormControl>
							<FormControl>
								<FormLabel>Người nhận / nhà cung cấp</FormLabel>
								<Input value={form.payee} onChange={(e) => setForm((s) => ({ ...s, payee: e.target.value }))} placeholder="Nhập người nhận / nhà cung cấp" />
							</FormControl>
							<FormControl>
								<FormLabel>Ghi chú</FormLabel>
								<Textarea rows={2} value={form.note} onChange={(e) => setForm((s) => ({ ...s, note: e.target.value }))} placeholder="Nhập ghi chú" />
							</FormControl>
						</VStack>
					</ModalBody>
					<ModalFooter>
						<Button variant="ghost" mr={3} onClick={onFormClose}>
							Hủy
						</Button>
						<Button colorScheme="blue" onClick={submit} isLoading={saving}>
							Lưu
						</Button>
					</ModalFooter>
				</ModalContent>
			</Modal>

			{/* Hủy khoản chi */}
			<ConfirmModal
				isOpen={isCancelOpen}
				type="warning"
				title="Hủy khoản chi"
				bodyText={
					<VStack spacing={3} align="stretch">
						<Text>
							Hủy khoản chi <strong>[{cancelTarget?.expenseCode}]</strong> — {cancelTarget && formatCurrency(cancelTarget.amount)}. Giao dịch được giữ lại
							lịch sử, không xóa.
						</Text>
						<FormControl isRequired>
							<FormLabel>Lý do hủy</FormLabel>
							<Input value={cancelReason} onChange={(e) => setCancelReason(e.target.value)} placeholder="Nhập lý do hủy" />
						</FormControl>
					</VStack>
				}
				confirmText="Hủy khoản chi"
				onConfirm={submitCancel}
				onClose={onCancelClose}
			/>
		</Box>
	);
};

export default Expenses;
