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
	Table,
	TableContainer,
	Tbody,
	Td,
	Text,
	Th,
	Thead,
	Tr,
} from '@chakra-ui/react';
import { FiBarChart2, FiFileText, FiRefreshCw } from 'react-icons/fi';
import {
	Bar,
	BarChart,
	CartesianGrid,
	ResponsiveContainer,
	Tooltip,
	XAxis,
	YAxis,
} from 'recharts';
import { getRevenueReport, type RevenueReportDto } from '../../api/reports';
import { exportRevenueToExcel } from '../../api/export';
import DateRangePicker from '../../components/DateRangePicker';
import PageHeader from '../../components/ui/PageHeader';
import PageLoader from '../../components/ui/PageLoader';
import StatCard from '../../components/ui/StatCard';
import EmptyState from '../../components/ui/EmptyState';
import { useToast } from '../../hooks/useToast';

const formatCurrency = (amount: number) =>
	new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(amount ?? 0);

const formatCompactCurrency = (value: number) =>
	value >= 1_000_000 ? `${(value / 1_000_000).toFixed(1)}tr` : `${Math.round(value / 1000)}k`;

const monthStart = () => {
	const date = new Date();
	date.setDate(1);
	return date.toISOString().split('T')[0];
};

const Reports: React.FC = () => {
	const [report, setReport] = useState<RevenueReportDto | null>(null);
	const [loading, setLoading] = useState(false);
	const [error, setError] = useState(false);
	const [dateFrom, setDateFrom] = useState(monthStart);
	const [dateTo, setDateTo] = useState(() => new Date().toISOString().split('T')[0]);
	const toast = useToast();

	const loadReport = useCallback(async () => {
		if (!dateFrom || !dateTo) return;

		setLoading(true);
		setError(false);
		try {
			const data = await getRevenueReport({
				dateFrom,
				dateTo,
				includeByService: true,
				includeByCustomer: true,
				includeDailyDetails: true,
			});
			setReport(data);
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
			setError(true);
		} finally {
			setLoading(false);
		}
	}, [dateFrom, dateTo]);

	useEffect(() => {
		void loadReport();
		return undefined;
	}, [loadReport]);

	const handleExport = async () => {
		if (!dateFrom || !dateTo) {
			toast({ status: 'warning', title: 'Vui lòng chọn khoảng thời gian', duration: 2000 });
			return;
		}

		try {
			await exportRevenueToExcel({
				dateFrom,
				dateTo,
				includeByService: true,
				includeByCustomer: true,
				includeDailyDetails: true,
			});
			toast({ status: 'success', title: 'Xuất Excel thành công', duration: 2000 });
		} catch (err: any) {
			// Toast error đã được xử lý tự động
		}
	};

	const averageOrderValue =
		report && report.totalOrders > 0 ? report.totalRevenue / report.totalOrders : 0;

	return (
		<Box w="100%">
			<PageHeader title="Báo cáo doanh thu" description="Doanh thu, công nợ và hiệu quả theo dịch vụ, khách hàng" />

			{/* Filters */}
			<Card mb={4}>
				<CardBody>
					<Flex gap={4} align="flex-end" flexWrap="wrap">
						<DateRangePicker
							dateFrom={dateFrom}
							dateTo={dateTo}
							onDateFromChange={setDateFrom}
							onDateToChange={setDateTo}
							labelFrom="Từ ngày"
							labelTo="Đến ngày"
							size="md"
							w="280px"
						/>
						<HStack spacing={2}>
							<Button colorScheme="blue" onClick={() => void loadReport()} isLoading={loading} leftIcon={<FiRefreshCw />}>
								Xem báo cáo
							</Button>
							<Button variant="outline" colorScheme="green" leftIcon={<FiFileText />} onClick={handleExport} isDisabled={!report}>
								Xuất Excel
							</Button>
						</HStack>
					</Flex>
				</CardBody>
			</Card>

			{loading ? (
				<PageLoader label="Đang tính báo cáo…" minH="360px" />
			) : error ? (
				<Alert status="error" borderRadius="md">
					<AlertIcon />
					<AlertDescription>Không thể tải báo cáo. Vui lòng thử lại.</AlertDescription>
				</Alert>
			) : !report ? (
				<Card>
					<CardBody>
						<EmptyState icon={<FiBarChart2 />} title="Chưa có dữ liệu" description="Chọn khoảng thời gian và nhấn “Xem báo cáo”." />
					</CardBody>
				</Card>
			) : (
				<>
					<SimpleGridStats
						revenue={report.totalRevenue}
						orders={report.totalOrders}
						debt={report.totalDebt}
						averageOrderValue={averageOrderValue}
					/>

					{/* Daily revenue chart */}
					<Card mb={4}>
						<CardBody>
							<Text fontWeight={600} color="gray.800" mb={4}>
								Doanh thu theo ngày
							</Text>
							{report.dailyDetails.length === 0 ? (
								<EmptyState icon={<FiBarChart2 />} title="Chưa có dữ liệu trong khoảng thời gian này" />
							) : (
								<Box h={{ base: '240px', md: '300px' }}>
									<ResponsiveContainer width="100%" height="100%">
										<BarChart data={report.dailyDetails} margin={{ top: 8, right: 8, left: 0, bottom: 0 }}>
											<CartesianGrid strokeDasharray="3 3" vertical={false} stroke="#E2E8F0" />
											<XAxis
												dataKey="date"
												tickFormatter={(value) =>
													new Date(value).toLocaleDateString('vi-VN', { day: '2-digit', month: '2-digit' })
												}
												tickLine={false}
												axisLine={false}
												tick={{ fill: '#94A3B8', fontSize: 12 }}
											/>
											<YAxis
												tickFormatter={formatCompactCurrency}
												tickLine={false}
												axisLine={false}
												width={48}
												tick={{ fill: '#94A3B8', fontSize: 12 }}
											/>
											<Tooltip
												formatter={(value: number) => [formatCurrency(value), 'Doanh thu']}
												labelFormatter={(value) => new Date(value).toLocaleDateString('vi-VN')}
												contentStyle={{ borderRadius: 8, borderColor: '#E2E8F0', fontSize: 12 }}
											/>
											<Bar dataKey="revenue" fill="#2563EB" name="Doanh thu" radius={[4, 4, 0, 0]} />
										</BarChart>
									</ResponsiveContainer>
								</Box>
							)}
						</CardBody>
					</Card>

					<Grid templateColumns={{ base: '1fr', xl: 'repeat(2, 1fr)' }} gap={4}>
						<GridItem>
							<Card h="100%">
								<CardBody>
									<Text fontWeight={600} color="gray.800" mb={4}>
										Doanh thu theo dịch vụ
									</Text>
									{report.revenueByService.length === 0 ? (
										<EmptyState title="Chưa có dữ liệu" />
									) : (
										<TableContainer>
											<Table size="sm">
												<Thead>
													<Tr>
														<Th>Dịch vụ</Th>
														<Th isNumeric>Doanh thu</Th>
														<Th isNumeric>Số lượng</Th>
														<Th isNumeric>Số đơn</Th>
													</Tr>
												</Thead>
												<Tbody>
													{report.revenueByService.map((item) => (
														<Tr key={item.serviceId}>
															<Td fontSize="sm">{item.serviceName}</Td>
															<Td isNumeric fontSize="sm" fontWeight={600} className="tabular-nums">
																{formatCurrency(item.revenue)}
															</Td>
															<Td isNumeric fontSize="sm">
																{item.quantity}
															</Td>
															<Td isNumeric fontSize="sm">
																{item.orderCount}
															</Td>
														</Tr>
													))}
												</Tbody>
											</Table>
										</TableContainer>
									)}
								</CardBody>
							</Card>
						</GridItem>

						<GridItem>
							<Card h="100%">
								<CardBody>
									<Text fontWeight={600} color="gray.800" mb={4}>
										Doanh thu theo khách hàng
									</Text>
									{report.revenueByCustomer.length === 0 ? (
										<EmptyState title="Chưa có dữ liệu" />
									) : (
										<TableContainer maxH="400px" overflowY="auto">
											<Table size="sm">
												<Thead position="sticky" top={0} zIndex={10}>
													<Tr>
														<Th>Khách hàng</Th>
														<Th isNumeric>Doanh thu</Th>
														<Th isNumeric>Đã trả</Th>
														<Th isNumeric>Công nợ</Th>
													</Tr>
												</Thead>
												<Tbody>
													{report.revenueByCustomer.map((item) => (
														<Tr key={item.partnerId}>
															<Td fontSize="sm">{item.partnerDisplayName || item.partnerName}</Td>
															<Td isNumeric fontSize="sm" fontWeight={600} className="tabular-nums">
																{formatCurrency(item.revenue)}
															</Td>
															<Td isNumeric fontSize="sm" color="green.600" className="tabular-nums">
																{formatCurrency(item.paidAmount)}
															</Td>
															<Td
																isNumeric
																fontSize="sm"
																className="tabular-nums"
																color={item.debtAmount > 0 ? 'red.600' : 'gray.500'}
															>
																{formatCurrency(item.debtAmount)}
															</Td>
														</Tr>
													))}
												</Tbody>
											</Table>
										</TableContainer>
									)}
								</CardBody>
							</Card>
						</GridItem>
					</Grid>
				</>
			)}
		</Box>
	);
};

// KPI row extracted to keep the main render readable; it is a top-level component,
// not redefined on every render.
const SimpleGridStats: React.FC<{
	revenue: number;
	orders: number;
	debt: number;
	averageOrderValue: number;
}> = ({ revenue, orders, debt, averageOrderValue }) => (
	<Grid templateColumns={{ base: '1fr', sm: 'repeat(2, 1fr)', xl: 'repeat(4, 1fr)' }} gap={4} mb={4}>
		<StatCard label="Tổng doanh thu" value={formatCurrency(revenue)} icon={FiBarChart2} color="blue.600" bg="blue.50" emphasis />
		<StatCard label="Tổng đơn hàng" value={orders} icon={FiFileText} color="green.600" bg="green.50" />
		<StatCard
			label="Tổng công nợ"
			value={formatCurrency(debt)}
			icon={FiBarChart2}
			color={debt > 0 ? 'orange.600' : 'gray.500'}
			bg={debt > 0 ? 'orange.50' : 'gray.50'}
		/>
		<StatCard label="Giá trị TB / đơn" value={formatCurrency(averageOrderValue)} icon={FiFileText} color="purple.600" bg="purple.50" />
	</Grid>
);

export default Reports;
