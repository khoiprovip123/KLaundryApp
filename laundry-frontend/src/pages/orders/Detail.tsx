import React, { useEffect, useMemo, useRef, useState } from 'react';
import {
	Box,
	Button,
	Card,
	CardBody,
	Checkbox,
	Flex,
	Heading,
	Spinner,
	Text,
	useToast,
	Badge,
	VStack,
	HStack,
	Table,
	TableContainer,
	Tbody,
	Td,
	Th,
	Thead,
	Tr,
	Select,
	IconButton,
	Modal,
	ModalOverlay,
	ModalContent,
	ModalHeader,
	ModalFooter,
	ModalBody,
	ModalCloseButton,
	FormControl,
	FormLabel,
	Input,
	Textarea,
	SimpleGrid,
	useDisclosure,
} from '@chakra-ui/react';
import { useNavigate, useParams } from 'react-router-dom';
import { getOrderById, updateOrderStatus, updateOrderItem, getApplicableOffers, type OrderItemDto, type ApplicableOfferDto } from '../../api/orders';
import type { OrderDto } from '../../api/orders';
import { getPayments, createPayment, cancelPayment, type PaymentDto, type CreatePaymentRequest } from '../../api/payments';
import { createRefund, getRefunds, type RefundDto } from '../../api/finance';
import { ProtectedButton } from '../../components/ProtectedButton';
import { Permissions } from '../../constants/permissions';
import Breadcrumb from '../../components/Breadcrumb';
import PageHeader from '../../components/ui/PageHeader';
import OrderStatusBadge from '../../components/ui/OrderStatusBadge';
import EmptyState from '../../components/ui/EmptyState';
import { FiCheck, FiChevronLeft, FiEdit2, FiPlus, FiTrash2, FiTruck, FiX } from 'react-icons/fi';
import { getOrderStatusColor, OrderStatus, OrderStatusLabels } from '../../constants/orderStatus';
import { getPaymentMethodLabel, paymentMethodOptions } from '../../constants/paymentMethod';
import OrderPrint from '../../components/OrderPrint';
import { FaPrint } from 'react-icons/fa';
import { formatPriceInput, parsePriceInput } from '../../utils/currencyFormat';
import { computePayable, offerKey } from '../../utils/paymentOffers';
import ConfirmModal from '../../components/ConfirmModal';

// Tiền tối thiểu của dịch vụ theo kg (check FE trước khi gọi API — BE cũng chặn)
const getMinimumCharge = (item: OrderItemDto, unitPrice: number): number => {
	if (!item.isWeightBased) return 0;
	if (item.minimumPrice != null) return item.minimumPrice;
	return item.minimumWeight && item.minimumWeight > 0 ? item.minimumWeight * unitPrice : 0;
};

const OrderDetail: React.FC = () => {
	const params = useParams<{ id: string }>();
	const id = params.id!;
	const [order, setOrder] = useState<OrderDto | null>(null);
	const [payments, setPayments] = useState<PaymentDto[]>([]);
	const [loading, setLoading] = useState(true);
	const [loadingPayments, setLoadingPayments] = useState(false);
	const [updatingStatus, setUpdatingStatus] = useState(false);
	const [creatingPayment, setCreatingPayment] = useState(false);
	const [printType, setPrintType] = useState<'Receive' | 'Delivery'>('Receive');
	const [editingItemId, setEditingItemId] = useState<string | null>(null);
	const [editingValues, setEditingValues] = useState<{
		quantity: number;
		unitPrice: number;
		totalPrice: number;
		weightInKg?: number;
	} | null>(null);
	const [updatingItem, setUpdatingItem] = useState(false);
	// Cân nhanh trong modal thanh toán: draft số kg cho các dòng chưa cân, lưu theo orderItemId
	const [weighDrafts, setWeighDrafts] = useState<Record<string, string>>({});
	const [savingWeights, setSavingWeights] = useState(false);
	const toast = useToast();
	const navigate = useNavigate();
	const { isOpen, onOpen, onClose } = useDisclosure();
	const { isOpen: isPrintOpen, onOpen: onPrintOpen, onClose: onPrintClose } = useDisclosure();
	const { isOpen: isDeleteConfirmOpen, onOpen: onDeleteConfirmOpen, onClose: onDeleteConfirmClose } = useDisclosure();
	const [paymentToDelete, setPaymentToDelete] = useState<{ id: string, code: string } | null>(null);
	const [isDeletingPayment, setIsDeletingPayment] = useState(false);
	const [cancelReason, setCancelReason] = useState('');
	const [refunds, setRefunds] = useState<RefundDto[]>([]);
	const { isOpen: isRefundOpen, onOpen: onRefundOpen, onClose: onRefundClose } = useDisclosure();
	const [refundForm, setRefundForm] = useState({ amount: '', paymentMethod: 'Cash', refundDate: new Date().toISOString().slice(0, 10), reason: '' });
	const [creatingRefund, setCreatingRefund] = useState(false);

	const [paymentForm, setPaymentForm] = useState<CreatePaymentRequest>({
		amount: 0,
		partnerId: order?.partnerId ?? null,
		paymentMethod: 'Cash',
		paymentDate: new Date().toISOString().split('T')[0],
		note: null,
	  });
	const [offers, setOffers] = useState<ApplicableOfferDto[]>([]);
	const [selectedOfferKeys, setSelectedOfferKeys] = useState<string[]>([]);
	const [loadingOffers, setLoadingOffers] = useState(false);
	const offersRequestId = useRef(0);

	const loadOrder = async () => {
		setLoading(true);
		try {
			const data = await getOrderById(id);
			setOrder(data ? { ...data, orderItems: data.orderItems ?? [] } : null);
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
			navigate('/orders');
		} finally {
			setLoading(false);
		}
	};

	const loadRefunds = async () => {
		try {
			const res = await getRefunds({ orderId: id, limit: 100 });
			setRefunds(res.items ?? []);
		} catch {
			// handled
		}
	};


	const loadPayments = async () => {
		if (!id) return;
		setLoadingPayments(true);
		try {
			const res = await getPayments({ orderId: id, limit: 100 });
			setPayments(res ?? []);
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			setLoadingPayments(false);
		}
	};

	useEffect(() => {
		void loadOrder();
		void loadPayments();
		void loadRefunds();
	}, [id, navigate]);

	const handleStatusChange = async (newStatus: string) => {
		if (!order || order.status === newStatus) return;

		setUpdatingStatus(true);
		try {
			await updateOrderStatus(order.id, newStatus);
			toast({
				status: 'success',
				title: 'Cập nhật trạng thái thành công',
				duration: 2000,
				isClosable: true,
			});
			// Reload order data
			const updatedOrder = await getOrderById(id);
			setOrder(updatedOrder ? { ...updatedOrder, orderItems: updatedOrder.orderItems ?? [] } : null);
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			setUpdatingStatus(false);
		}
	};

	// Cho phép chuyển trạng thái tự do - trả về tất cả các trạng thái hợp lệ (trừ trạng thái hiện tại)
	const getAllStatusOptions = (currentStatus: string): string[] => {
		return Object.values(OrderStatus).filter(status => status !== currentStatus);
	};

	const formatCurrency = (amount: number) => {
		return new Intl.NumberFormat('vi-VN', {
			style: 'currency',
			currency: 'VND',
		}).format(amount);
	};

	const formatDate = (dateString: string) => {
		return new Date(dateString).toLocaleDateString('vi-VN', {
			year: 'numeric',
			month: '2-digit',
			day: '2-digit',
		});
	};

	const selectedOffers = offers.filter((o) => selectedOfferKeys.includes(offerKey(o)));
	const payableAfterOffers = order ? computePayable(order.remainingAmount, selectedOffers) : 0;
	const selectedDiscount =
		order && selectedOffers.length > 0 ? order.remainingAmount - payableAfterOffers : 0;

	const handleOpenPayment = async () => {
		if (!order) return;
		setSelectedOfferKeys([]);
		setOffers([]);
		setWeighDrafts({});
		setPaymentForm({
			amount: order.remainingAmount,
			partnerId: order.partnerId ?? null,
			paymentMethod: 'Cash',
			paymentDate: new Date().toISOString().split('T')[0],
			note: null,
		});
		onOpen();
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

	const toggleOffer = (offer: ApplicableOfferDto) => {
		if (!order) return;
		const key = offerKey(offer);
		const nextKeys = selectedOfferKeys.includes(key)
			? selectedOfferKeys.filter((k) => k !== key)
			: [...selectedOfferKeys, key];
		setSelectedOfferKeys(nextKeys);
		// Đồng bộ ô số tiền theo số còn lại sau ưu đãi (vẫn sửa được sau đó).
		const nextPayable = computePayable(order.remainingAmount, offers.filter((o) => nextKeys.includes(offerKey(o))));
		setPaymentForm((prev) => ({ ...prev, amount: nextPayable }));
	};

	// Dòng theo kg chưa cân — cho nhập kg ngay trong modal thanh toán rồi cập nhật trước khi thu tiền
	const unweighedItems = useMemo(
		() => (order?.orderItems ?? []).filter((i) => i.isWeightBased && !(i.weightInKg && i.weightInKg > 0)),
		[order]
	);
	const pendingWeighCount = unweighedItems.filter((i) => !(parseFloat(weighDrafts[i.id]) > 0)).length;

	// Lưu cân: updateOrderItem (BE tự tính lại tổng đơn), sau đó nạp lại đơn + ưu đãi theo số tiền mới
	const handleSaveWeights = async () => {
		if (!order || pendingWeighCount > 0) return;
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
			setSelectedOfferKeys([]); // ưu đãi tính lại trên số tiền mới
			const full = await getOrderById(order.id);
			setOrder(full ? { ...full, orderItems: full.orderItems ?? [] } : null);
			setPaymentForm((prev) => ({ ...prev, amount: full && full.remainingAmount > 0 ? full.remainingAmount : 0 }));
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
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			setSavingWeights(false);
		}
	};

	const handleCreatePayment = async (markDelivered = false) => {
		if (!order) return;

		// FE check: chặn thu tiền nếu dòng đã cân có thành tiền nhỏ hơn tiền tối thiểu của dịch vụ (BE cũng chặn).
		// Tạo đơn/cân sau vẫn tự do — rule chỉ chặn ở bước thanh toán. Dòng chưa cân bỏ qua.
		for (const item of order.orderItems) {
			const minCharge = getMinimumCharge(item, item.unitPrice);
			if (minCharge > 0 && (item.weightInKg ?? 0) > 0 && item.totalPrice < minCharge) {
				toast({
					status: 'error',
					title: `Dịch vụ "${item.serviceName}": thành tiền ${formatCurrency(item.totalPrice)} nhỏ hơn tiền tối thiểu ${formatCurrency(minCharge)}, vui lòng xem lại cấu hình dịch vụ.`,
					duration: 5000,
					isClosable: true,
				});
				return;
			}
		}

		if (payableAfterOffers <= 0 && selectedOffers.length === 0) {
			toast({ status: 'error', title: 'Đơn hàng đã được thanh toán đủ', duration: 2500, isClosable: true });
			return;
		}

		const amountValue = payableAfterOffers <= 0 ? 0 : paymentForm.amount ?? 0;

		if (payableAfterOffers > 0) {
			if (amountValue <= 0) {
				toast({
					status: 'error',
					title: 'Vui lòng nhập số tiền hợp lệ',
					duration: 2000,
					isClosable: true,
				});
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
			// Format thời gian theo múi giờ Việt Nam (UTC+7)
			const year = now.getFullYear();
			const month = String(now.getMonth() + 1).padStart(2, '0');
			const day = String(now.getDate()).padStart(2, '0');
			const hours = String(now.getHours()).padStart(2, '0');
			const minutes = String(now.getMinutes()).padStart(2, '0');
			const seconds = String(now.getSeconds()).padStart(2, '0');
			const milliseconds = String(now.getMilliseconds()).padStart(3, '0');
			// Format: YYYY-MM-DDTHH:mm:ss.sss+07:00
			const paymentDateTime = `${year}-${month}-${day}T${hours}:${minutes}:${seconds}.${milliseconds}+07:00`;
			const res = await createPayment({
				orderId: order.id,
				amount: amountValue,
				paymentMethod: paymentForm.paymentMethod,
				paymentDate: paymentDateTime,
				note: paymentForm.note || null,
				partnerId: order?.partnerId ?? null,
				customerRewardIds: selectedOffers.filter((o) => o.kind === 'reward').map((o) => o.id),
				promotionIds: selectedOffers.filter((o) => o.kind === 'promotion').map((o) => o.id),
				markDelivered,
			});
			toast({
				status: 'success',
				title: res?.id ? 'Tạo thanh toán thành công' : 'Đã áp dụng ưu đãi',
				description: markDelivered ? 'Đã thanh toán và giao hàng cho khách' : res?.id ? undefined : 'Ưu đãi đã phủ hết số tiền phải trả',
				duration: 2000,
				isClosable: true,
			});
			onClose();
			setSelectedOfferKeys([]);
			setOffers([]);
			setPaymentForm({
				amount: 0,
				partnerId: order?.partnerId || null,
				paymentMethod: 'Cash',
				paymentDate: new Date().toISOString().split('T')[0],
				note: null,
			});
			await loadOrder();
			await loadPayments();
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			setCreatingPayment(false);
		}
	};

	const confirmDeletePayment = (paymentId: string, paymentCode:string) => {
		setPaymentToDelete({ id: paymentId, code: paymentCode });
		onDeleteConfirmOpen();
	};

	const executeDeletePayment = async () => {
		if (!paymentToDelete) return;
		if (!cancelReason.trim()) {
			toast({ status: 'error', title: 'Nhập lý do hủy thanh toán', duration: 2000 });
			return;
		}

		setIsDeletingPayment(true);
		try {
			await cancelPayment(paymentToDelete.id, cancelReason.trim());
			toast({
				status: 'success',
				title: 'Đã hủy thanh toán (giữ lịch sử)',
				duration: 2000,
				isClosable: true,
			});
			await loadOrder();
			await loadPayments();
			onDeleteConfirmClose();
			setPaymentToDelete(null);
			setCancelReason('');
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			setIsDeletingPayment(false);
		}
	};

	const handleCreateRefund = async () => {
		const amount = Number(refundForm.amount.replace(/\D/g, ''));
		if (!amount || amount <= 0) {
			toast({ status: 'error', title: 'Nhập số tiền hoàn', duration: 2000 });
			return;
		}
		if (!refundForm.reason.trim()) {
			toast({ status: 'error', title: 'Nhập lý do hoàn tiền', duration: 2000 });
			return;
		}
		setCreatingRefund(true);
		try {
			await createRefund({
				orderId: id,
				amount,
				paymentMethod: refundForm.paymentMethod,
				refundDate: `${refundForm.refundDate}T00:00:00+07:00`,
				reason: refundForm.reason.trim(),
			});
			toast({ status: 'success', title: 'Đã ghi nhận hoàn tiền', duration: 2000 });
			onRefundClose();
			setRefundForm({ amount: '', paymentMethod: 'Cash', refundDate: new Date().toISOString().slice(0, 10), reason: '' });
			await loadOrder();
			await loadPayments();
			await loadRefunds();
		} catch {
			// handled
		} finally {
			setCreatingRefund(false);
		}
	};

	const handleStartEdit = (item: OrderItemDto) => {
		setEditingItemId(item.id);
		setEditingValues({
			quantity: item.quantity,
			unitPrice: item.unitPrice,
			totalPrice: item.totalPrice,
			weightInKg: item.isWeightBased ? item.weightInKg : undefined,
		});
	};

	const handleCancelEdit = () => {
		setEditingItemId(null);
		setEditingValues(null);
	};

	const handleSaveEdit = async (item: OrderItemDto) => {
		if (!order || !editingValues) return;

		setUpdatingItem(true);
		try {
			// Gọi API updateOrderItem để cập nhật từng dòng
			await updateOrderItem(item.id, {
				orderItemId: item.id,
				quantity: editingValues.quantity,
				unitPrice: editingValues.unitPrice,
				totalPrice: editingValues.totalPrice,
				weightInKg: item.isWeightBased ? editingValues.weightInKg : null,
			});

			toast({
				status: 'success',
				title: 'Cập nhật dịch vụ thành công',
				duration: 2000,
				isClosable: true,
			});

			// Reload order để lấy dữ liệu mới nhất từ server
			await loadOrder();
			setEditingItemId(null);
			setEditingValues(null);
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			setUpdatingItem(false);
		}
	};

	if (loading) {
		return (
			<Box className="flex flex-col h-full w-full">
				<Flex justify="center" align="center" className="h-full">
					<Spinner size="xl" />
				</Flex>
			</Box>
		);
	}

	if (!order) {
		// Response rỗng/không tải được: giữ khung trang thay vì màn hình trắng.
		return (
			<Box w="100%">
				<PageHeader title="Đơn hàng" />
				<Card>
					<CardBody>
						<EmptyState
							title="Không tìm thấy đơn hàng"
							description="Đơn hàng không tồn tại hoặc chưa tải được dữ liệu."
							action={<Button onClick={() => navigate('/app/orders')}>Về danh sách</Button>}
						/>
					</CardBody>
				</Card>
			</Box>
		);
	}

	const breadcrumbItems = [
		{ label: 'Đơn hàng', to: '/orders' },
		{ label: order.code, to: undefined },
	];

	const availableStatusOptions = getAllStatusOptions(order.status);

	return (
		<Box className="flex flex-col h-full w-full bg-gray-50">
			{/* Header với Breadcrumb */}
			<PageHeader
				breadcrumb={<Breadcrumb items={breadcrumbItems} />}
				title={
					<HStack spacing={3} flexWrap="wrap">
						<span>Đơn hàng {order.code}</span>
						<OrderStatusBadge status={order.status} size="md" />
					</HStack>
				}
				actions={
					<>
						<Button
							leftIcon={<FaPrint />}
							variant="outline"
							onClick={() => {
								setPrintType('Receive');
								onPrintOpen();
							}}
						>
							In phiếu nhận
						</Button>
						{order.status === OrderStatus.Delivered && (
							<Button
								leftIcon={<FaPrint />}
								variant="outline"
								onClick={() => {
									setPrintType('Delivery');
									onPrintOpen();
								}}
							>
								In phiếu giao
							</Button>
						)}
						<Button variant="ghost" leftIcon={<FiChevronLeft />} onClick={() => navigate('/app/orders')}>
							Quay lại
						</Button>
						<Select
							value={order.status}
							onChange={(e) => handleStatusChange(e.target.value)}
							size="md"
							w={{ base: '100%', md: '220px' }}
							isDisabled={updatingStatus}
							aria-label="Cập nhật trạng thái đơn"
						>
							<option value={order.status}>
								{OrderStatusLabels[order.status as keyof typeof OrderStatusLabels]} (hiện tại)
							</option>
							{availableStatusOptions.map((status) => (
								<option key={status} value={status}>
									{OrderStatusLabels[status as keyof typeof OrderStatusLabels]}
								</option>
							))}
						</Select>
					</>
				}
			/>

			{/* Main Content */}
			<Flex flex="1" direction={{ base: 'column', xl: 'row' }} gap={4} overflow={{ base: 'visible', xl: 'hidden' }}>
				{/* Left Column - Order Info */}
				<Box flex="1" minW={0} overflowY="auto" className="space-y-4">
					{/* Order Summary Card */}
					<Card>
						<CardBody>
							<Heading size="sm" mb={4} color="gray.700">
								Thông tin đơn hàng
							</Heading>
							<VStack align="stretch" spacing={3}>
								<Flex justify="space-between">
									<Text color="gray.600" fontSize="sm">Mã đơn hàng:</Text>
									<Text fontWeight="semibold">{order.code}</Text>
								</Flex>
								<Flex justify="space-between">
									<Text color="gray.600" fontSize="sm">Khách hàng:</Text>
									<Button
										variant="link"
										colorScheme="blue"
										onClick={() => navigate(`/customers/${order.partnerId}`)}
										_focus={{ boxShadow: 'none', outline: 'none' }}
									>
										{order.partnerDisplayName || `[${order.partnerRef}] ${order.partnerName}`}
									</Button>
								</Flex>
								{order.partnerPhone && (
									<Flex justify="space-between">
										<Text color="gray.600" fontSize="sm">Số điện thoại:</Text>
										<Text>{order.partnerPhone}</Text>
									</Flex>
								)}
								<Flex justify="space-between">
									<Text color="gray.600" fontSize="sm">Ngày tạo:</Text>
									<Text>{formatDate(order.dateCreated)}</Text>
								</Flex>
								{order.dateUpdated && (
									<Flex justify="space-between">
										<Text color="gray.600" fontSize="sm">Ngày cập nhật:</Text>
										<Text>{formatDate(order.dateUpdated)}</Text>
									</Flex>
								)}
								{order.notes && (
									<Box>
										<Text color="gray.600" fontSize="sm" mb={1}>Ghi chú:</Text>
										<Text color="gray.700" whiteSpace="pre-wrap" fontSize="sm" p={2} bg="gray.50" borderRadius="md">
											{order.notes}
										</Text>
									</Box>
								)}
							</VStack>
						</CardBody>
					</Card>

					{/* Order Items Card */}
					<Card>
						<CardBody>
							<Heading size="sm" mb={4} color="gray.700">
								Chi tiết dịch vụ
							</Heading>
							<TableContainer>
								<Table size="sm" minW="max-content">
									<Thead>
										<Tr>
											<Th>Dịch vụ</Th>
											<Th isNumeric>Số lượng</Th>
											{order.orderItems.some((item) => item.isWeightBased) && (
												<Th isNumeric>Số kg</Th>
											)}
											<Th isNumeric>Đơn giá</Th>
											<Th isNumeric>Thành tiền</Th>
											<Th width="100px">Thao tác</Th>
										</Tr>
									</Thead>
									<Tbody>
										{order.orderItems.length === 0 ? (
											<Tr>
												<Td colSpan={order.orderItems.some((item) => item.isWeightBased) ? 6 : 5} textAlign="center" p={8}>
													<Text color="gray.400">Chưa có dịch vụ nào</Text>
												</Td>
											</Tr>
										) : (
											order.orderItems.map((item) => {
												const isEditing = editingItemId === item.id;
												const hasWeightColumn = order.orderItems.some((i) => i.isWeightBased);

												return (
													<Tr key={item.id}>
														<Td>
															<VStack align="start" spacing={0}>
																<Text fontWeight="medium">{item.serviceName}</Text>
																{item.serviceCode && (
																	<Text fontSize="xs" color="gray.500">
																		{item.serviceCode}
																	</Text>
																)}
															</VStack>
														</Td>
														<Td isNumeric>
															{isEditing ? (
																<Input
																	type="number"
																	value={editingValues?.quantity || 0}
																	onChange={(e) => {
																		const newQuantity = parseFloat(e.target.value) || 0;
																		setEditingValues({
																			...editingValues!,
																			quantity: newQuantity,
																			totalPrice: newQuantity * (editingValues?.unitPrice || 0),
																		});
																	}}
																	size="sm"
																	width="80px"
																	min="0"
																	step="1"
																	textAlign="right"
																/>
															) : (
																item.quantity
															)}
														</Td>
														{hasWeightColumn && (
															<Td isNumeric>
																{item.isWeightBased ? (
																	isEditing ? (
																		<Input
																			type="number"
																			value={editingValues?.weightInKg || 0}
																			onChange={(e) => {
																				const newWeight = parseFloat(e.target.value) || 0;
																				setEditingValues({
																					...editingValues!,
																					weightInKg: newWeight,
																					totalPrice: newWeight * (editingValues?.unitPrice || 0),
																				});
																			}}
																			size="sm"
																			width="80px"
																			min="0"
																			step="0.1"
																			textAlign="right"
																		/>
																	) : item.isWeightBased && !item.weightInKg ? (
																		<Text fontSize="xs" color="orange.500" fontWeight="semibold">
																			Chưa cân
																		</Text>
																	) : (
																		item.weightInKg || 0
																	)
																) : (
																	<Text color="gray.400">-</Text>
																)}
															</Td>
														)}
														<Td isNumeric>
															{isEditing ? (
																<Input
																	type="text"
																	value={formatPriceInput(editingValues?.unitPrice || 0)}
																	onChange={(e) => {
																		const newPrice = parsePriceInput(e.target.value);
																		if (!isNaN(newPrice) && newPrice >= 0) {
																			const currentQuantity = editingValues?.quantity || 0;
																			const currentWeight = editingValues?.weightInKg || 0;
																			setEditingValues({
																				...editingValues!,
																				unitPrice: newPrice,
																				totalPrice: item.isWeightBased ? currentWeight * newPrice : currentQuantity * newPrice,
																			});
																		}
																	}}
																	size="sm"
																	width="100px"
																	textAlign="right"
																/>
															) : (
																formatCurrency(item.unitPrice)
															)}
														</Td>
														<Td isNumeric fontWeight="semibold">
															{isEditing ? (
																<Input
																	type="text"
																	value={formatPriceInput(editingValues?.totalPrice || 0)}
																	onChange={(e) => {
																		const newTotal = parsePriceInput(e.target.value);
																		if (!isNaN(newTotal) && newTotal >= 0) {
																			setEditingValues({
																				...editingValues!,
																				totalPrice: newTotal,
																			});
																		}
																	}}
																	size="sm"
																	width="120px"
																	textAlign="right"
																/>
															) : (
																formatCurrency(item.totalPrice)
															)}
														</Td>
														<Td>
															{isEditing ? (
																<HStack spacing={1} justify="center">
																	<IconButton
																		aria-label="Lưu"
																		icon={<FiCheck />}
																		size="sm"
																		colorScheme="green"
																		onClick={() => handleSaveEdit(item)}
																		isLoading={updatingItem}
																		_focus={{ boxShadow: 'none', outline: 'none' }}
																	/>
																	<IconButton
																		aria-label="Hủy"
																		icon={<FiX />}
																		size="sm"
																		colorScheme="red"
																		variant="ghost"
																		onClick={handleCancelEdit}
																		isDisabled={updatingItem}
																		_focus={{ boxShadow: 'none', outline: 'none' }}
																	/>
																</HStack>
															) : (
																<IconButton
																	aria-label="Chỉnh sửa"
																	icon={<FiEdit2 />}
																	size="sm"
																	colorScheme="blue"
																	variant="ghost"
																	onClick={() => handleStartEdit(item)}
																	_focus={{ boxShadow: 'none', outline: 'none' }}
																/>
															)}
														</Td>
													</Tr>
												);
											})
										)}
									</Tbody>
								</Table>
							</TableContainer>
						</CardBody>
					</Card>
				</Box>

				{/* Right Column - Financial Summary */}
				<Box w={{ base: '100%', xl: '350px' }} flexShrink={0} overflowY={{ base: 'visible', xl: 'auto' }}>
					<Card>
						<CardBody>
							<Heading size="sm" mb={4} color="gray.700">
								Tổng kết thanh toán
							</Heading>
							<VStack align="stretch" spacing={3}>
								<Flex justify="space-between" align="center">
									<Text color="gray.600" fontSize="sm">Tổng tiền hàng:</Text>
									<Text fontWeight="bold" fontSize="lg">
										{formatCurrency(order.totalAmount)}
									</Text>
								</Flex>
								<Flex justify="space-between" align="center">
									<Text color="gray.600" fontSize="sm">Đã thanh toán:</Text>
									<Text fontWeight="semibold" color="green.600">
										{formatCurrency(order.paidAmount)}
									</Text>
								</Flex>
								{(order as any).discountAmount > 0 && (
									<Flex justify="space-between" align="center">
										<Text color="gray.600" fontSize="sm">Giảm giá:</Text>
										<Text fontWeight="semibold" color="purple.600">
											−{formatCurrency((order as any).discountAmount)}
										</Text>
									</Flex>
								)}
								{(order as any).refundedAmount > 0 && (
									<Flex justify="space-between" align="center">
										<Text color="gray.600" fontSize="sm">Đã hoàn tiền:</Text>
										<Text fontWeight="semibold" color="orange.600">
											{formatCurrency((order as any).refundedAmount)}
										</Text>
									</Flex>
								)}
								<Box h="1px" bg="gray.200" my={2} />
								<Flex justify="space-between" align="center">
									<Text color="gray.600" fontSize="sm" fontWeight="semibold">
										Còn lại:
									</Text>
									<Text
										fontWeight="bold"
										fontSize="lg"
										color={order.remainingAmount > 0 ? 'red.500' : 'green.500'}
									>
										{formatCurrency(order.remainingAmount)}
									</Text>
								</Flex>
								{order.remainingAmount > 0 && (
									<Button
										leftIcon={<FiPlus />}
										colorScheme="green"
										mt={2}
										onClick={handleOpenPayment}
										_focus={{ boxShadow: 'none', outline: 'none' }}
									>
										Thêm thanh toán
									</Button>
								)}
								{order.paidAmount - ((order as any).refundedAmount ?? 0) > 0 && (
									<ProtectedButton permission={Permissions.Refunds_Create} variant="outline" colorScheme="orange" mt={2} onClick={onRefundOpen}>
										Hoàn tiền
									</ProtectedButton>
								)}
							</VStack>
						</CardBody>
					</Card>

					{/* Payments History Card */}
					<Card mt={4}>
						<CardBody>
							<Heading size="sm" mb={4} color="gray.700">
								Lịch sử thanh toán
							</Heading>
							{loadingPayments ? (
								<Flex justify="center" py={4}>
									<Spinner size="sm" />
								</Flex>
							) : payments?.length === 0 ? (
								<Text color="gray.400" fontSize="sm" textAlign="center" py={4}>
									Chưa có thanh toán nào
								</Text>
							) : (
								<VStack align="stretch" spacing={2}>
									{payments?.map((payment) => (
										<Box
											key={payment.id}
											p={3}
											bg="gray.50"
											borderRadius="md"
											border="1px solid"
											borderColor="gray.200"
											opacity={payment.status === 'cancelled' ? 0.5 : 1}
										>
											<Flex justify="space-between" align="start">
												<VStack align="start" spacing={1} flex="1">
													<HStack>
														<Text fontSize="xs" color="gray.500" fontWeight="semibold">
															{payment.paymentCode}
														</Text>
														<Badge colorScheme="blue" fontSize="xs">
															{getPaymentMethodLabel(payment.paymentMethod)}
														</Badge>
														{payment.status === 'cancelled' && (
															<Badge colorScheme="red" fontSize="xs">
																Đã hủy
															</Badge>
														)}
													</HStack>
													<Text fontSize="sm" fontWeight="bold" color="green.600">
														{formatCurrency(payment.amount)}
													</Text>
													<Text fontSize="xs" color="gray.500">
														{formatDate(payment.paymentDate)}
													</Text>
													{payment.note && (
														<Text fontSize="xs" color="gray.600" fontStyle="italic">
															{payment.note}
														</Text>
													)}
												</VStack>
												{payment.status !== 'cancelled' && (
													<IconButton
														aria-label="Xóa"
														icon={<FiTrash2 />}
														size="xs"
														colorScheme="red"
														variant="ghost"
														onClick={() => confirmDeletePayment(payment.paymentId, payment.paymentCode)}
														_focus={{ boxShadow: 'none', outline: 'none' }}
													/>
												)}
											</Flex>
										</Box>
									))}
								</VStack>
							)}
						</CardBody>
					</Card>

				{/* Refunds History Card */}
				{refunds.length > 0 && (
					<Card mt={4}>
						<CardBody>
							<Heading size="sm" mb={4} color="gray.700">
								Lịch sử hoàn tiền
							</Heading>
							<VStack align="stretch" spacing={2}>
								{refunds.map((r) => (
									<Box key={r.id} p={3} bg="orange.50" borderRadius="md" border="1px solid" borderColor="orange.100" opacity={r.status === 'cancelled' ? 0.5 : 1}>
										<Flex justify="space-between">
											<VStack align="start" spacing={1}>
												<Text fontSize="xs" color="gray.500" fontWeight="semibold">
													{r.refundCode} · {getPaymentMethodLabel(r.paymentMethod)}
												</Text>
												<Text fontSize="sm" fontWeight="bold" color="red.500">
													{formatCurrency(r.amount)}
												</Text>
												{r.reason && (
													<Text fontSize="xs" color="gray.600" fontStyle="italic">
														{r.reason}
													</Text>
												)}
											</VStack>
											{r.status === 'cancelled' && <Badge colorScheme="red">Đã hủy</Badge>}
										</Flex>
									</Box>
								))}
							</VStack>
						</CardBody>
					</Card>
				)}

					{/* Status Timeline Card */}
					<Card mt={4}>
						<CardBody>
							<Heading size="sm" mb={4} color="gray.700">
								Trạng thái đơn hàng
							</Heading>
							<VStack align="stretch" spacing={2}>
								{Object.values(OrderStatus).map((status) => {
									const isCompleted = 
										status === order.status ||
										(order.status === OrderStatus.Processing && status === OrderStatus.Received) ||
										(order.status === OrderStatus.Completed && 
											(status === OrderStatus.Received || status === OrderStatus.Processing)) ||
										(order.status === OrderStatus.Delivered);
									
									const isCurrent = status === order.status;

									return (
										<HStack key={status} spacing={3}>
											<Box
												w="8px"
												h="8px"
												borderRadius="full"
												bg={isCompleted ? (isCurrent ? 'blue.500' : 'gray.400') : 'gray.200'}
												border={isCurrent ? '2px solid' : 'none'}
												borderColor="blue.500"
											/>
											<Text
												fontSize="sm"
												color={isCompleted ? 'gray.700' : 'gray.400'}
												fontWeight={isCurrent ? 'semibold' : 'normal'}
											>
												{OrderStatusLabels[status as keyof typeof OrderStatusLabels]}
											</Text>
											{isCurrent && (
												<Badge colorScheme={getOrderStatusColor(order.status)} fontSize="xs">
													Hiện tại
												</Badge>
											)}
										</HStack>
									);
								})}
							</VStack>
						</CardBody>
					</Card>
				</Box>
			</Flex>

			{/* Create Payment Modal — đồng bộ với luồng Thanh toán nhanh */}
			<Modal isOpen={isOpen} onClose={onClose} size="3xl" isCentered scrollBehavior="inside">
				<ModalOverlay bg="blackAlpha.400" backdropFilter="blur(4px)" />
				<ModalContent borderRadius="xl" overflow="hidden">
					<ModalHeader borderBottomWidth="1px" borderColor="gray.100" bg="gray.50" py={4}>
						<HStack spacing={3}>
							<Box
								w={9}
								h={9}
								borderRadius="full"
								bg="green.100"
								color="green.600"
								display="flex"
								alignItems="center"
								justifyContent="center"
							>
								<FiPlus />
							</Box>
							<Box>
								<Text fontSize="lg" fontWeight={700} color="gray.900">
									Thêm thanh toán
								</Text>
								{order && (
									<Text fontSize="sm" color="gray.500" fontWeight={400}>
										Đơn <b>{order.code}</b> · {order.partnerDisplayName || order.partnerName}
									</Text>
								)}
							</Box>
						</HStack>
					</ModalHeader>
					<ModalCloseButton />
					<ModalBody py={5}>
						<VStack spacing={5} align="stretch">
							{/* Tóm tắt công nợ — 4 ô ngang */}
							<SimpleGrid
								columns={{ base: 2, md: 4 }}
								spacing={4}
								p={4}
								bg="gray.50"
								borderRadius="md"
								border="1px solid"
								borderColor="gray.200"
							>
								<Box>
									<Text fontSize="xs" color="gray.500" mb={1}>Tổng tiền</Text>
									<Text fontWeight={700} className="tabular-nums">
										{formatCurrency(order?.totalAmount ?? 0)}
									</Text>
								</Box>
								<Box>
									<Text fontSize="xs" color="gray.500" mb={1}>Đã thanh toán</Text>
									<Text fontWeight={700} color="green.600" className="tabular-nums">
										{formatCurrency(order?.paidAmount ?? 0)}
									</Text>
								</Box>
								<Box>
									<Text fontSize="xs" color="gray.500" mb={1}>Ưu đãi áp dụng</Text>
									<Text fontWeight={700} color={selectedDiscount > 0 ? 'purple.600' : 'gray.400'} className="tabular-nums">
										{selectedDiscount > 0 ? `-${formatCurrency(selectedDiscount)}` : '—'}
									</Text>
								</Box>
								<Box>
									<Text fontSize="xs" color="gray.500" mb={1}>Cần thu</Text>
									<Text fontWeight={700} className="tabular-nums" color={payableAfterOffers > 0 ? 'red.600' : 'green.600'}>
										{formatCurrency(payableAfterOffers)}
									</Text>
								</Box>
							</SimpleGrid>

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
													<Text
														fontSize="sm"
														fontWeight={600}
														color="gray.700"
														w="120px"
														textAlign="right"
														className="tabular-nums"
													>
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

							<Flex direction={{ base: 'column', lg: 'row' }} gap={6} align="start">
							{/* Ưu đãi khách đang đáp ứng được */}
							<Box flex="1" minW={0}>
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
									<SimpleGrid columns={1} spacing={2}>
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
															<Box minW={0}>
																<Text fontSize="sm" fontWeight={600} color="gray.800" noOfLines={1}>
																	{offer.kind === 'reward' ? 'Voucher' : 'Khuyến mãi'} · {offer.name}
																	{offer.code ? ` (${offer.code})` : ''}
																</Text>
																<Text fontSize="xs" color={notApplicable ? 'orange.600' : 'gray.500'}>
																	{notApplicable ? `Không áp dụng được: ${offer.notApplicableReason ?? ''}` : offer.description}
																	{offer.expiresAt
																		? ` · HSD ${new Date(offer.expiresAt).toLocaleDateString('vi-VN')}`
																		: ''}
																</Text>
															</Box>
															<Text
																fontSize="sm"
																fontWeight={700}
																color="purple.600"
																className="tabular-nums"
																whiteSpace="nowrap"
															>
																-{formatCurrency(offer.discountAmount)}
															</Text>
														</Flex>
													</Checkbox>
												</Box>
											);
										})}
									</SimpleGrid>
								)}
							</Box>

							{/* Thông tin thanh toán */}
							<Box w={{ base: '100%', lg: '340px' }} flexShrink={0}>
								<VStack spacing={4} align="stretch">
									<SimpleGrid columns={1} spacing={4}>
								<FormControl isRequired isDisabled={payableAfterOffers <= 0}>
									<FormLabel>Số tiền thanh toán</FormLabel>
									<HStack spacing={2}>
										<Input
											type="text"
											value={paymentForm.amount ? formatPriceInput(paymentForm.amount) : ''}
											onChange={(e) => {
												const value = e.target.value;
												const numValue = parsePriceInput(value);
												if (value === '' || (!isNaN(numValue) && numValue >= 0)) {
													const clamped = numValue > payableAfterOffers ? payableAfterOffers : numValue;
													setPaymentForm({ ...paymentForm, amount: value === '' ? 0 : (clamped as number) });
												}
											}}
											placeholder="Nhập số tiền thanh toán"
											textAlign="right"
											className="tabular-nums"
											_focus={{ boxShadow: 'none', outline: 'none', borderColor: 'blue.500' }}
											flex="1"
										/>
										{payableAfterOffers > 0 && (
											<Button
												size="sm"
												variant="outline"
												onClick={() => setPaymentForm({ ...paymentForm, amount: payableAfterOffers })}
												_focus={{ boxShadow: 'none', outline: 'none' }}
											>
												Tất cả
											</Button>
										)}
									</HStack>
									<Text fontSize="xs" color="gray.500" mt={1}>
										{payableAfterOffers > 0
											? `Tối đa: ${formatCurrency(payableAfterOffers)}`
											: 'Ưu đãi đã phủ hết số tiền phải trả — không cần thu tiền'}
									</Text>
								</FormControl>
								<FormControl isRequired>
									<FormLabel>Phương thức thanh toán</FormLabel>
									<Select
										value={paymentForm.paymentMethod ?? ''}
										onChange={(e) => setPaymentForm({ ...paymentForm, paymentMethod: e.target.value })}
										_focus={{ boxShadow: 'none', outline: 'none', borderColor: 'blue.500' }}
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
									<Input
										type="date"
										value={paymentForm.paymentDate ?? ''}
										isDisabled
										lang="vi-VN"
										_focus={{ boxShadow: 'none', outline: 'none', borderColor: 'blue.500' }}
										bg="gray.100"
										cursor="not-allowed"
									/>
									<Text fontSize="xs" color="gray.500" mt={1}>
										{new Date().toLocaleString('vi-VN')}
									</Text>
								</FormControl>
								<FormControl>
									<FormLabel>Ghi chú</FormLabel>
									<Textarea
										value={paymentForm.note ?? ''}
										onChange={(e) => setPaymentForm({ ...paymentForm, note: e.target.value })}
										placeholder="Nhập ghi chú"
										rows={2}
										_focus={{ boxShadow: 'none', outline: 'none', borderColor: 'blue.500' }}
									/>
								</FormControl>
							</SimpleGrid>
								</VStack>
							</Box>
							</Flex>
						</VStack>
					</ModalBody>
					<ModalFooter borderTopWidth="1px" borderColor="gray.100" bg="gray.50">
						<Text mr="auto" fontSize="sm" color="gray.600">
							Cần thu: <b className="tabular-nums">{formatCurrency(payableAfterOffers)}</b>
						</Text>
						<Button variant="ghost" mr={3} onClick={onClose} _focus={{ boxShadow: 'none', outline: 'none' }}>
							Hủy
						</Button>
						<Button
							colorScheme="blue"
							onClick={() => handleCreatePayment()}
							isLoading={creatingPayment}
							loadingText="Đang xử lý…"
							_focus={{ boxShadow: 'none', outline: 'none' }}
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
							_focus={{ boxShadow: 'none', outline: 'none' }}
						>
							<Text as="span" display={{ base: 'none', md: 'inline' }}>
								Thanh toán và giao
							</Text>
						</Button>
					</ModalFooter>
				</ModalContent>
			</Modal>

			{/* Delete Payment Confirm Modal */}
			<ConfirmModal
				isOpen={isDeleteConfirmOpen}
				onClose={onDeleteConfirmClose}
				onConfirm={executeDeletePayment}
				isLoading={isDeletingPayment}
				type="delete"
				bodyText={
					<>
						<VStack spacing={3} align="stretch">
							<Text>
								Hủy thanh toán <strong>[{paymentToDelete?.code}]</strong>? Lịch sử được giữ lại, công nợ tính lại theo giao dịch còn hợp lệ.
							</Text>
							<FormControl isRequired>
								<FormLabel fontSize="sm">Lý do hủy (bắt buộc)</FormLabel>
								<Input value={cancelReason} onChange={(e) => setCancelReason(e.target.value)} placeholder="Nhập lý do hủy" />
							</FormControl>
						</VStack>
					</>
				}
			/>

			{/* Refund Modal */}
			<Modal isOpen={isRefundOpen} onClose={onRefundClose} size="md">
				<ModalOverlay />
				<ModalContent>
					<ModalHeader>Hoàn tiền cho đơn {order.code}</ModalHeader>
					<ModalCloseButton />
					<ModalBody>
						<VStack spacing={3} align="stretch">
							<Text fontSize="sm" color="gray.600">
								Có thể hoàn tối đa:{' '}
								<strong>{formatCurrency(order.paidAmount - ((order as any).refundedAmount ?? 0))}</strong>
							</Text>
							<FormControl isRequired>
								<FormLabel>Số tiền hoàn (VND)</FormLabel>
								<Input
									inputMode="numeric"
									value={refundForm.amount}
									onChange={(e) => setRefundForm((s) => ({ ...s, amount: e.target.value.replace(/[^\d]/g, '') }))}
									placeholder="Nhập số tiền hoàn"
								/>
							</FormControl>
							<FormControl isRequired>
								<FormLabel>Phương thức hoàn</FormLabel>
								<Select value={refundForm.paymentMethod} onChange={(e) => setRefundForm((s) => ({ ...s, paymentMethod: e.target.value }))}>
									<option value="Cash">Tiền mặt</option>
									<option value="BankTransfer">Chuyển khoản</option>
									<option value="Card">Thẻ</option>
									<option value="Other">Khác</option>
								</Select>
							</FormControl>
							<FormControl isRequired>
								<FormLabel>Ngày hoàn</FormLabel>
								<Input type="date" value={refundForm.refundDate} onChange={(e) => setRefundForm((s) => ({ ...s, refundDate: e.target.value }))} />
							</FormControl>
							<FormControl isRequired>
								<FormLabel>Lý do hoàn tiền</FormLabel>
								<Input value={refundForm.reason} onChange={(e) => setRefundForm((s) => ({ ...s, reason: e.target.value }))} placeholder="Nhập lý do hoàn tiền" />
							</FormControl>
						</VStack>
					</ModalBody>
					<ModalFooter>
						<Button variant="ghost" mr={3} onClick={onRefundClose}>
							Đóng
						</Button>
						<Button colorScheme="orange" onClick={handleCreateRefund} isLoading={creatingRefund}>
							Hoàn tiền
						</Button>
					</ModalFooter>
				</ModalContent>
			</Modal>

			{/* Print Modal */}
			<Modal isOpen={isPrintOpen} onClose={onPrintClose} size="full">
				<ModalOverlay />
				<ModalContent>
					<ModalCloseButton />
					<ModalBody p={0}>
						{isPrintOpen && <OrderPrint orderId={id} printType={printType} onClose={onPrintClose} />}
					</ModalBody>
				</ModalContent>
			</Modal>
		</Box>
	);
};

export default OrderDetail;

