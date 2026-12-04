import React, { useEffect, useState } from 'react';
import { Box, Button, Card, Flex, Table, TableContainer, Tbody, Td, Text, Th, Thead, Tr } from '@chakra-ui/react';
import { FiUsers } from 'react-icons/fi';
import { useNavigate } from 'react-router-dom';
import PageHeader from '../../components/ui/PageHeader';
import FinanceTabs from './FinanceTabs';
import EmptyState from '../../components/ui/EmptyState';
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
	const [loading, setLoading] = useState(false);

	const load = async () => {
		setLoading(true);
		try {
			const [rows, totalCount] = await getDebtors({ limit: pageSize, offset });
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
	}, [offset, pageSize]);

	return (
		<Box w="100%" display="flex" flexDirection="column">
			<PageHeader title="Công nợ khách hàng" description="Khách còn phải thu (đơn chưa trả đủ, sau giảm giá và hoàn tiền)" />

			<FinanceTabs />
			<Card overflow="hidden" display="flex" flexDirection="column" flex={{ md: '1' }} minH="0">
				<Box flex="1" minH="0" overflowY="auto" display={{ base: 'none', md: 'block' }}>
					<TableContainer>
						<Table size="sm">
							<Thead>
								<Tr>
									<Th>Khách hàng</Th>
									<Th>Điện thoại</Th>
									<Th isNumeric>Tổng đơn (sau giảm giá)</Th>
									<Th isNumeric>Đã thu</Th>
									<Th isNumeric>Đã hoàn</Th>
									<Th isNumeric>Còn phải thu</Th>
									<Th textAlign="right" />
								</Tr>
							</Thead>
							<Tbody>
								{items.map((d) => (
									<Tr key={d.partnerId}>
										<Td fontSize="sm" fontWeight={600}>
											{d.partnerName}{' '}
											<Text as="span" color="gray.400" fontSize="xs">
												[{d.partnerRef}]
											</Text>
										</Td>
										<Td fontSize="sm" color="gray.500">
											{d.phone || '—'}
										</Td>
										<Td isNumeric fontSize="sm" className="tabular-nums">
											{formatCurrency(d.totalOrderValue)}
										</Td>
										<Td isNumeric fontSize="sm" className="tabular-nums">
											{formatCurrency(d.totalPaid)}
										</Td>
										<Td isNumeric fontSize="sm" className="tabular-nums">
											{formatCurrency(d.totalRefunded)}
										</Td>
										<Td isNumeric fontSize="sm" fontWeight={700} color="red.600" className="tabular-nums">
											{formatCurrency(d.outstanding)}
										</Td>
										<Td textAlign="right">
											<Button size="sm" variant="outline" onClick={() => navigate(`/app/customers/${d.partnerId}`)}>
												Chi tiết
											</Button>
										</Td>
									</Tr>
								))}
							</Tbody>
						</Table>
					</TableContainer>
				</Box>

				{/* Cards — mobile */}
				<Box display={{ base: 'block', md: 'none' }} flex="1" overflowY="auto">
					{items.map((d) => (
						<Box key={d.partnerId} px={4} py={3} borderBottom="1px solid" borderColor="gray.100">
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
						<EmptyState icon={<FiUsers />} title="Không có công nợ" description="Tất cả khách đã thanh toán đủ. Tuyệt vời!" />
					)
				)}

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
