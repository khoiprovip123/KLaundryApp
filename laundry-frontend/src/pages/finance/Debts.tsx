import React, { useEffect, useState } from 'react';
import { Box, Button, Card, Flex, Text } from '@chakra-ui/react';
import { FiUsers } from 'react-icons/fi';
import { useNavigate } from 'react-router-dom';
import PageHeader from '../../components/ui/PageHeader';
import SearchInput from '../../components/SearchInput';
import FinanceTabs from './FinanceTabs';
import EmptyState from '../../components/ui/EmptyState';
import DataTable from '../../components/ui/DataTable';
import Pagination from '../../components/ui/Pagination';
import { getDebtors, type CustomerDebtDto } from '../../api/finance';

const formatCurrency = (amount: number) =>
	new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(amount);

const Debts: React.FC = () => {
	const navigate = useNavigate();
	const [items, setItems] = useState<CustomerDebtDto[]>([]);
	const [total, setTotal] = useState(0);
	const [offset, setOffset] = useState(0);
	const [pageSize, setPageSize] = useState(20);
	const [search, setSearch] = useState('');
	const [loading, setLoading] = useState(false);

	const load = async () => {
		setLoading(true);
		try {
			const [rows, totalCount] = await getDebtors({ limit: pageSize, offset, search: search || undefined });
			setItems(rows);
			setTotal(totalCount);
		} catch {
			// handled
		} finally {
			setLoading(false);
		}
	};

	useEffect(() => {
		void load();
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [offset, pageSize, search]);

	return (
		<Box w="100%" display="flex" flexDirection="column">
			<PageHeader
				title="Công nợ khách hàng"
				description="Khách còn phải thu (đơn chưa trả đủ, sau giảm giá và hoàn tiền)"
				actions={
					<SearchInput
						value={search}
						onChange={(v) => {
							setOffset(0);
							setSearch(v);
						}}
						placeholder="Tên, mã hoặc SĐT khách..."
						debounceMs={300}
					/>
				}
			/>

			<FinanceTabs />
			<Card overflow="hidden" display="flex" flexDirection="column" flex={{ md: '1' }} minH="0">
				<DataTable
					items={items}
					rowKey={(d) => d.partnerId}
					loading={loading}
					columns={[
						{
							key: 'name',
							header: 'Khách hàng',
							render: (d) => (
								<Text fontSize="sm" fontWeight={600}>
									{d.partnerName}{' '}
									<Text as="span" color="gray.400" fontSize="xs">
										[{d.partnerRef}]
									</Text>
								</Text>
							),
						},
						{
							key: 'phone',
							header: 'Điện thoại',
							render: (d) => (
								<Text fontSize="sm" color="gray.500">
									{d.phone || '—'}
								</Text>
							),
						},
						{
							key: 'total',
							header: 'Tổng đơn (sau giảm giá)',
							isNumeric: true,
							render: (d) => (
								<Text fontSize="sm" className="tabular-nums">
									{formatCurrency(d.totalOrderValue)}
								</Text>
							),
						},
						{
							key: 'paid',
							header: 'Đã thu',
							isNumeric: true,
							render: (d) => (
								<Text fontSize="sm" className="tabular-nums">
									{formatCurrency(d.totalPaid)}
								</Text>
							),
						},
						{
							key: 'refunded',
							header: 'Đã hoàn',
							isNumeric: true,
							render: (d) => (
								<Text fontSize="sm" className="tabular-nums">
									{formatCurrency(d.totalRefunded)}
								</Text>
							),
						},
						{
							key: 'outstanding',
							header: 'Còn phải thu',
							isNumeric: true,
							render: (d) => (
								<Text fontSize="sm" fontWeight={700} color="red.600" className="tabular-nums">
									{formatCurrency(d.outstanding)}
								</Text>
							),
						},
						{
							key: 'actions',
							header: '',
							isNumeric: true,
							isActions: true,
							render: (d) => (
								<Button size="sm" variant="outline" onClick={() => navigate(`/app/customers/${d.partnerId}`)}>
									Chi tiết
								</Button>
							),
						},
					]}
					renderMobileCard={(d) => (
						<>
							<Flex justify="space-between" align="flex-start">
								<Box minW={0}>
									<Text fontSize="sm" fontWeight={700} noOfLines={1}>
										{d.partnerName} [{d.partnerRef}]
									</Text>
									<Text fontSize="xs" color="gray.400">
										Đơn {formatCurrency(d.totalOrderValue)} · Đã thu {formatCurrency(d.totalPaid)}
									</Text>
								</Box>
								<Text fontSize="sm" fontWeight={700} color="red.600" whiteSpace="nowrap" className="tabular-nums">
									{formatCurrency(d.outstanding)}
								</Text>
							</Flex>
							<Button size="sm" variant="outline" mt={2} w="100%" onClick={() => navigate(`/app/customers/${d.partnerId}`)}>
								Xem chi tiết &amp; thu tiền
							</Button>
						</>
					)}
					empty={<EmptyState icon={<FiUsers />} title="Không có công nợ" description="Tất cả khách đã thanh toán đủ. Tuyệt vời!" />}
				/>

				<Pagination
					totalItems={total}
					pageSize={pageSize}
					offset={offset}
					onPageChange={(page) => setOffset((page - 1) * pageSize)}
					onPageSizeChange={(size) => {
						setPageSize(size);
						setOffset(0);
					}}
					isDisabled={loading}
					itemLabel="khách nợ"
				/>
			</Card>
		</Box>
	);
};

export default Debts;
