import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { Box, Card, CardBody, Flex, Select, Text } from '@chakra-ui/react';
import { FiBarChart2 } from 'react-icons/fi';
import {
	Bar,
	BarChart,
	CartesianGrid,
	ResponsiveContainer,
	Tooltip,
	XAxis,
	YAxis,
} from 'recharts';
import { getRevenueReport } from '../../api/reports';
import { palette } from '../../constants/colors';
import PageHeader from '../../components/ui/PageHeader';
import PageLoader from '../../components/ui/PageLoader';
import StatCard from '../../components/ui/StatCard';
import EmptyState from '../../components/ui/EmptyState';

const formatCurrency = (amount: number) =>
	new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(amount ?? 0);

const formatCompactCurrency = (value: number) =>
	value >= 1_000_000 ? `${(value / 1_000_000).toFixed(1)}tr` : `${Math.round(value / 1000)}k`;

const MONTH_LABELS = ['T1', 'T2', 'T3', 'T4', 'T5', 'T6', 'T7', 'T8', 'T9', 'T10', 'T11', 'T12'];

const currentYear = new Date().getFullYear();
const YEAR_OPTIONS = Array.from({ length: 5 }, (_, i) => currentYear - i);

const MonthlyRevenue: React.FC = () => {
	const [year, setYear] = useState(currentYear);
	const [loading, setLoading] = useState(false);
	const [loaded, setLoaded] = useState(false);
	const [monthly, setMonthly] = useState<{ month: string; revenue: number }[]>([]);

	const load = useCallback(async () => {
		setLoading(true);
		try {
			// Lấy chi tiết theo ngày của cả năm rồi gom theo tháng ở client —
			// tái dùng endpoint revenue, không cần endpoint riêng cho báo cáo tháng.
			const report = await getRevenueReport({
				dateFrom: `${year}-01-01`,
				dateTo: `${year}-12-31`,
				includeByService: false,
				includeByCustomer: false,
				includeDailyDetails: true,
			});

			const totals = new Array(12).fill(0);
			for (const day of report?.dailyDetails ?? []) {
				totals[new Date(day.date).getMonth()] += day.revenue ?? 0;
			}
			setMonthly(MONTH_LABELS.map((month, i) => ({ month, revenue: totals[i] })));
			setLoaded(true);
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			setLoading(false);
		}
	}, [year]);

	useEffect(() => {
		void load();
		return undefined;
	}, [load]);

	const yearTotal = useMemo(() => monthly.reduce((sum, m) => sum + m.revenue, 0), [monthly]);
	const hasData = monthly.some((m) => m.revenue > 0);

	return (
		<Box w="100%">
			<PageHeader title="Danh thu tháng" description="Doanh thu theo từng tháng trong năm" />

			<Card mb={4}>
				<CardBody>
					<Flex gap={4} align="flex-end" flexWrap="wrap">
						<Box>
							<Text fontSize="sm" color="gray.600" mb={1}>
								Năm
							</Text>
							<Select value={year} onChange={(e) => setYear(Number(e.target.value))} w="140px">
								{YEAR_OPTIONS.map((y) => (
									<option key={y} value={y}>
										{y}
									</option>
								))}
							</Select>
						</Box>
					</Flex>
				</CardBody>
			</Card>

			{loading && !loaded ? (
				<PageLoader label="Đang tính doanh thu năm…" minH="360px" />
			) : (
				<>
					<Box
						display="grid"
						gridTemplateColumns={{ base: '1fr', sm: 'repeat(2, 1fr)' }}
						gap={4}
						mb={4}
					>
						<StatCard
							label={`Tổng doanh thu năm ${year}`}
							value={loaded ? formatCurrency(yearTotal) : '—'}
							icon={FiBarChart2}
							color="blue.600"
							bg="blue.50"
							emphasis
						/>
						<StatCard
							label="Trung bình mỗi tháng"
							value={loaded ? formatCurrency(yearTotal / 12) : '—'}
							icon={FiBarChart2}
							color="purple.600"
							bg="purple.50"
						/>
					</Box>

					<Card>
						<CardBody>
							<Text fontWeight={600} color="gray.800" mb={4}>
								Doanh thu theo tháng — năm {year}
							</Text>
							{!hasData ? (
								<EmptyState icon={<FiBarChart2 />} title="Chưa có doanh thu trong năm này" />
							) : (
								<Box h={{ base: '280px', md: '360px' }}>
									<ResponsiveContainer width="100%" height="100%">
										<BarChart data={monthly} margin={{ top: 8, right: 8, left: 0, bottom: 0 }}>
											<CartesianGrid strokeDasharray="3 3" vertical={false} stroke={palette.slate[200]} />
											<XAxis
												dataKey="month"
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
											/>
											<Tooltip
												formatter={(value: number) => [formatCurrency(value), 'Doanh thu (trước KM)']}
												cursor={{ fill: palette.slate[100] }}
												contentStyle={{ borderRadius: 8, borderColor: palette.slate[200], fontSize: 12 }}
											/>
											<Bar dataKey="revenue" fill={palette.blue[600]} name="Doanh thu (trước KM)" radius={[4, 4, 0, 0]} />
										</BarChart>
									</ResponsiveContainer>
								</Box>
							)}
						</CardBody>
					</Card>
				</>
			)}
		</Box>
	);
};

export default MonthlyRevenue;
