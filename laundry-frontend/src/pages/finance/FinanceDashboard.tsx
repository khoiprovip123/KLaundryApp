import React, { useCallback, useEffect, useState } from 'react';
import { Box, Button, Flex, HStack, SimpleGrid, Text, VStack } from '@chakra-ui/react';
import { FiArrowDownCircle, FiArrowUpCircle, FiCreditCard, FiDollarSign, FiRotateCcw } from 'react-icons/fi';
import PageHeader from '../../components/ui/PageHeader';
import FinanceTabs from './FinanceTabs';
import StatCard from '../../components/ui/StatCard';
import { getCashbookDashboard, type CashbookDashboardDto } from '../../api/finance';
import { getPaymentMethodLabel } from '../../constants/paymentMethod';

const formatCurrency = (amount: number) =>
	new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(amount);

type RangeKey = 'today' | 'week' | 'month' | 'lastMonth';

const rangeFor = (key: RangeKey): { dateFrom: string; dateTo: string } => {
	const now = new Date();
	const day = (d: Date) => d.toISOString().slice(0, 10);
	if (key === 'today') return { dateFrom: day(now), dateTo: day(now) };
	if (key === 'week') {
		const from = new Date(now);
		from.setDate(now.getDate() - 6);
		return { dateFrom: day(from), dateTo: day(now) };
	}
	if (key === 'month') return { dateFrom: day(new Date(now.getFullYear(), now.getMonth(), 2)), dateTo: day(now) };
	// lastMonth
	const first = new Date(now.getFullYear(), now.getMonth() - 1, 2);
	const last = new Date(now.getFullYear(), now.getMonth(), 1);
	return { dateFrom: day(first), dateTo: day(last) };
};

// Fallback presentation-only khi API lỗi/chưa có dữ liệu — giữ nguyên layout và card.
const EMPTY_CASHBOOK: CashbookDashboardDto = {
	paymentIncome: 0,
	paymentCount: 0,
	otherIncome: 0,
	otherIncomeCount: 0,
	expenseTotal: 0,
	expenseCount: 0,
	refundTotal: 0,
	refundCount: 0,
	netFlow: 0,
	expenseByCategory: [],
	incomeByMethod: [],
};

const RANGE_LABELS: { key: RangeKey; label: string }[] = [
	{ key: 'today', label: 'Hôm nay' },
	{ key: 'week', label: '7 ngày' },
	{ key: 'month', label: 'Tháng này' },
	{ key: 'lastMonth', label: 'Tháng trước' },
];

const FinanceDashboard: React.FC = () => {
	const [range, setRange] = useState<RangeKey>('today');
	const [data, setData] = useState<CashbookDashboardDto | null>(null);
	const [loading, setLoading] = useState(false);

	const load = useCallback(async () => {
		setLoading(true);
		try {
			setData((await getCashbookDashboard(rangeFor(range))) ?? null);
		} catch {
			// toast đã xử lý ở http wrapper
		} finally {
			setLoading(false);
		}
	}, [range]);

	useEffect(() => {
		void load();
	}, [load]);

	// API lỗi/chưa có dữ liệu → hiển thị giá trị mặc định, giữ nguyên layout.
	const view = data ?? EMPTY_CASHBOOK;
	const expenseByCategory = view.expenseByCategory ?? [];
	const incomeByMethod = view.incomeByMethod ?? [];
	const expenseSum = expenseByCategory.reduce((s, c) => s + c.total, 0) || 1;
	const incomeSum = incomeByMethod.reduce((s, m) => s + m.total, 0) || 1;

	return (
		<Box w="100%" display="flex" flexDirection="column" gap={4}>
			<PageHeader
				title="Tổng quan thu/chi"
				description="Tiền thu từ đơn, thu khác, khoản chi và dòng tiền ròng theo thời gian"
				actions={
					<HStack spacing={1} flexWrap="wrap">
						{RANGE_LABELS.map((r) => (
							<Button
								key={r.key}
								size="sm"
								variant={range === r.key ? 'solid' : 'outline'}
								colorScheme={range === r.key ? 'blue' : 'gray'}
								onClick={() => setRange(r.key)}
							>
								{r.label}
							</Button>
						))}
					</HStack>
				}
			/>

			<FinanceTabs />
			{loading && !data && (
				<Text fontSize="sm" color="gray.400">
					Đang tải dữ liệu…
				</Text>
			)}
			<>
					<SimpleGrid columns={{ base: 1, sm: 2, lg: 4 }} spacing={4}>
						<StatCard
							label="Thu từ đơn hàng"
							value={formatCurrency(view.paymentIncome)}
							hint={`${view.paymentCount} giao dịch`}
							icon={FiCreditCard}
							color="green.600"
							bg="green.50"
						/>
						<StatCard
							label="Thu khác"
							value={formatCurrency(view.otherIncome)}
							hint={`${view.otherIncomeCount} giao dịch`}
							icon={FiDollarSign}
							color="teal.600"
							bg="teal.50"
						/>
						<StatCard
							label="Tổng chi"
							value={formatCurrency(view.expenseTotal)}
							hint={`${view.expenseCount} giao dịch`}
							icon={FiArrowUpCircle}
							color="orange.600"
							bg="orange.50"
						/>
						<StatCard
							label="Hoàn tiền"
							value={formatCurrency(view.refundTotal)}
							hint={`${view.refundCount} giao dịch`}
							icon={FiRotateCcw}
							color="red.600"
							bg="red.50"
						/>
					</SimpleGrid>

					<StatCard
						label="Dòng tiền ròng (thu − chi − hoàn)"
						value={
							<Text color={view.netFlow >= 0 ? 'green.600' : 'red.600'} fontWeight={700}>
								{formatCurrency(view.netFlow)}
							</Text>
						}
						hint="Không phải lợi nhuận — chưa tính giá vốn, khấu hao, công nợ"
						icon={FiArrowDownCircle}
						emphasis
					/>

					<SimpleGrid columns={{ base: 1, md: 2 }} spacing={4}>
						<Box borderWidth="1px" borderRadius="lg" p={4}>
							<Text fontWeight={700} mb={3}>
								Chi theo danh mục
							</Text>
							{expenseByCategory.length === 0 ? (
								<Text fontSize="sm" color="gray.400">
									Chưa có khoản chi trong kỳ
								</Text>
							) : (
								<VStack align="stretch" spacing={2}>
									{expenseByCategory.map((c) => (
										<VStack key={c.categoryId} align="stretch" spacing={1}>
											<Flex justify="space-between">
												<Text fontSize="sm" color="gray.600">
													{c.categoryName}{' '}
													<Text as="span" color="gray.400">
														({c.count})
													</Text>
												</Text>
												<Text fontSize="sm" fontWeight={600} className="tabular-nums">
													{formatCurrency(c.total)}
												</Text>
											</Flex>
											<Box h="6px" borderRadius="full" bg="gray.100" overflow="hidden">
												<Box h="100%" borderRadius="full" bg="orange.400" w={`${Math.max(2, (c.total / expenseSum) * 100)}%`} />
											</Box>
										</VStack>
									))}
								</VStack>
							)}
						</Box>
						<Box borderWidth="1px" borderRadius="lg" p={4}>
							<Text fontWeight={700} mb={3}>
								Thu theo phương thức
							</Text>
							{incomeByMethod.length === 0 ? (
								<Text fontSize="sm" color="gray.400">
									Chưa có tiền thu trong kỳ
								</Text>
							) : (
								<VStack align="stretch" spacing={2}>
									{incomeByMethod.map((m) => (
										<VStack key={m.paymentMethod} align="stretch" spacing={1}>
											<Flex justify="space-between">
												<Text fontSize="sm" color="gray.600">
													{getPaymentMethodLabel(m.paymentMethod)}{' '}
													<Text as="span" color="gray.400">
														({m.count})
													</Text>
												</Text>
												<Text fontSize="sm" fontWeight={600} className="tabular-nums">
													{formatCurrency(m.total)}
												</Text>
											</Flex>
											<Box h="6px" borderRadius="full" bg="gray.100" overflow="hidden">
												<Box h="100%" borderRadius="full" bg="green.400" w={`${Math.max(2, (m.total / incomeSum) * 100)}%`} />
											</Box>
										</VStack>
									))}
								</VStack>
							)}
						</Box>
					</SimpleGrid>
				</>
		</Box>
	);
};

export default FinanceDashboard;
