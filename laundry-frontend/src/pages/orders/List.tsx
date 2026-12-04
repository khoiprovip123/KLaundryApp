import React, { useEffect, useMemo, useState } from 'react';
import {
	Box,
	Button,
	ButtonGroup,
	Card,
	Drawer,
	DrawerBody,
	DrawerCloseButton,
	DrawerContent,
	DrawerFooter,
	DrawerHeader,
	DrawerOverlay,
	Flex,
	Badge,
	FormControl,
	FormHelperText,
	FormLabel,
	IconButton,
	Input,
	Select,
	Tab,
	TabList,
	Tabs,
	Table,
	TableContainer,
	Tbody,
	Td,
	Text,
	Textarea,
	Th,
	Thead,
	Tr,
	useDisclosure,
	VStack,
} from '@chakra-ui/react';
import { AddIcon } from '@chakra-ui/icons';
import { FiFileText, FiInbox, FiTrash2 } from 'react-icons/fi';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { getOrders, deleteOrder } from '../../api/orders';
import type { OrderDto } from '../../api/orders';
import {
	OrderStatus,
	OrderStatusLabels,
	type OrderStatusType,
} from '../../constants/orderStatus';
import { createPayment } from '../../api/payments';
import { exportOrdersToExcel } from '../../api/export';
import SearchInput from '../../components/SearchInput';
import DateRangePicker from '../../components/DateRangePicker';
import PageHeader from '../../components/ui/PageHeader';
import Pagination from '../../components/ui/Pagination';
import EmptyState from '../../components/ui/EmptyState';
import OrderStatusBadge from '../../components/ui/OrderStatusBadge';
import { useToast } from '../../hooks/useToast';
import { formatPriceInput, parsePriceInput } from '../../utils/currencyFormat';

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
	const [searchKeyword, setSearchKeyword] = useState<string>('');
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

	const handleOpenPaymentDrawer = (order: OrderDto) => {
		setSelectedOrder(order);
		setPaymentForm({
			amount: order.remainingAmount > 0 ? order.remainingAmount.toString() : '',
			paymentMethod: 'Cash',
			paymentDate: new Date().toISOString().split('T')[0],
			note: '',
		});
		onOpen();
	};

	const handleCreatePayment = async () => {
		const amountValue = paymentForm.amount ? parsePriceInput(paymentForm.amount) : 0;
		if (!selectedOrder || !paymentForm.amount || amountValue <= 0) {
			toast({
				status: 'error',
				title: 'Vui lòng nhập số tiền hợp lệ',
				duration: 2000,
				isClosable: true,
			});
			return;
		}

		if (amountValue > selectedOrder.remainingAmount) {
			toast({
				status: 'error',
				title: `Số tiền không được vượt quá số tiền còn lại (${formatCurrency(selectedOrder.remainingAmount)})`,
				duration: 3000,
				isClosable: true,
			});
			return;
		}

		setCreatingPayment(true);
		try {
			// Gửi thời gian hiện tại theo giờ Việt Nam (UTC+7) với đầy đủ giờ phút giây
			const now = new Date();
			const pad = (n: number, len = 2) => String(n).padStart(len, '0');
			const paymentDateTime = `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}T${pad(
				now.getHours()
			)}:${pad(now.getMinutes())}:${pad(now.getSeconds())}.${pad(now.getMilliseconds(), 3)}+07:00`;
			await createPayment({
				orderId: selectedOrder.id,
				amount: amountValue,
				paymentMethod: paymentForm.paymentMethod,
				paymentDate: paymentDateTime,
				note: paymentForm.note || null,
			});
			toast({
				status: 'success',
				title: 'Thanh toán thành công',
				description: 'Đơn hàng đã được cập nhật trạng thái',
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

	const paymentMethods = [
		{ value: 'Cash', label: 'Tiền mặt' },
		{ value: 'BankTransfer', label: 'Chuyển khoản' },
		{ value: 'Bank', label: 'Chuyển khoản' },
		{ value: 'Card', label: 'Thẻ' },
		{ value: 'Other', label: 'Khác' },
	];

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
						<Button leftIcon={<AddIcon />} colorScheme="blue" onClick={() => navigate('/app/orders/new')}>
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
							size="sm"
							w="240px"
						/>
					</Box>
				</Box>

				{/* Table — laptop and up */}
				<Box flex="1" minH="0" overflowY="auto" display={{ base: 'none', md: 'block' }}>
					<TableContainer>
						<Table size="sm">
							<Thead position="sticky" top={0} zIndex={10}>
								<Tr>
									<Th>Mã đơn</Th>
									<Th>Khách hàng</Th>
									<Th>SĐT</Th>
									<Th isNumeric>Tổng tiền</Th>
									<Th isNumeric>Đã trả</Th>
									<Th isNumeric>Còn lại</Th>
									<Th>Trạng thái</Th>
									<Th>Thanh toán</Th>
									<Th>Ngày tạo</Th>
									<Th>Thao tác</Th>
								</Tr>
							</Thead>
							<Tbody>
								{items.map((order) => (
									<Tr key={order.id} cursor="pointer" onClick={() => navigate(`/app/orders/${order.id}`)}>
										<Td>
											<Button
												variant="link"
												colorScheme="blue"
												fontWeight={600}
												fontSize="sm"
												onClick={(e) => {
													e.stopPropagation();
													navigate(`/app/orders/${order.id}`);
												}}
											>
												{order.code}
											</Button>
										</Td>
										<Td fontSize="sm">{order.partnerName}</Td>
										<Td fontSize="sm" color="gray.600">
											{order.partnerPhone || '—'}
										</Td>
										<Td isNumeric fontWeight={600} fontSize="sm" className="tabular-nums">
											{formatCurrency(order.totalAmount)}
										</Td>
										<Td isNumeric fontSize="sm" color="gray.600" className="tabular-nums">
											{formatCurrency(order.paidAmount)}
										</Td>
										<Td
											isNumeric
											fontWeight={600}
											fontSize="sm"
											className="tabular-nums"
											color={order.remainingAmount > 0 ? 'red.600' : 'green.600'}
										>
											{formatCurrency(order.remainingAmount)}
										</Td>
										<Td>
											<OrderStatusBadge status={order.status} />
										</Td>
										<Td>
											<Badge colorScheme={paymentStatusBadge(order).scheme} fontSize="xs">
												{paymentStatusBadge(order).label}
											</Badge>
										</Td>
										<Td fontSize="sm" color="gray.600" whiteSpace="nowrap">
											{formatDate(order.dateCreated)}
										</Td>
										<Td onClick={(e) => e.stopPropagation()}>
											<ButtonGroup size="sm" variant="ghost" spacing={1}>
												<IconButton
													aria-label="Xem đơn hàng"
													title="Xem đơn hàng"
													icon={<FiFileText />}
													colorScheme="blue"
													variant="ghost"
													size="sm"
													onClick={() => navigate(`/app/orders/${order.id}`)}
												/>
												{order.remainingAmount > 0 && (
													<Button
														colorScheme="green"
														variant="ghost"
														size="sm"
														onClick={() => handleOpenPaymentDrawer(order)}
													>
														Thanh toán
													</Button>
												)}
												<IconButton
													aria-label="Xóa đơn hàng"
													title={isOrderPaid(order) ? 'Không thể xóa đơn hàng đã thanh toán' : 'Xóa đơn hàng'}
													icon={<FiTrash2 />}
													colorScheme="red"
													variant="ghost"
													size="sm"
													isDisabled={isOrderPaid(order)}
													onClick={() => handleDelete(order)}
												/>
											</ButtonGroup>
										</Td>
									</Tr>
								))}
							</Tbody>
						</Table>
					</TableContainer>
				</Box>

				{/* Cards — phone/tablet */}
				<Box display={{ base: 'block', md: 'none' }} flex="1" overflowY="auto">
					{items.map((order) => (
						<Box
							key={order.id}
							px={4}
							py={3}
							borderBottom="1px solid"
							borderColor="gray.100"
							_active={{ bg: 'gray.50' }}
							cursor="pointer"
							onClick={() => navigate(`/app/orders/${order.id}`)}
						>
							<Flex justify="space-between" align="center" mb={1}>
								<Text fontSize="sm" fontWeight={700} color="gray.900">
									{order.code}
								</Text>
								<OrderStatusBadge status={order.status} />
							</Flex>
							<Text fontSize="sm" color="gray.700" mb={0.5}>
								{order.partnerName}
							</Text>
							<Text fontSize="xs" color="gray.400">
								{formatDate(order.dateCreated)}
							</Text>
							<Flex justify="space-between" align="baseline" mt={2} gap={3}>
								<Text fontSize="sm" fontWeight={600} color="gray.900" className="tabular-nums">
									{formatCurrency(order.totalAmount)}
								</Text>
								<Text fontSize="xs" className="tabular-nums" color={order.remainingAmount > 0 ? 'red.600' : 'green.600'} fontWeight={600}>
									{order.remainingAmount > 0 ? `Còn ${formatCurrency(order.remainingAmount)}` : 'Đã trả đủ'}
								</Text>
							</Flex>
							{order.remainingAmount > 0 && (
								<Button
									mt={2}
									size="sm"
									colorScheme="blue"
									variant="outline"
									w="100%"
									onClick={(e) => {
										e.stopPropagation();
										handleOpenPaymentDrawer(order);
									}}
								>
									Thanh toán nhanh
								</Button>
							)}
						</Box>
					))}
				</Box>

				{loading ? (
					<Flex justify="center" py={10}>
						<Text fontSize="sm" color="gray.400">
							Đang tải dữ liệu…
						</Text>
					</Flex>
				) : (
					items.length === 0 && (
						<EmptyState
							icon={<FiInbox />}
							title="Chưa có đơn hàng nào"
							description={
								statusFilter || searchKeyword
									? 'Không tìm thấy đơn phù hợp. Thử bỏ bớt điều kiện lọc.'
									: 'Bắt đầu bằng cách tạo đơn hàng mới.'
							}
							action={
								<Button leftIcon={<AddIcon />} colorScheme="blue" size="sm" onClick={() => navigate('/app/orders/new')}>
									Tạo đơn hàng
								</Button>
							}
						/>
					)
				)}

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
										<Flex justify="space-between" pt={2} borderTop="1px solid" borderColor="gray.300">
											<Text fontSize="sm" fontWeight={700} color="gray.700">
												Còn lại:
											</Text>
											<Text fontSize="sm" fontWeight={700} color="red.600" className="tabular-nums">
												{formatCurrency(selectedOrder.remainingAmount)}
											</Text>
										</Flex>
									</VStack>
								</Box>

								<VStack spacing={5} align="stretch">
									<FormControl isRequired>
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
											placeholder="Nhập số tiền"
											size="lg"
											textAlign="right"
											className="tabular-nums"
										/>
										<FormHelperText>Tối đa: {formatCurrency(selectedOrder.remainingAmount)}</FormHelperText>
									</FormControl>

									<FormControl isRequired>
										<FormLabel>Phương thức thanh toán</FormLabel>
										<Select
											value={paymentForm.paymentMethod}
											onChange={(e) => setPaymentForm({ ...paymentForm, paymentMethod: e.target.value })}
											size="lg"
										>
											{paymentMethods.map((method) => (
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
											placeholder="Nhập ghi chú (tùy chọn)"
											size="lg"
											rows={3}
										/>
									</FormControl>
								</VStack>
							</VStack>
						)}
					</DrawerBody>

					<DrawerFooter borderTopWidth="1px" bg="gray.50">
						<ButtonGroup spacing={3} w="full">
							<Button variant="outline" onClick={onClose} flex={1}>
								Hủy
							</Button>
							<Button
								colorScheme="blue"
								onClick={handleCreatePayment}
								isLoading={creatingPayment}
								loadingText="Đang xử lý…"
								flex={1}
							>
								Xác nhận thanh toán
							</Button>
						</ButtonGroup>
					</DrawerFooter>
				</DrawerContent>
			</Drawer>
		</Box>
	);
};

export default OrdersList;
