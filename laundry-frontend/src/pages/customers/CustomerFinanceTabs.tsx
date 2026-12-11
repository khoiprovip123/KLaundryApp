import React, { useEffect, useState } from 'react';
import {
	Badge,
	Box,
	Button,
	Flex,
	FormControl,
	FormLabel,
	HStack,
	Input,
	Modal,
	ModalBody,
	ModalCloseButton,
	ModalContent,
	ModalFooter,
	ModalHeader,
	ModalOverlay,
	Progress,
	SimpleGrid,
	TabPanel,
	Table,
	TableContainer,
	Tbody,
	Td,
	Text,
	Th,
	Thead,
	Tr,
	useDisclosure,
	VStack,
} from '@chakra-ui/react';
import { useNavigate } from 'react-router-dom';
import { ProtectedButton } from '../../components/ProtectedButton';
import { useToast } from '../../hooks/useToast';
import {
	adjustLoyalty,
	getCustomerLoyalty,
	getLoyaltyTransactions,
	redeemPoints,
	type CustomerLoyaltyDto,
	type LoyaltyTransactionDto,
} from '../../api/loyalty';
import { getCustomerProgress, type PromotionProgressDto } from '../../api/loyalty';
import type { CustomerRewardDto } from '../../api/promotions';
import { getCustomerDebt, getRefunds, type CustomerDebtDto, type RefundDto } from '../../api/finance';
import { getPayments, type PaymentDto } from '../../api/payments';
import { Permissions } from '../../constants/permissions';
import { getPaymentMethodLabel } from '../../constants/paymentMethod';
import { getOrderStatusLabel, getOrderStatusColor } from '../../constants/orderStatus';

const formatCurrency = (amount: number) =>
	new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(amount);
const formatDate = (iso?: string | null) => (iso ? new Date(iso).toLocaleDateString('vi-VN') : '—');

const TX_TYPE_LABELS: Record<string, string> = {
	earn_wash: 'Cộng lượt giặt',
	earn_points: 'Cộng điểm',
	redeem_points: 'Đổi điểm',
	adjust: 'Điều chỉnh',
	reversal: 'Đảo giao dịch',
};

const REWARD_TYPE_LABELS: Record<string, string> = {
	percent_off: 'Giảm %',
	fixed_amount_off: 'Giảm tiền',
	free_service: 'Miễn phí dịch vụ',
	points: 'Điểm',
	voucher: 'Voucher',
};

export const DebtTab: React.FC<{ partnerId: string }> = ({ partnerId }) => {
	const navigate = useNavigate();
	const [debt, setDebt] = useState<CustomerDebtDto | null>(null);
	const [payments, setPayments] = useState<PaymentDto[]>([]);
	const [refunds, setRefunds] = useState<RefundDto[]>([]);

	useEffect(() => {
		void getCustomerDebt(partnerId).then((d) => setDebt(d ? { ...d, outstandingOrders: d.outstandingOrders ?? [] } : null)).catch(() => setDebt(null));
		void getPayments({ partnerId, limit: 50 }).then((r) => setPayments(Array.isArray(r) ? r : [])).catch(() => setPayments([]));
		void getRefunds({ partnerId, limit: 50 }).then((r) => setRefunds(r.items ?? [])).catch(() => setRefunds([]));
	}, [partnerId]);

	if (!debt) return <Text fontSize="sm" color="gray.400">Chưa có dữ liệu công nợ</Text>;

	return (
		<VStack align="stretch" spacing={6}>
			<SimpleGrid columns={{ base: 2, md: 4 }} spacing={4}>
				<Box borderWidth="1px" borderRadius="md" p={3}>
					<Text fontSize="xs" color="gray.500">Tổng đơn (sau giảm giá)</Text>
					<Text fontWeight={700}>{formatCurrency(debt.totalOrderValue)}</Text>
				</Box>
				<Box borderWidth="1px" borderRadius="md" p={3}>
					<Text fontSize="xs" color="gray.500">Đã thu</Text>
					<Text fontWeight={700} color="green.600">{formatCurrency(debt.totalPaid)}</Text>
				</Box>
				<Box borderWidth="1px" borderRadius="md" p={3}>
					<Text fontSize="xs" color="gray.500">Đã hoàn</Text>
					<Text fontWeight={700} color="orange.600">{formatCurrency(debt.totalRefunded)}</Text>
				</Box>
				<Box borderWidth="1px" borderRadius="md" p={3} bg={debt.outstanding > 0 ? 'red.50' : 'green.50'}>
					<Text fontSize="xs" color="gray.500">Còn phải thu</Text>
					<Text fontWeight={700} color={debt.outstanding > 0 ? 'red.600' : 'green.600'}>{formatCurrency(debt.outstanding)}</Text>
				</Box>
			</SimpleGrid>

			<Box>
				<Text fontWeight={700} mb={2}>Đơn còn nợ ({debt.outstandingOrders.length})</Text>
				{debt.outstandingOrders.length === 0 ? (
					<Text fontSize="sm" color="gray.400">Không có đơn còn nợ</Text>
				) : (
					<TableContainer>
						<Table size="sm" minW="max-content">
							<Thead>
								<Tr>
									<Th>Mã đơn</Th>
									<Th>Ngày</Th>
									<Th isNumeric>Giá trị</Th>
									<Th isNumeric>Đã thu</Th>
									<Th isNumeric>Còn nợ</Th>
									<Th>Trạng thái</Th>
								</Tr>
							</Thead>
							<Tbody>
								{debt.outstandingOrders.map((o) => (
									<Tr key={o.orderId}>
										<Td>
											<Button variant="link" colorScheme="blue" onClick={() => navigate(`/app/orders/${o.orderId}`)} fontWeight={600}>
												{o.orderCode}
											</Button>
										</Td>
										<Td fontSize="sm">{formatDate(o.dateCreated)}</Td>
										<Td isNumeric fontSize="sm">{formatCurrency(o.netTotal)}</Td>
										<Td isNumeric fontSize="sm">{formatCurrency(o.paidAmount)}</Td>
										<Td isNumeric fontSize="sm" fontWeight={700} color="red.500">{formatCurrency(o.residual)}</Td>
										<Td>
											<Badge colorScheme={getOrderStatusColor(o.status ?? '')}>{getOrderStatusLabel(o.status ?? '')}</Badge>
										</Td>
									</Tr>
								))}
							</Tbody>
						</Table>
					</TableContainer>
				)}
			</Box>

			<Box>
				<Text fontWeight={700} mb={2}>Lịch sử thanh toán</Text>
				{payments.length === 0 ? (
					<Text fontSize="sm" color="gray.400">Chưa có thanh toán</Text>
				) : (
					<VStack align="stretch" spacing={1}>
						{payments.map((p) => (
							<Flex
								key={p.id}
								justify="space-between"
								fontSize="sm"
								_hover={{ bg: 'gray.50' }}
								px={2}
								py={1}
								opacity={p.status === 'cancelled' ? 0.5 : 1}
							>
								<Text color="gray.600">
									{formatDate(p.paymentDate)} · {p.paymentCode} · {getPaymentMethodLabel(p.paymentMethod)}
									{p.status === 'cancelled' ? ' · Đã hủy' : ''}
									{p.note ? ` · ${p.note}` : ''}
								</Text>
								<Text fontWeight={600} color="green.600" className="tabular-nums">+{formatCurrency(p.amount)}</Text>
							</Flex>
						))}
					</VStack>
				)}
			</Box>

			{refunds.length > 0 && (
				<Box>
					<Text fontWeight={700} mb={2}>Lịch sử hoàn tiền</Text>
					<VStack align="stretch" spacing={1}>
						{refunds.map((r) => (
							<Flex key={r.id} justify="space-between" fontSize="sm" px={2} py={1} opacity={r.status === 'cancelled' ? 0.5 : 1}>
								<Text color="gray.600">
									{formatDate(r.refundDate)} · {r.refundCode} · Đơn {r.orderCode}
									{r.reason ? ` · ${r.reason}` : ''}
								</Text>
								<Text fontWeight={600} color="red.500" className="tabular-nums">−{formatCurrency(r.amount)}</Text>
							</Flex>
						))}
					</VStack>
				</Box>
			)}
		</VStack>
	);
};

export const LoyaltyTab: React.FC<{ partnerId: string }> = ({ partnerId }) => {
	const toast = useToast();
	const [loyalty, setLoyalty] = useState<CustomerLoyaltyDto | null>(null);
	const [progress, setProgress] = useState<PromotionProgressDto[]>([]);
	const [transactions, setTransactions] = useState<LoyaltyTransactionDto[]>([]);
	const { isOpen: isAdjustOpen, onOpen: onAdjustOpen, onClose: onAdjustClose } = useDisclosure();
	const { isOpen: isRedeemOpen, onOpen: onRedeemOpen, onClose: onRedeemClose } = useDisclosure();
	const [adjustForm, setAdjustForm] = useState({ pointsDelta: '', washDelta: '', reason: '' });
	const [redeemPoints_, setRedeemPoints] = useState('');
	const [saving, setSaving] = useState(false);

	const load = () => {
		void getCustomerLoyalty(partnerId).then(setLoyalty).catch(() => setLoyalty(null));
		void getCustomerProgress(partnerId).then(setProgress).catch(() => setProgress([]));
		void getLoyaltyTransactions(partnerId, 50).then((r) => setTransactions(r.items ?? [])).catch(() => setTransactions([]));
	};

	useEffect(load, [partnerId]);

	const submitAdjust = async () => {
		const points = parseInt(adjustForm.pointsDelta || '0', 10) || 0;
		const wash = parseInt(adjustForm.washDelta || '0', 10) || 0;
		if ((points === 0 && wash === 0) || !adjustForm.reason.trim()) {
			toast({ status: 'error', title: 'Nhập số điểm/lượt và lý do' });
			return;
		}
		setSaving(true);
		try {
			await adjustLoyalty(partnerId, { pointsDelta: points, washDelta: wash, reason: adjustForm.reason.trim() });
			toast({ status: 'success', title: 'Đã điều chỉnh' });
			onAdjustClose();
			setAdjustForm({ pointsDelta: '', washDelta: '', reason: '' });
			load();
		} catch {
			// handled
		} finally {
			setSaving(false);
		}
	};

	const submitRedeem = async () => {
		const pts = parseInt(redeemPoints_ || '0', 10) || 0;
		if (pts <= 0) {
			toast({ status: 'error', title: 'Nhập số điểm muốn đổi' });
			return;
		}
		setSaving(true);
		try {
			await redeemPoints(partnerId, pts);
			toast({ status: 'success', title: 'Đã đổi điểm lấy voucher' });
			onRedeemClose();
			setRedeemPoints('');
			load();
		} catch {
			// handled
		} finally {
			setSaving(false);
		}
	};

	const rewards: CustomerRewardDto[] = loyalty?.availableRewards ?? [];

	return (
		<VStack align="stretch" spacing={6}>
			<SimpleGrid columns={{ base: 2, md: 3 }} spacing={4}>
				<Box borderWidth="1px" borderRadius="md" p={3}>
					<Text fontSize="xs" color="gray.500">Lượt giặt tích lũy</Text>
					<Text fontWeight={700}>{loyalty?.washCount ?? 0}</Text>
				</Box>
				<Box borderWidth="1px" borderRadius="md" p={3}>
					<Text fontSize="xs" color="gray.500">Điểm khả dụng</Text>
					<Text fontWeight={700} color="blue.600">{loyalty?.pointsBalance ?? 0}</Text>
					{loyalty?.program && (
						<Text fontSize="xs" color="gray.400">1 điểm = {formatCurrency(loyalty.program.pointValue)} khi đổi</Text>
					)}
				</Box>
				<Box borderWidth="1px" borderRadius="md" p={3}>
					<Text fontSize="xs" color="gray.500">Voucher/phần thưởng đang có</Text>
					<Text fontWeight={700}>{rewards.length}</Text>
				</Box>
			</SimpleGrid>

			<HStack spacing={2} flexWrap="wrap">
				<ProtectedButton permission={Permissions.Loyalty_Adjust} size="sm" variant="outline" onClick={onAdjustOpen}>
					Điều chỉnh (lý do bắt buộc)
				</ProtectedButton>
				<ProtectedButton permission={Permissions.Rewards_Redeem} size="sm" colorScheme="blue" onClick={onRedeemOpen}>
					Đổi điểm lấy voucher
				</ProtectedButton>
			</HStack>

			{progress.length > 0 && (
				<Box>
					<Text fontWeight={700} mb={3}>Tiến trình chương trình</Text>
					<VStack align="stretch" spacing={3}>
						{progress.map((p) => {
							const pct = Math.min(100, p.targetValue > 0 ? (p.currentValue / p.targetValue) * 100 : 0);
							return (
								<Box key={p.promotionId} borderWidth="1px" borderRadius="md" p={3}>
									<Flex justify="space-between" mb={1}>
										<Text fontSize="sm" fontWeight={600}>{p.promotionName}</Text>
										<Text fontSize="xs" color="gray.500" className="tabular-nums">
											{p.conditionType === 'spend_amount' ? formatCurrency(p.currentValue) : p.currentValue} / {p.conditionType === 'spend_amount' ? formatCurrency(p.targetValue) : p.targetValue}
										</Text>
									</Flex>
									<Progress value={pct} size="sm" colorScheme="blue" borderRadius="full" />
								</Box>
							);
						})}
					</VStack>
				</Box>
			)}

			<Box>
				<Text fontWeight={700} mb={2}>Voucher &amp; phần thưởng khả dụng</Text>
				{rewards.length === 0 ? (
					<Text fontSize="sm" color="gray.400">Chưa có phần thưởng nào</Text>
				) : (
					<VStack align="stretch" spacing={2}>
						{rewards.map((r) => (
							<Flex key={r.id} borderWidth="1px" borderRadius="md" p={3} justify="space-between" align="center">
								<Box>
									<Text fontSize="sm" fontWeight={600}>
										{r.code} · {REWARD_TYPE_LABELS[r.rewardType] ?? r.rewardType}
										{r.rewardType === 'percent_off' && ` ${r.rewardValue}%`}
										{(r.rewardType === 'voucher' || r.rewardType === 'fixed_amount_off') && ` ${formatCurrency(r.rewardValue)}`}
										{r.rewardType === 'free_service' && ` ${r.freeServiceName ?? ''}${r.freeMaxWeight ? ` ≤${r.freeMaxWeight}kg` : ''}`}
									</Text>
									<Text fontSize="xs" color="gray.400">
										{r.promotionName ?? r.note ?? ''} · Hết hạn {formatDate(r.expiresAt)}
									</Text>
								</Box>
								<Badge colorScheme="green">Khả dụng</Badge>
							</Flex>
						))}
					</VStack>
				)}
			</Box>

			<Box>
				<Text fontWeight={700} mb={2}>Lịch sử tích lũy</Text>
				{transactions.length === 0 ? (
					<Text fontSize="sm" color="gray.400">Chưa có giao dịch tích lũy</Text>
				) : (
					<VStack align="stretch" spacing={1}>
						{transactions.map((t) => (
							<Flex key={t.id} justify="space-between" fontSize="sm" px={2} py={1}>
								<Text color="gray.600">
									{formatDate(t.dateCreated)} · {TX_TYPE_LABELS[t.type] ?? t.type}
									{t.reason ? ` · ${t.reason}` : ''}
								</Text>
								<HStack spacing={3} className="tabular-nums">
									{t.pointsDelta !== 0 && (
										<Text fontWeight={600} color={t.pointsDelta > 0 ? 'green.600' : 'red.500'}>
											{t.pointsDelta > 0 ? '+' : ''}{t.pointsDelta} điểm
										</Text>
									)}
									{t.washDelta !== 0 && (
										<Text fontWeight={600} color={t.washDelta > 0 ? 'green.600' : 'red.500'}>
											{t.washDelta > 0 ? '+' : ''}{t.washDelta} lượt
										</Text>
									)}
								</HStack>
							</Flex>
						))}
					</VStack>
				)}
			</Box>

			<Modal isOpen={isAdjustOpen} onClose={onAdjustClose} size="sm">
				<ModalOverlay />
				<ModalContent>
					<ModalHeader>Điều chỉnh tích lũy</ModalHeader>
					<ModalCloseButton />
					<ModalBody>
						<VStack spacing={3} align="stretch">
							<FormControl>
								<FormLabel>Điểm (âm để trừ)</FormLabel>
								<Input value={adjustForm.pointsDelta} onChange={(e) => setAdjustForm((s) => ({ ...s, pointsDelta: e.target.value.replace(/[^\d-]/g, '') }))} placeholder="Nhập điểm" />
							</FormControl>
							<FormControl>
								<FormLabel>Lượt giặt (âm để trừ)</FormLabel>
								<Input value={adjustForm.washDelta} onChange={(e) => setAdjustForm((s) => ({ ...s, washDelta: e.target.value.replace(/[^\d-]/g, '') }))} placeholder="Nhập lượt giặt" />
							</FormControl>
							<FormControl isRequired>
								<FormLabel>Lý do</FormLabel>
								<Input value={adjustForm.reason} onChange={(e) => setAdjustForm((s) => ({ ...s, reason: e.target.value }))} placeholder="Nhập lý do" />
							</FormControl>
						</VStack>
					</ModalBody>
					<ModalFooter>
						<Button variant="ghost" mr={3} onClick={onAdjustClose}>Đóng</Button>
						<Button colorScheme="blue" onClick={submitAdjust} isLoading={saving}>Lưu</Button>
					</ModalFooter>
				</ModalContent>
			</Modal>

			<Modal isOpen={isRedeemOpen} onClose={onRedeemClose} size="sm">
				<ModalOverlay />
				<ModalContent>
					<ModalHeader>Đổi điểm lấy voucher</ModalHeader>
					<ModalCloseButton />
					<ModalBody>
						<VStack spacing={3} align="stretch">
							<Text fontSize="sm">Khả dụng: <strong>{loyalty?.pointsBalance ?? 0} điểm</strong></Text>
							<FormControl isRequired>
								<FormLabel>Số điểm đổi</FormLabel>
								<Input inputMode="numeric" value={redeemPoints_} onChange={(e) => setRedeemPoints(e.target.value.replace(/\D/g, ''))} />
							</FormControl>
							{loyalty?.program && parseInt(redeemPoints_ || '0', 10) > 0 && (
								<Text fontSize="sm" color="gray.600">
									Voucher giá trị:{' '}
									<strong>{formatCurrency(parseInt(redeemPoints_, 10) * loyalty.program.pointValue)}</strong>
								</Text>
							)}
						</VStack>
					</ModalBody>
					<ModalFooter>
						<Button variant="ghost" mr={3} onClick={onRedeemClose}>Đóng</Button>
						<Button colorScheme="blue" onClick={submitRedeem} isLoading={saving}>Đổi</Button>
					</ModalFooter>
				</ModalContent>
			</Modal>
		</VStack>
	);
};

export { TabPanel };
