import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import {
	Box,
	Card,
	CardBody,
	Flex,
	HStack,
	Table,
	TableContainer,
	Tbody,
	Td,
	Text,
	Th,
	Thead,
	Tr,
} from '@chakra-ui/react';
import { FiBarChart2, FiFileText, FiShoppingBag, FiTag, FiUsers } from 'react-icons/fi';
import { getRevenueReport } from '../../api/reports';
import { getCashbookDashboard } from '../../api/finance';
import { getOrders, type OrderDto } from '../../api/orders';
import { getOrderStatusLabel, OrderStatusColors, type OrderStatusType } from '../../constants/orderStatus';
import DateInput from '../../components/DateInput';
import PageHeader from '../../components/ui/PageHeader';
import PageLoader from '../../components/ui/PageLoader';
import StatCard from '../../components/ui/StatCard';
import EmptyState from '../../components/ui/EmptyState';

const formatCurrency = (amount: number) =>
	new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(amount ?? 0);

const today = () => new Date().toISOString().split('T')[0];

// Đơn vãng lai (không có khách) được gom vào Guid.Empty trong báo cáo theo khách.
const EMPTY_GUID = '00000000-0000-0000-0000-000000000000';

const DayReport: React.FC = () => {
	const [date, setDate] = useState(today);
	const [loading, setLoading] = useState(false);
	const [loaded, setLoaded] = useState(false);
	const [stats, setStats] = useState({
		orderCount: 0,
		serviceCount: 0,
		customerCount: 0,
		// Tổng tiền thu = thanh toán đơn + thu khác (tiền thật vào quầy trong ngày).
		collected: null as number | null,
	});
	const [orders, setOrders] = useState<OrderDto[]>([]);

	const load = useCallback(async () => {
		if (!date) return;

		setLoading(true);
		try {
			const [report, cashbook, orderPage] = await Promise.all([
				getRevenueReport({
					dateFrom: date,
					dateTo: date,
					includeByService: true,
					includeByCustomer: true,
					includeDailyDetails: false,
				}),
				// Tổng tiền thu cần quyền xem thu/chi; không có quyền thì ẩn số, không lỗi trang.
				getCashbookDashboard({ dateFrom: date, dateTo: date }).catch(() => null),
				getOrders({ dateFrom: date, dateTo: date, limit: 200 }),
			]);

			setStats({
				orderCount: report?.totalOrders ?? 0,
				serviceCount: report?.revenueByService?.length ?? 0,
				customerCount:
					report?.revenueByCustomer?.filter((c) => c.partnerId !== EMPTY_GUID).length ?? 0,
				collected: cashbook ? cashbook.paymentIncome + cashbook.otherIncome : null,
			});
			setOrders(orderPage?.items ?? []);
			setLoaded(true);
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			setLoading(false);
		}
	}, [date]);

	useEffect(() => {
		void load();
		return undefined;
	}, [load]);

	const formatTime = (iso: string) =>
		new Date(iso).toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' });

	const hasOrders = orders.length > 0;
	const totalValue = useMemo(() => orders.reduce((sum, o) => sum + (o.totalAmount ?? 0), 0), [orders]);

	return (
		<Box w="100%">
			<PageHeader title="Báo cáo ngày" description="Số dịch vụ, số khách, tiền thu và đơn hàng trong ngày" />

			<Card mb={4}>
				<CardBody>
					<Flex gap={4} align="flex-end" flexWrap="wrap">
						<Box>
							<Text fontSize="sm" color="gray.600" mb={1}>
								Ngày
							</Text>
							<DateInput value={date} onChange={setDate} size="md" w="200px" />
						</Box>
						<HStack spacing={2}>
							<Text fontSize="sm" color="gray.500">
								Chọn ngày để xem lại báo cáo của ngày đó
							</Text>
						</HStack>
					</Flex>
				</CardBody>
			</Card>

			{loading && !loaded ? (
				<PageLoader label="Đang tính báo cáo ngày…" minH="360px" />
			) : (
				<>
					<Box
						display="grid"
						gridTemplateColumns={{ base: '1fr', sm: 'repeat(2, 1fr)', xl: 'repeat(4, 1fr)' }}
						gap={4}
						mb={4}
					>
						<StatCard label="Số đơn hàng" value={loaded ? stats.orderCount : '—'} icon={FiShoppingBag} color="blue.600" bg="blue.50" />
						<StatCard label="Số dịch vụ" value={loaded ? stats.serviceCount : '—'} icon={FiTag} color="purple.600" bg="purple.50" />
						<StatCard label="Số khách" value={loaded ? stats.customerCount : '—'} icon={FiUsers} color="teal.600" bg="teal.50" />
						<StatCard
							label="Tổng tiền thu trong ngày"
							value={stats.collected !== null ? formatCurrency(stats.collected) : '—'}
							icon={FiBarChart2}
							color="green.600"
							bg="green.50"
							emphasis
						/>
					</Box>

					<Card>
						<CardBody>
							<Flex justify="space-between" align="baseline" mb={4} flexWrap="wrap" gap={2}>
								<Text fontWeight={600} color="gray.800">
									Đơn hàng trong ngày ({orders.length})
								</Text>
								<Text fontSize="sm" color="gray.500" className="tabular-nums">
									Tổng giá trị (trước KM): <b>{formatCurrency(totalValue)}</b>
								</Text>
							</Flex>
							{!hasOrders ? (
								<EmptyState icon={<FiFileText />} title="Chưa có đơn hàng nào trong ngày này" />
							) : (
								<TableContainer maxH="560px" overflowY="auto">
									<Table size="sm" minW="max-content">
										<Thead position="sticky" top={0} zIndex={10}>
											<Tr>
												<Th>Mã đơn</Th>
												<Th>Giờ</Th>
												<Th>Khách hàng</Th>
												<Th isNumeric>Số món</Th>
												<Th isNumeric>Tổng tiền</Th>
												<Th isNumeric>Đã trả</Th>
												<Th isNumeric>Còn lại</Th>
												<Th>Trạng thái</Th>
											</Tr>
										</Thead>
										<Tbody>
											{orders.map((order) => (
												<Tr key={order.id} _hover={{ bg: 'gray.50' }}>
													<Td>
														<RouterLink to={`/app/orders/${order.id}`}>
															<Text fontSize="sm" fontWeight={600} color="blue.600">
																{order.code}
															</Text>
														</RouterLink>
													</Td>
													<Td fontSize="sm" color="gray.500">
														{formatTime(order.dateCreated)}
													</Td>
													<Td fontSize="sm">{order.partnerDisplayName || order.partnerName || 'Vãng lai'}</Td>
													<Td isNumeric fontSize="sm">
														{order.orderItemCount ?? order.orderItems?.length ?? 0}
													</Td>
													<Td isNumeric fontSize="sm" fontWeight={600} className="tabular-nums">
														{formatCurrency(order.totalAmount)}
													</Td>
													<Td isNumeric fontSize="sm" color="green.600" className="tabular-nums">
														{formatCurrency(order.paidAmount)}
													</Td>
													<Td
														isNumeric
														fontSize="sm"
														className="tabular-nums"
														color={(order.remainingAmount ?? 0) > 0 ? 'red.600' : 'gray.400'}
													>
														{formatCurrency(order.remainingAmount)}
													</Td>
													<Td>
														{(() => {
															const color = OrderStatusColors[order.status as OrderStatusType] ?? 'gray';
															return (
																<Box
																	fontSize="xs"
																	px={2}
																	py={0.5}
																	borderRadius="full"
																	display="inline-block"
																	color={`${color}.700`}
																	bg={`${color}.50`}
																	borderWidth="1px"
																	borderColor={`${color}.200`}
																>
																	{getOrderStatusLabel(order.status)}
																</Box>
															);
														})()}
													</Td>
												</Tr>
											))}
										</Tbody>
									</Table>
								</TableContainer>
							)}
						</CardBody>
					</Card>
				</>
			)}
		</Box>
	);
};

export default DayReport;
