import {
	Badge,
	Box,
	Button,
	ButtonGroup,
	Card,
	Checkbox,
	Drawer,
	DrawerBody,
	DrawerCloseButton,
	DrawerContent,
	DrawerFooter,
	DrawerHeader,
	DrawerOverlay,
	Flex,
	FormControl,
	FormHelperText,
	FormLabel,
	HStack,
	IconButton,
	Input,
	Select,
	Spinner,
	Tab,
	TabList,
	Tabs,
	Text,
	Textarea,
	useDisclosure,
	VStack,
} from '@chakra-ui/react';
import React, { useEffect, useMemo, useRef, useState } from 'react';
import { FiFileText, FiInbox, FiPlus, FiTrash2, FiTruck } from 'react-icons/fi';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { exportOrdersToExcel } from '../../api/export';
import type { ApplicableOfferDto, OrderDto } from '../../api/orders';
import { deleteOrder, getApplicableOffers, getOrderById, getOrders, updateOrderItem } from '../../api/orders';
import { createPayment } from '../../api/payments';
import DateRangePicker from '../../components/DateRangePicker';
import SearchInput from '../../components/SearchInput';
import DataTable from '../../components/ui/DataTable';
import EmptyState from '../../components/ui/EmptyState';
import OrderStatusBadge from '../../components/ui/OrderStatusBadge';
import PageHeader from '../../components/ui/PageHeader';
import Pagination from '../../components/ui/Pagination';
import {
	OrderStatus,
	OrderStatusLabels,
	type OrderStatusType,
} from '../../constants/orderStatus';
import { paymentMethodOptions } from '../../constants/paymentMethod';
import { useToast } from '../../hooks/useToast';
import { formatPriceInput, parsePriceInput } from '../../utils/currencyFormat';
import { computePayable, offerKey } from '../../utils/paymentOffers';

const formatCurrency = (amount: number) =>
	new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(amount);

const formatDate = (dateString: string) =>
	new Date(dateString).toLocaleDateString('vi-VN', {
		year: 'numeric',
		month: '2-digit',
		day: '2-digit',
		hour: '2-digit',
		minute: '2-digit',
	});

/** The order can no longer be deleted once it has been fully paid. */
const isOrderPaid = (order: OrderDto) =>
	order.paymentStatus === 'Paid' ||
	order.paymentStatus === 'Đã thanh toán' ||
	order.paymentStatus?.toLowerCase() === 'paid' ||
	(order.remainingAmount <= 0 && order.totalAmount > 0);

/** Nhãn + màu badge trạng thái thanh toán (dữ liệu cũ "Paid"/"Đã thanh toán" vẫn đọc được). */
const paymentStatusBadge = (order: OrderDto): { label: string; scheme: string } => {
	const s = (order.paymentStatus ?? '').toLowerCase();
	if (s === 'paid' || order.paymentStatus === 'Đã thanh toán') return { label: 'Đã thanh toán', scheme: 'green' };
	if (s === 'partially_paid' || order.paymentStatus === 'Thanh toán một phần')
		return { label: 'Thanh toán một phần', scheme: 'orange' };
	return { label: 'Chưa thanh toán', scheme: 'gray' };
};

const OrdersList: React.FC = () => {
	const [searchParams] = useSearchParams();
	const [items, setItems] = useState<OrderDto[]>([]);
	const [totalItems, setTotalItems] = useState(0);
	const [offset, setOffset] = useState(0);
	const [pageSize, setPageSize] = useState(10);
	// ?search= từ tìm kiếm toàn cục (Trang chủ) — đọc lúc mount
	const [searchKeyword, setSearchKeyword] = useState<string>(() => searchParams.get('search') ?? '');
	// Deep-linkable status filter (e.g. dashboard "đơn quá hạn" → ?status=Completed)
	const [statusFilter, setStatusFilter] = useState<string>(() => searchParams.get('status') ?? '');
	const [dateFrom, setDateFrom] = useState<string>(() => new Date().toISOString().split('T')[0]);
	const [dateTo, setDateTo] = useState<string>(() => new Date().toISOString().split('T')[0]);
	const [loading, setLoading] = useState(false);
	const [selectedOrder, setSelectedOrder] = useState<OrderDto | null>(null);
	const [creatingPayment, setCreatingPayment] = useState(false);
	const [paymentForm, setPaymentForm] = useState({
		amount: '',
		paymentMethod: 'Cash',
		paymentDate: new Date().toISOString().split('T')[0],
		note: '',
	});
	const [offers, setOffers] = useState<ApplicableOfferDto[]>([]);
	const [selectedOfferKeys, setSelectedOfferKeys] = useState<string[]>([]);
	const [loadingOffers, setLoadingOffers] = useState(false);
	const offersRequestId = useRef(0);
	// Cân nhanh: draft số kg cho các dòng theo kg chưa cân, lưu theo orderItemId
	const [weighDrafts, setWeighDrafts] = useState<Record<string, string>>({});
	const [savingWeights, setSavingWeights] = useState(false);
	const { isOpen, onOpen, onClose } = useDisclosure();
	const toast = useToast();
	const navigate = useNavigate();

	const load = async () => {
		setLoading(true);
		try {
			const res = await getOrders({
				limit: pageSize,
				offset,
				search: searchKeyword || undefined,
				status: statusFilter || undefined,
				dateFrom: dateFrom || undefined,
				dateTo: dateTo || undefined,
			});
			setItems(res.items ?? []);
			setTotalItems(res.totalItems ?? 0);
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			setLoading(false);
		}
	};

	useEffect(() => {
		void load();
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [offset, pageSize, statusFilter, dateFrom, dateTo, searchKeyword]);

	const statusTabIndex = useMemo(
		() => (statusFilter ? Object.values(OrderStatus).indexOf(statusFilter as OrderStatusType) + 1 : 0),
		[statusFilter]
	);

	const handleOpenPaymentDrawer = async (order: OrderDto) => {
		setSelectedOrder(order);
		setSelectedOfferKeys([]);
		setOffers([]);
		setWeighDrafts({});
		setPaymentForm({
			amount: order.remainingAmount > 0 ? order.remainingAmount.toString() : '',
			paymentMethod: 'Cash',
			paymentDate: new Date().toISOString().split('T')[0],
			note: '',
		});
		onOpen();
		// Danh sách đơn không trả orderItems — fetch đầy đủ để hiện phần cân nhanh
		try {
			const full = await getOrderById(order.id);
			if (full) setSelectedOrder(full);
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		}
		// Bỏ kết quả của lần tải trước nếu người dùng mở đơn khác trước khi request xong.
		const requestId = ++offersRequestId.current;
		setLoadingOffers(true);
		try {
			const loaded = await getApplicableOffers(order.id);
			if (offersRequestId.current === requestId) setOffers(loaded);
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			if (offersRequestId.current === requestId) setLoadingOffers(false);
		}
	};

	const selectedOffers = offers.filter((o) => selectedOfferKeys.includes(offerKey(o)));
	const payableAfterOffers = selectedOrder ? computePayable(selectedOrder.remainingAmount, selectedOffers) : 0;
	const selectedDiscount =
		selectedOrder && selectedOffers.length > 0 ? selectedOrder.remainingAmount - payableAfterOffers : 0;

	const toggleOffer = (offer: ApplicableOfferDto) => {
		if (!selectedOrder) return;
		const key = offerKey(offer);
		const nextKeys = selectedOfferKeys.includes(key)
			? selectedOfferKeys.filter((k) => k !== key)
			: [...selectedOfferKeys, key];
		setSelectedOfferKeys(nextKeys);
		// Đồng bộ ô số tiền theo số còn lại sau ưu đãi (nhân viên vẫn sửa được sau đó).
		const nextPayable = computePayable(selectedOrder.remainingAmount, offers.filter((o) => nextKeys.includes(offerKey(o))));
		setPaymentForm((prev) => ({ ...prev, amount: nextPayable > 0 ? nextPayable.toString() : '' }));
	};

	// Dòng theo kg chưa cân — cho nhập kg ngay trong drawer rồi cập nhật trước khi thu tiền
	const unweighedItems = useMemo(
		() => (selectedOrder?.orderItems ?? []).filter((i) => i.isWeightBased && !(i.weightInKg && i.weightInKg > 0)),
		[selectedOrder]
	);
	const pendingWeighCount = unweighedItems.filter((i) => !(parseFloat(weighDrafts[i.id]) > 0)).length;

	// Lưu cân cho các dòng chưa cân: updateOrderItem (BE tự tính lại tổng đơn), sau đó nạp lại đơn + ưu đãi
	const handleSaveWeights = async () => {
		if (!selectedOrder || pendingWeighCount > 0) return;
		setSavingWeights(true);
		try {
			for (const item of unweighedItems) {
				const kg = parseFloat(weighDrafts[item.id]);
				await updateOrderItem(item.id, {
					orderItemId: item.id,
					quantity: item.quantity,
					unitPrice: item.unitPrice,
					totalPrice: Math.round(kg * item.unitPrice * 100) / 100,
					weightInKg: kg,
				});
			}
			toast({ status: 'success', title: 'Đã cập nhật cân, tiếp tục thanh toán' });
			setWeighDrafts({});
			const full = await getOrderById(selectedOrder.id);
			if (full) {
				setSelectedOrder(full);
				setPaymentForm((prev) => ({ ...prev, amount: full.remainingAmount > 0 ? full.remainingAmount.toString() : '' }));
			}
			const requestId = ++offersRequestId.current;
			setLoadingOffers(true);
			try {
				const loaded = await getApplicableOffers(selectedOrder.id);
				if (offersRequestId.current === requestId) setOffers(loaded);
			} catch (err: any) {
				// Toast error đã được xử lý tự động bởi http wrapper
			} finally {
				if (offersRequestId.current === requestId) setLoadingOffers(false);
			}
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			setSavingWeights(false);
		}
	};

	const handleCreatePayment = async (markDelivered = false) => {
		if (!selectedOrder) return;

		if (payableAfterOffers <= 0 && selectedOffers.length === 0) {
			toast({ status: 'error', title: 'Đơn hàng đã được thanh toán đủ', duration: 2500, isClosable: true });
			return;
		}

		const amountValue = payableAfterOffers <= 0 ? 0 : paymentForm.amount ? parsePriceInput(paymentForm.amount) : 0;

		if (payableAfterOffers > 0) {
			if (!paymentForm.amount || amountValue <= 0) {
				toast({ status: 'error', title: 'Vui lòng nhập số tiền hợp lệ', duration: 2000, isClosable: true });
				return;
			}
			if (amountValue > payableAfterOffers) {
				toast({
					status: 'error',
					title: `Số tiền không được vượt quá số còn lại (${formatCurrency(payableAfterOffers)})`,
					duration: 3000,
					isClosable: true,
				});
				return;
			}
		}

		setCreatingPayment(true);
		try {
			// Gửi thời gian hiện tại theo giờ Việt Nam (UTC+7) với đầy đủ giờ phút giây
			const now = new Date();
			const pad = (n: number, len = 2) => String(n).padStart(len, '0');
			const paymentDateTime = `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}T${pad(
				now.getHours()
			)}:${pad(now.getMinutes())}:${pad(now.getSeconds())}.${pad(now.getMilliseconds(), 3)}+07:00`;
			const res = await createPayment({
				orderId: selectedOrder.id,
				amount: amountValue,
				paymentMethod: paymentForm.paymentMethod,
				paymentDate: paymentDateTime,
				note: paymentForm.note || null,
				customerRewardIds: selectedOffers.filter((o) => o.kind === 'reward').map((o) => o.id),
				promotionIds: selectedOffers.filter((o) => o.kind === 'promotion').map((o) => o.id),
				markDelivered,
			});
			toast({
				status: 'success',
				title: res?.id ? 'Thanh toán thành công' : 'Đã áp dụng ưu đãi',
				description: markDelivered
					? 'Đã thanh toán và giao hàng cho khách'
					: res?.id
						? 'Đơn hàng đã được cập nhật trạng thái'
						: 'Ưu đãi đã phủ hết số tiền phải trả',
				duration: 3000,
				isClosable: true,
			});
			onClose();
			setPaymentForm({
				amount: '',
				paymentMethod: 'Cash',
				paymentDate: new Date().toISOString().split('T')[0],
				note: '',
			});
			setSelectedOfferKeys([]);
			setOffers([]);
			setSelectedOrder(null);
			await load();
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			setCreatingPayment(false);
		}
	};

	const handleExportExcel = async () => {
		try {
			await exportOrdersToExcel({
				limit: pageSize,
				offset,
				search: searchKeyword || undefined,
				status: statusFilter || undefined,
				dateFrom: dateFrom || undefined,
				dateTo: dateTo || undefined,
			});
			toast({
				status: 'success',
				title: 'Xuất Excel thành công',
				duration: 2000,
				isClosable: true,
			});
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		}
	};

	const handleDelete = async (order: OrderDto) => {
		try {
			await deleteOrder(order.id);
			toast({ status: 'success', title: 'Đã xóa đơn hàng' });
			void load();
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		}
	};

	return (
		<Box w="100%" display="flex" flexDirection="column">
			<PageHeader
				title="Đơn hàng"
				description="Tra cứu, thanh toán và theo dõi trạng thái đơn"
				actions={
					<>
						<Button
							leftIcon={<FiFileText />}
							variant="outline"
							colorScheme="green"
							onClick={handleExportExcel}
						>
							Xuất Excel
						</Button>
						<Button leftIcon={<FiPlus />} colorScheme="blue" onClick={() => navigate('/app/orders/new')}>
							Tạo đơn hàng
						</Button>
					</>
				}
			/>

			<Card overflow="hidden" display="flex" flexDirection="column" flex={{ md: '1' }} minH="0">
				{/* Filter bar */}
				<Box px={{ base: 4, md: 5 }} pt={4} pb={2}>
					<Tabs
						index={statusTabIndex}
						onChange={(index) => {
							setStatusFilter(index === 0 ? '' : Object.values(OrderStatus)[index - 1]);
							setOffset(0);
						}}
						variant="unstyled"
					>
						<TabList gap={1} overflowX="auto" className="no-scrollbar" borderBottom="1px solid" borderColor="gray.200">
							<Tab
								fontSize="sm"
								borderRadius="md"
								_hover={{ bg: 'gray.100' }}
								_selected={{ color: 'blue.700', bg: 'blue.50', fontWeight: 600 }}
								color="gray.600"
								whiteSpace="nowrap"
							>
								Tất cả
							</Tab>
							{Object.values(OrderStatus).map((status) => (
								<Tab
									key={status}
									fontSize="sm"
									borderRadius="md"
									_hover={{ bg: 'gray.100' }}
									_selected={{ color: 'blue.700', bg: 'blue.50', fontWeight: 600 }}
									color="gray.600"
									whiteSpace="nowrap"
								>
									{OrderStatusLabels[status]}
								</Tab>
							))}
						</TabList>
					</Tabs>
				</Box>

				<Box
					px={{ base: 4, md: 5 }}
					py={3}
					display="flex"
					gap={3}
					flexWrap="wrap"
					alignItems={{ base: 'stretch', md: 'flex-end' }}
					borderBottom="1px solid"
					borderColor="gray.200"
				>
					<Box flex={{ base: '1 1 100%', md: '1 1 240px' }} maxW={{ md: '420px' }}>
						<FormLabel fontSize="sm" color="gray.600" mb={2}>
							Tìm kiếm (tên khách hàng, mã đơn)
						</FormLabel>
						<SearchInput
							value={searchKeyword}
							onChange={(value) => {
								setSearchKeyword(value);
								setOffset(0);
							}}
							placeholder="Nhập tên khách hàng hoặc mã đơn…"
							debounceMs={300}
						/>
					</Box>
					<Box>
						<DateRangePicker
							dateFrom={dateFrom}
							dateTo={dateTo}
							onDateFromChange={(date) => {
								setDateFrom(date);
								setOffset(0);
							}}
							onDateToChange={(date) => {
								setDateTo(date);
								setOffset(0);
							}}
							labelFrom="Từ ngày"
							labelTo="Đến ngày"
							w="270px"
						/>
					</Box>
				</Box>

				<DataTable
					items={items}
					rowKey={(o) => o.id}
					loading={loading}
					onRowClick={(o) => navigate(`/app/orders/${o.id}`)}
					columns={[
						{
							key: 'code',
							header: 'Mã đơn',
							render: (o) => (
								<Button
									variant="link"
									colorScheme="blue"
									fontWeight={600}
									fontSize="sm"
									onClick={(e) => {
										e.stopPropagation();
										navigate(`/app/orders/${o.id}`);
									}}
								>
									{o.code}
								</Button>
							),
						},
						{
							key: 'customer',
							header: 'Khách hàng',
							render: (o) => (
								<Box fontSize="sm">{o.partnerName}</Box>
							),
						},
						{
							key: 'phone',
							header: 'SĐT',
							render: (o) => (
								<Box fontSize="sm" color="gray.600">
									{o.partnerPhone || '—'}
								</Box>
							),
						},
						{
							key: 'total',
							header: 'Tổng tiền',
							isNumeric: true,
							render: (o) => (
								<Text fontWeight={600} fontSize="sm" className="tabular-nums">
									{formatCurrency(o.totalAmount)}
								</Text>
							),
						},
						{
							key: 'paid',
							header: 'Đã trả',
							isNumeric: true,
							render: (o) => (
								<Box fontSize="sm" color="gray.600" className="tabular-nums">
									{formatCurrency(o.paidAmount)}
								</Box>
							),
						},
						{
							key: 'remaining',
							header: 'Còn lại',
							isNumeric: true,
							render: (o) => (
								<Box
									fontWeight={600}
									fontSize="sm"
									className="tabular-nums"
									color={o.remainingAmount > 0 ? 'red.600' : 'green.600'}
								>
									{formatCurrency(o.remainingAmount)}
								</Box>
							),
						},
						{
							key: 'status',
							header: 'Trạng thái',
							render: (o) => <OrderStatusBadge status={o.status} />,
						},
						{
							key: 'payment',
							header: 'Thanh toán',
							render: (o) => (
								<Badge colorScheme={paymentStatusBadge(o).scheme} fontSize="xs">
									{paymentStatusBadge(o).label}
								</Badge>
							),
						},
						{
							key: 'created',
							header: 'Ngày tạo',
							render: (o) => (
								<Box fontSize="sm" color="gray.600" whiteSpace="nowrap">
									{formatDate(o.dateCreated)}
								</Box>
							),
						},
						{
							key: 'actions',
							header: 'Thao tác',
							isActions: true,
							render: (o) => (
								<ButtonGroup size="sm" variant="ghost" spacing={1}>
									<IconButton
										aria-label="Xem đơn hàng"
										title="Xem đơn hàng"
										icon={<FiFileText />}
										colorScheme="blue"
										variant="ghost"
										size="sm"
										onClick={() => navigate(`/app/orders/${o.id}`)}
									/>
									{(o.remainingAmount > 0 || (o.unweighedItemCount ?? 0) > 0) && (
										<Button
											colorScheme="green"
											variant="ghost"
											size="sm"
											onClick={() => handleOpenPaymentDrawer(o)}
										>
											Thanh toán
										</Button>
									)}
									<IconButton
										aria-label="Xóa đơn hàng"
										title={isOrderPaid(o) ? 'Không thể xóa đơn hàng đã thanh toán' : 'Xóa đơn hàng'}
										icon={<FiTrash2 />}
										colorScheme="red"
										variant="ghost"
										size="sm"
										isDisabled={isOrderPaid(o)}
										onClick={() => handleDelete(o)}
									/>
								</ButtonGroup>
							),
						},
					]}
					renderMobileCard={(o) => (
						<>
							<Flex justify="space-between" align="center" mb={1}>
								<Text fontSize="sm" fontWeight={700} color="gray.900">
									{o.code}
								</Text>
								<OrderStatusBadge status={o.status} />
							</Flex>
							<Text fontSize="sm" color="gray.700" mb={0.5}>
								{o.partnerName}
							</Text>
							<Text fontSize="xs" color="gray.400">
								{formatDate(o.dateCreated)}
							</Text>
							<Flex justify="space-between" align="baseline" mt={2} gap={3}>
								<Text fontSize="sm" fontWeight={600} color="gray.900" className="tabular-nums">
									{formatCurrency(o.totalAmount)}
								</Text>
								<Text fontSize="xs" className="tabular-nums" color={(o.remainingAmount > 0 || (o.unweighedItemCount ?? 0) > 0) ? 'red.600' : 'green.600'} fontWeight={600}>
									{(o.unweighedItemCount ?? 0) > 0 ? 'Chưa cân' : o.remainingAmount > 0 ? `Còn ${formatCurrency(o.remainingAmount)}` : 'Đã trả đủ'}
								</Text>
							</Flex>
							{(o.remainingAmount > 0 || (o.unweighedItemCount ?? 0) > 0) && (
								<Button
									mt={2}
									size="sm"
									colorScheme="blue"
									variant="outline"
									w="100%"
									onClick={(e) => {
										e.stopPropagation();
										handleOpenPaymentDrawer(o);
									}}
								>
									Thanh toán nhanh
								</Button>
							)}
						</>
					)}
					empty={
						<EmptyState
							icon={<FiInbox />}
							title="Chưa có đơn hàng nào"
							description={
								statusFilter || searchKeyword
									? 'Không tìm thấy đơn phù hợp. Thử bỏ bớt điều kiện lọc.'
									: 'Bắt đầu bằng cách tạo đơn hàng mới.'
							}
							action={
								<Button leftIcon={<FiPlus />} colorScheme="blue" size="sm" onClick={() => navigate('/app/orders/new')}>
									Tạo đơn hàng
								</Button>
							}
						/>
					}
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
					itemLabel="đơn hàng"
				/>
			</Card>

			{/* Drawer Thanh toán nhanh */}
			<Drawer isOpen={isOpen} placement="right" onClose={onClose} size="md">
				<DrawerOverlay bg="blackAlpha.300" backdropFilter="blur(4px)" />
				<DrawerContent>
					<DrawerCloseButton />
					<DrawerHeader borderBottomWidth="1px">
						<Text fontSize="lg" fontWeight={700} color="gray.900">
							Thanh toán nhanh
						</Text>
						{selectedOrder && (
							<Text fontSize="sm" color="gray.500" mt={1}>
								Đơn hàng <strong>{selectedOrder.code}</strong> · {selectedOrder.partnerName}
							</Text>
						)}
					</DrawerHeader>

					<DrawerBody p={6}>
						{selectedOrder && (
							<VStack spacing={6} align="stretch">
								<Box p={4} bg="gray.50" borderRadius="md" border="1px solid" borderColor="gray.200">
									<VStack align="stretch" spacing={2}>
										<Flex justify="space-between">
											<Text fontSize="sm" color="gray.500">
												Tổng tiền:
											</Text>
											<Text fontSize="sm" fontWeight={600} className="tabular-nums">
												{formatCurrency(selectedOrder.totalAmount)}
											</Text>
										</Flex>
										<Flex justify="space-between">
											<Text fontSize="sm" color="gray.500">
												Đã thanh toán:
											</Text>
											<Text fontSize="sm" fontWeight={600} color="green.600" className="tabular-nums">
												{formatCurrency(selectedOrder.paidAmount)}
											</Text>
										</Flex>
										{selectedDiscount > 0 && (
											<Flex justify="space-between">
												<Text fontSize="sm" color="gray.500">
													Ưu đãi áp dụng:
												</Text>
												<Text fontSize="sm" fontWeight={600} color="purple.600" className="tabular-nums">
													-{formatCurrency(selectedDiscount)}
												</Text>
											</Flex>
										)}
										<Flex justify="space-between" pt={2} borderTop="1px solid" borderColor="gray.300">
											<Text fontSize="sm" fontWeight={700} color="gray.700">
												Còn lại:
											</Text>
											<Text fontSize="sm" fontWeight={700} color={payableAfterOffers > 0 ? 'red.600' : 'green.600'} className="tabular-nums">
												{formatCurrency(payableAfterOffers)}
											</Text>
										</Flex>
									</VStack>
								</Box>

								{/* Dòng theo kg chưa cân — nhập kg ngay để tính tiền rồi thanh toán luôn */}
								{unweighedItems.length > 0 && (
									<Box p={4} bg="orange.50" borderRadius="md" border="1px solid" borderColor="orange.200">
									<Text fontSize="sm" fontWeight={600} color="orange.700">
										{unweighedItems.length} dịch vụ chưa cân — nhập kg để thanh toán luôn
									</Text>
									<VStack align="stretch" spacing={2} mt={3}>
										{unweighedItems.map((item) => {
											const kg = parseFloat(weighDrafts[item.id]);
											const lineTotal = kg > 0 ? kg * item.unitPrice : 0;
											return (
												<Flex key={item.id} align="center" gap={2}>
													<Text fontSize="sm" color="gray.700" flex="1" minW={0} noOfLines={1} title={item.serviceName}>
														{item.serviceName}
													</Text>
													<Input
														type="number"
														size="sm"
														w="90px"
														min={0}
														step={0.1}
														placeholder="Nhập kg"
														value={weighDrafts[item.id] ?? ''}
														onChange={(e) =>
															setWeighDrafts((prev) => ({ ...prev, [item.id]: e.target.value }))
														}
														_focus={{ boxShadow: 'none', outline: 'none', borderColor: 'orange.400' }}
													/>
													<Text fontSize="sm" fontWeight={600} color="gray.700" w="120px" textAlign="right" className="tabular-nums">
														{lineTotal > 0 ? formatCurrency(lineTotal) : '—'}
													</Text>
												</Flex>
											);
										})}
										<Button
											size="sm"
											colorScheme="orange"
											isLoading={savingWeights}
											isDisabled={pendingWeighCount > 0}
											onClick={handleSaveWeights}
											_focus={{ boxShadow: 'none', outline: 'none' }}
										>
											Cập nhật cân &amp; tính lại tiền
										</Button>
										{pendingWeighCount > 0 && (
											<Text fontSize="xs" color="orange.500">
												Nhập kg cho cả {unweighedItems.length} dịch vụ rồi bấm cập nhật.
											</Text>
										)}
									</VStack>
									</Box>
								)}

								{/* Ưu đãi khách đang đáp ứng được — tick để áp khi thu tiền */}
								<Box>
									<Text fontSize="sm" fontWeight={600} color="gray.700" mb={2}>
										Ưu đãi khả dụng
									</Text>
									{loadingOffers ? (
										<Flex align="center" gap={2} color="gray.500" fontSize="sm">
											<Spinner size="xs" />
											<Text>Đang tải ưu đãi…</Text>
										</Flex>
									) : offers.length === 0 ? (
										<Text fontSize="sm" color="gray.500">
											Khách hàng hiện không đáp ứng ưu đãi nào.
										</Text>
									) : (
										<VStack align="stretch" spacing={2}>
											{offers.map((offer) => {
												const key = offerKey(offer);
												const isSelected = selectedOfferKeys.includes(key);
												const notApplicable = offer.applicable === false;
												return (
													<Box
														key={key}
														border="1px solid"
														borderColor={isSelected ? 'blue.400' : 'gray.200'}
														bg={isSelected ? 'blue.50' : 'white'}
														borderRadius="md"
														px={3}
														py={2}
														opacity={notApplicable ? 0.6 : 1}
													>
														<Checkbox
															isChecked={isSelected}
															onChange={() => toggleOffer(offer)}
															alignItems="flex-start"
															w="full"
															isDisabled={notApplicable}
														>
															<Flex justify="space-between" align="center" gap={2} w="full">
																<Box>
																	<Text fontSize="sm" fontWeight={600} color="gray.800">
																		{offer.kind === 'reward' ? 'Voucher' : 'Khuyến mãi'} · {offer.name}
																		{offer.code ? ` (${offer.code})` : ''}
																	</Text>
																	<Text fontSize="xs" color={notApplicable ? 'orange.600' : 'gray.500'}>
																		{notApplicable ? `Không áp dụng được: ${offer.notApplicableReason ?? ''}` : offer.description}
																		{offer.expiresAt ? ` · HSD ${new Date(offer.expiresAt).toLocaleDateString('vi-VN')}` : ''}
																	</Text>
																</Box>
																<Text fontSize="sm" fontWeight={700} color="purple.600" className="tabular-nums" whiteSpace="nowrap">
																	-{formatCurrency(offer.discountAmount)}
																</Text>
															</Flex>
														</Checkbox>
													</Box>
												);
											})}
										</VStack>
									)}
								</Box>

								<VStack spacing={5} align="stretch">
									<FormControl isRequired isDisabled={payableAfterOffers <= 0}>
										<FormLabel>Số tiền thanh toán</FormLabel>
										<Input
											type="text"
											inputMode="numeric"
											value={paymentForm.amount ? formatPriceInput(paymentForm.amount) : ''}
											onChange={(e) => {
												const value = e.target.value;
												const numValue = parsePriceInput(value);
												setPaymentForm({
													...paymentForm,
													amount: value === '' ? '' : numValue.toString(),
												});
											}}
											placeholder="Nhập số tiền thanh toán"
											size="lg"
											textAlign="right"
											className="tabular-nums"
										/>
										<FormHelperText>
											{payableAfterOffers > 0
												? `Tối đa: ${formatCurrency(payableAfterOffers)}`
												: 'Ưu đãi đã phủ hết số tiền phải trả — không cần thu tiền'}
										</FormHelperText>
									</FormControl>

									<FormControl isRequired>
										<FormLabel>Phương thức thanh toán</FormLabel>
										<Select
											value={paymentForm.paymentMethod}
											onChange={(e) => setPaymentForm({ ...paymentForm, paymentMethod: e.target.value })}
											size="lg"
										>
											{paymentMethodOptions.map((method) => (
												<option key={method.value} value={method.value}>
													{method.label}
												</option>
											))}
										</Select>
									</FormControl>

									<FormControl isRequired>
										<FormLabel>Ngày thanh toán</FormLabel>
										<Input type="date" value={paymentForm.paymentDate} isDisabled size="lg" bg="gray.100" cursor="not-allowed" />
										<FormHelperText>Thời gian thanh toán: {new Date().toLocaleString('vi-VN')}</FormHelperText>
									</FormControl>

									<FormControl>
										<FormLabel>Ghi chú</FormLabel>
										<Textarea
											value={paymentForm.note}
											onChange={(e) => setPaymentForm({ ...paymentForm, note: e.target.value })}
											placeholder="Nhập ghi chú"
											size="lg"
											rows={3}
										/>
									</FormControl>
								</VStack>
							</VStack>
						)}
					</DrawerBody>

					<DrawerFooter borderTopWidth="1px" bg="gray.50">
						<ButtonGroup spacing={3} w="full" justifyContent="space-between">
							<Button variant="outline" onClick={onClose} flex={1}>
								Hủy
							</Button>
							<HStack spacing={3}>
							<Button
								colorScheme="blue"
								onClick={() => handleCreatePayment()}
								isLoading={creatingPayment}
								loadingText="Đang xử lý…"
								flex={1}
							>
								Thanh toán
							</Button>
							<Button
								colorScheme="green"
								leftIcon={<FiTruck />}
								iconSpacing={{ base: 0, md: 2 }}
								aria-label="Thanh toán và giao"
								onClick={() => handleCreatePayment(true)}
								isLoading={creatingPayment}
								loadingText="Đang xử lý…"
							>
								<Text as="span" display={{ base: 'none', md: 'inline' }}>
									Thanh toán và giao
								</Text>
							</Button>
							</HStack>
						</ButtonGroup>
					</DrawerFooter>
				</DrawerContent>
			</Drawer>
		</Box>
	);
};

export default OrdersList;
