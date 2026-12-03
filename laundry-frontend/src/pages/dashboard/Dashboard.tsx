import React, { useCallback, useEffect, useState } from 'react';
import {
	Alert,
	AlertDescription,
	AlertIcon,
	Box,
	Button,
	Card,
	CardBody,
	Flex,
	Grid,
	GridItem,
	HStack,
	Icon,
	SimpleGrid,
	Text,
	VStack,
} from '@chakra-ui/react';
import {
	FiAlertTriangle,
	FiArrowRight,
	FiCheckCircle,
	FiClock,
	FiInbox,
	FiPlus,
	FiRefreshCw,
	FiTruck,
	FiUsers,
} from 'react-icons/fi';
import type { IconType } from 'react-icons';
import { palette } from '../../constants/colors';
import { useNavigate } from 'react-router-dom';
import {
	Area,
	AreaChart,
	CartesianGrid,
	ResponsiveContainer,
	Tooltip,
	XAxis,
	YAxis,
} from 'recharts';
import {
	getCountOrdersTodayByStatus,
	getDashboardStats,
	type DashboardStatsDto,
	type GetCountOrdersTodayByStatusDto,
} from '../../api/dashboard';
import { OrderStatus } from '../../constants/orderStatus';
import PageHeader from '../../components/ui/PageHeader';
import PageLoader from '../../components/ui/PageLoader';
import StatCard from '../../components/ui/StatCard';

const formatCurrency = (amount: number) =>
	new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(amount ?? 0);

const formatCompactCurrency = (value: number) =>
	value >= 1_000_000 ? `${(value / 1_000_000).toFixed(1)}tr` : `${Math.round(value / 1000)}k`;

const formatShortDate = (value: string) =>
	new Date(value).toLocaleDateString('vi-VN', { day: '2-digit', month: '2-digit' });

const formatFullDate = (value: string) => new Date(value).toLocaleDateString('vi-VN');

const todayLabel = new Date().toLocaleDateString('vi-VN', {
	weekday: 'long',
	day: '2-digit',
	month: '2-digit',
	year: 'numeric',
});

type StatusMeta = { label: string; icon: IconType; color: string; bg: string };

const STATUS_META: Record<string, StatusMeta> = {
	[OrderStatus.Received]: { label: 'Đã nhận đồ', icon: FiInbox, color: 'blue.600', bg: 'blue.50' },
	[OrderStatus.Processing]: { label: 'Đang giặt', icon: FiRefreshCw, color: 'orange.600', bg: 'orange.50' },
	[OrderStatus.Completed]: { label: 'Đã giặt xong', icon: FiCheckCircle, color: 'green.600', bg: 'green.50' },
	[OrderStatus.Delivered]: { label: 'Đã giao', icon: FiTruck, color: 'purple.600', bg: 'purple.50' },
};

// Fallback presentation-only khi API lỗi/chưa có dữ liệu: giữ nguyên layout + card hiển thị 0.
const EMPTY_STATS: DashboardStatsDto = {
	todayRevenue: 0,
	weekRevenue: 0,
	monthRevenue: 0,
	yearRevenue: 0,
	todayOrders: 0,
	weekOrders: 0,
	monthOrders: 0,
	yearOrders: 0,
	receivedOrders: 0,
	processingOrders: 0,
	completedOrders: 0,
	deliveredOrders: 0,
	totalDebt: 0,
	debtOrders: 0,
	topCustomers: [],
	dailyRevenues: [],
	overdueOrders: 0,
};

const StatusCard: React.FC<{ status: string; count: number }> = ({ status, count }) => {
	const meta = STATUS_META[status];
	if (!meta) return null;

	return (
		<Card>
			<CardBody py={4}>
				<HStack spacing={3}>
					<Flex align="center" justify="center" w={9} h={9} borderRadius="md" bg={meta.bg} color={meta.color} flexShrink={0}>
						<Icon as={meta.icon} boxSize={4} />
					</Flex>
					<Box minW={0}>
						<Text fontSize="xl" fontWeight={700} color="gray.900" lineHeight="1.2" className="tabular-nums">
							{count}
						</Text>
						<Text fontSize="xs" color="gray.500" noOfLines={1}>
							{meta.label}
						</Text>
					</Box>
				</HStack>
			</CardBody>
		</Card>
	);
};

const Dashboard: React.FC = () => {
	const [stats, setStats] = useState<DashboardStatsDto | null>(null);
	const [countOrdersToday, setCountOrdersToday] = useState<GetCountOrdersTodayByStatusDto[]>([]);
	const [loading, setLoading] = useState(true);
	const [error, setError] = useState(false);
	const navigate = useNavigate();

	const loadStats = useCallback(async () => {
		setLoading(true);
		setError(false);
		try {
			// Independent requests run in parallel to avoid a request waterfall.
			const [dashboardStats, ordersToday] = await Promise.all([
				getDashboardStats(),
				getCountOrdersTodayByStatus({
					dateFrom: new Date().toISOString(),
					dateTo: new Date().toISOString(),
				}),
			]);
			setStats(dashboardStats ?? null);
			setCountOrdersToday(ordersToday ?? []);
		} catch {
			// Error toast is handled by the http wrapper; this drives the inline state.
			setError(true);
		} finally {
			setLoading(false);
		}
	}, []);

	useEffect(() => {
		void loadStats();
	}, [loadStats]);

	const statusCounts = new Map((countOrdersToday ?? []).map((item) => [item.status, item.count]));

	// Chỉ khi lần tải đầu tiên chưa có dữ liệu mới hiện loader; lỗi/refresh giữ nguyên layout.
	if (loading && !stats) {
		return <PageLoader label="Đang tải tổng quan…" minH="60vh" />;
	}

	const data = stats ?? EMPTY_STATS;
	const topCustomers = data.topCustomers ?? [];
	const dailyRevenues = data.dailyRevenues ?? [];
	const maxRevenue = Math.max(1, ...dailyRevenues.map((d) => d.revenue));

	return (
		<Box w="100%">
			<PageHeader
				title="Tổng quan"
				description={todayLabel}
				actions={
					<>
						<Button leftIcon={<FiPlus />} colorScheme="blue" onClick={() => navigate('/app/orders/new')}>
							Tạo đơn hàng
						</Button>
						<Button variant="outline" leftIcon={<FiUsers />} onClick={() => navigate('/app/customers')}>
							Khách hàng
						</Button>
						{error && (
							<Button variant="ghost" leftIcon={<FiRefreshCw />} onClick={() => void loadStats()}>
								Thử lại
							</Button>
						)}
					</>
				}
			/>

			{data.overdueOrders > 0 && (
				<Alert status="warning" borderRadius="md" mb={5} alignItems="center" flexWrap="wrap" gap={2}>
					<AlertIcon />
					<AlertDescription flex="1" fontSize="sm">
						Có <strong>{data.overdueOrders}</strong> đơn hàng quá hạn cần xử lý.
					</AlertDescription>
					<Button
						size="xs"
						variant="ghost"
						colorScheme="orange"
						rightIcon={<FiArrowRight />}
						onClick={() => navigate('/app/orders?status=Completed')}
					>
						Xem ngay
					</Button>
				</Alert>
			)}

			{/* Today at a glance */}
			<SimpleGrid columns={{ base: 1, sm: 2, xl: 4 }} spacing={4} mb={5}>
				<StatCard
					label="Doanh thu hôm nay"
					value={formatCurrency(data.todayRevenue)}
					hint={`${data.todayOrders} đơn hàng`}
					icon={FiClock}
					color="blue.600"
					bg="blue.50"
					emphasis
				/>
				<StatCard
					label="Doanh thu tháng này"
					value={formatCurrency(data.monthRevenue)}
					hint={`${data.monthOrders} đơn hàng`}
					icon={FiCheckCircle}
					color="green.600"
					bg="green.50"
				/>
				<StatCard
					label="Tổng công nợ"
					value={formatCurrency(data.totalDebt)}
					hint={`${data.debtOrders} đơn còn nợ`}
					icon={FiAlertTriangle}
					color={data.totalDebt > 0 ? 'red.600' : 'gray.500'}
					bg={data.totalDebt > 0 ? 'red.50' : 'gray.50'}
				/>
				<StatCard
					label="Đơn quá hạn"
					value={data.overdueOrders}
					hint={data.overdueOrders > 0 ? 'Cần xử lý sớm' : 'Không có đơn quá hạn'}
					icon={FiAlertTriangle}
					color={data.overdueOrders > 0 ? 'orange.600' : 'green.600'}
					bg={data.overdueOrders > 0 ? 'orange.50' : 'green.50'}
				/>
			</SimpleGrid>

			{/* Order statuses today */}
			<Box mb={2}>
				<Text fontSize="sm" fontWeight={600} color="gray.500" textTransform="uppercase" letterSpacing="0.06em">
					Đơn hàng hôm nay
				</Text>
			</Box>
			<SimpleGrid columns={{ base: 2, lg: 4 }} spacing={4} mb={6}>
				{Object.values(OrderStatus).map((status) => (
					<StatusCard key={status} status={status} count={statusCounts.get(status) ?? 0} />
				))}
			</SimpleGrid>

			<Grid templateColumns={{ base: '1fr', lg: 'repeat(3, 1fr)' }} gap={4}>
				{/* Revenue chart */}
				<GridItem colSpan={{ base: 1, lg: 2 }}>
					<Card h="100%">
						<CardBody>
							<Flex justify="space-between" align="center" mb={1}>
								<Text fontWeight={600} color="gray.800">
									Doanh thu 7 ngày gần nhất
								</Text>
								<Text fontSize="sm" color="gray.400">
									{formatCurrency(data.weekRevenue)}
								</Text>
							</Flex>
							<Text fontSize="xs" color="gray.400" mb={4}>
								Đơn vị: VND
							</Text>
							{dailyRevenues.length === 0 ? (
								<Flex h="260px" align="center" justify="center">
									<Text color="gray.400" fontSize="sm">
										Chưa có dữ liệu doanh thu
									</Text>
								</Flex>
							) : (
								<Box h={{ base: '220px', md: '260px' }}>
									<ResponsiveContainer width="100%" height="100%">
										<AreaChart data={dailyRevenues} margin={{ top: 8, right: 8, left: 0, bottom: 0 }}>
											<defs>
												<linearGradient id="revenueFill" x1="0" y1="0" x2="0" y2="1">
													<stop offset="0%" stopColor={palette.blue[600]} stopOpacity={0.18} />
													<stop offset="100%" stopColor={palette.blue[600]} stopOpacity={0} />
												</linearGradient>
											</defs>
											<CartesianGrid strokeDasharray="3 3" vertical={false} stroke={palette.slate[200]} />
											<XAxis
												dataKey="date"
												tickFormatter={formatShortDate}
												tickLine={false}
												axisLine={false}
												tick={{ fill: palette.slate[400], fontSize: 12 }}
											/>
											<YAxis
												tickFormatter={formatCompactCurrency}
												tickLine={false}
												axisLine={false}
												width={48}
												tick={{ fill: palette.slate[400], fontSize: 12 }}
												domain={[0, Math.ceil(maxRevenue * 1.1)]}
											/>
											<Tooltip
												formatter={(value: number) => [formatCurrency(value), 'Doanh thu']}
												labelFormatter={formatFullDate}
												contentStyle={{ borderRadius: 8, borderColor: palette.slate[200], fontSize: 12 }}
											/>
											<Area
												type="monotone"
												dataKey="revenue"
												stroke={palette.blue[600]}
												strokeWidth={2}
												fill="url(#revenueFill)"
												name="Doanh thu"
											/>
										</AreaChart>
									</ResponsiveContainer>
								</Box>
							)}
						</CardBody>
					</Card>
				</GridItem>

				{/* Top customers */}
				<GridItem colSpan={1}>
					<Card h="100%">
						<CardBody>
							<Flex justify="space-between" align="center" mb={4}>
								<Text fontWeight={600} color="gray.800">
									Khách hàng nổi bật
								</Text>
								<Button size="xs" variant="link" colorScheme="blue" onClick={() => navigate('/app/customers')}>
									Tất cả
								</Button>
							</Flex>
							{topCustomers.length === 0 ? (
								<Flex h="220px" align="center" justify="center">
									<Text color="gray.400" fontSize="sm">
										Chưa có dữ liệu khách hàng
									</Text>
								</Flex>
							) : (
								<VStack align="stretch" spacing={1}>
									{topCustomers.slice(0, 6).map((customer, index) => (
										<HStack key={customer.partnerId} spacing={3} py={2}>
											<Flex
												align="center"
												justify="center"
												w={6}
												h={6}
												borderRadius="full"
												bg={index === 0 ? 'blue.600' : 'gray.100'}
												color={index === 0 ? 'white' : 'gray.600'}
												fontSize="xs"
												fontWeight={700}
												flexShrink={0}
											>
												{index + 1}
											</Flex>
											<Box minW={0} flex="1">
												<Text fontSize="sm" fontWeight={500} noOfLines={1} color="gray.800">
													{customer.partnerDisplayName || customer.partnerName}
												</Text>
												<Text fontSize="xs" color="gray.400">
													{customer.orderCount} đơn
												</Text>
											</Box>
											<Text fontSize="sm" fontWeight={600} color="gray.700" className="tabular-nums" whiteSpace="nowrap">
												{formatCurrency(customer.totalRevenue)}
											</Text>
										</HStack>
									))}
								</VStack>
							)}
						</CardBody>
					</Card>
				</GridItem>
			</Grid>
		</Box>
	);
};

export default Dashboard;
