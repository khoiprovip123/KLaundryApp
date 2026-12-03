import React, { useEffect, useState } from 'react';
import { Badge, Box, Button, Card, Flex, HStack, Table, TableContainer, Tbody, Td, Text, Th, Thead, Tr } from '@chakra-ui/react';
import { FiInbox } from 'react-icons/fi';
import SearchInput from '../../components/SearchInput';
import PageHeader from '../../components/ui/PageHeader';
import Pagination from '../../components/ui/Pagination';
import EmptyState from '../../components/ui/EmptyState';
import { getCashbookTransactions, type CashbookTransactionDto } from '../../api/finance';
import { getPaymentMethodLabel } from '../../constants/paymentMethod';

const formatCurrency = (amount: number) =>
	new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(amount);
const formatDate = (iso: string) => new Date(iso).toLocaleString('vi-VN', { dateStyle: 'short', timeStyle: 'short' });

const SOURCE_LABELS: Record<string, string> = {
	payment: 'Thu đơn hàng',
	refund: 'Hoàn tiền',
	expense: 'Khoản chi',
	other_income: 'Thu khác',
};

const SOURCE_FILTERS = [
	{ key: 'all', label: 'Tất cả' },
	{ key: 'payment', label: 'Thu đơn' },
	{ key: 'other_income', label: 'Thu khác' },
	{ key: 'expense', label: 'Chi' },
	{ key: 'refund', label: 'Hoàn tiền' },
];

const Transactions: React.FC = () => {
	const [items, setItems] = useState<CashbookTransactionDto[]>([]);
	const [totalItems, setTotalItems] = useState(0);
	const [offset, setOffset] = useState(0);
	const [pageSize, setPageSize] = useState(20);
	const [keyword, setKeyword] = useState('');
	const [sourceType, setSourceType] = useState('all');
	const [loading, setLoading] = useState(false);

	const load = async () => {
		setLoading(true);
		try {
			const res = await getCashbookTransactions({
				limit: pageSize,
				offset,
				sourceType,
				search: keyword || undefined,
			});
			setItems(res.items ?? []);
			setTotalItems(res.totalItems ?? 0);
		} catch {
			// handled
		} finally {
			setLoading(false);
		}
	};

	useEffect(() => {
		void load();
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [offset, pageSize, keyword, sourceType]);

	return (
		<Box w="100%" display="flex" flexDirection="column">
			<PageHeader title="Giao dịch thu/chi" description="Sổ giao dịch hợp nhất: thu từ đơn, thu khác, chi, hoàn tiền" />

			<Card overflow="hidden" display="flex" flexDirection="column" flex={{ md: '1' }} minH="0">
				<Box px={{ base: 4, md: 5 }} py={4}>
					<Flex direction={{ base: 'column', md: 'row' }} gap={3}>
						<Box maxW={{ md: '320px' }} flex={{ md: 1 }}>
							<SearchInput
								value={keyword}
								onChange={(v) => {
									setKeyword(v);
									setOffset(0);
								}}
								placeholder="Tìm mã giao dịch, nội dung, khách…"
								debounceMs={300}
							/>
						</Box>
						<HStack spacing={1} flexWrap="wrap">
							{SOURCE_FILTERS.map((f) => (
								<Button
									key={f.key}
									size="sm"
									variant={sourceType === f.key ? 'solid' : 'outline'}
									colorScheme={sourceType === f.key ? 'blue' : 'gray'}
									onClick={() => {
										setSourceType(f.key);
										setOffset(0);
									}}
								>
									{f.label}
								</Button>
							))}
						</HStack>
					</Flex>
				</Box>

				<Box flex="1" minH="0" overflowY="auto" display={{ base: 'none', md: 'block' }}>
					<TableContainer>
						<Table size="sm">
							<Thead>
								<Tr>
									<Th>Thời gian</Th>
									<Th>Mã</Th>
									<Th>Loại</Th>
									<Th>Danh mục / nội dung</Th>
									<Th>Liên quan</Th>
									<Th>Phương thức</Th>
									<Th isNumeric>Số tiền</Th>
									<Th>Người tạo</Th>
								</Tr>
							</Thead>
							<Tbody>
								{items.map((t) => (
									<Tr key={`${t.sourceType}-${t.id}`}>
										<Td fontSize="sm" color="gray.500" whiteSpace="nowrap">
											{formatDate(t.occurredAt)}
										</Td>
										<Td fontSize="sm" fontWeight={600}>
											{t.code}
										</Td>
										<Td>
											<Badge colorScheme={t.sourceType === 'payment' ? 'green' : t.sourceType === 'expense' ? 'orange' : t.sourceType === 'refund' ? 'red' : 'teal'}>
												{SOURCE_LABELS[t.sourceType] ?? t.sourceType}
											</Badge>
										</Td>
										<Td fontSize="sm" maxW="260px">
											<Text fontWeight={500}>{t.categoryName}</Text>
											<Text color="gray.500" noOfLines={1}>
												{t.content}
											</Text>
										</Td>
										<Td fontSize="sm" color="gray.500">
											{t.orderCode ? `Đơn ${t.orderCode}` : t.partnerName || '—'}
										</Td>
										<Td fontSize="sm">{getPaymentMethodLabel(t.paymentMethod)}</Td>
										<Td isNumeric fontSize="sm" fontWeight={700} color={t.direction === 'in' ? 'green.600' : 'red.500'} className="tabular-nums">
											{t.direction === 'in' ? '+' : '−'}
											{formatCurrency(t.amount)}
										</Td>
										<Td fontSize="sm" color="gray.500">
											{t.createdByName || '—'}
										</Td>
									</Tr>
								))}
							</Tbody>
						</Table>
					</TableContainer>
				</Box>

				{/* Cards — mobile */}
				<Box display={{ base: 'block', md: 'none' }} flex="1" overflowY="auto">
					{items.map((t) => (
						<Box key={`${t.sourceType}-${t.id}`} px={4} py={3} borderBottom="1px solid" borderColor="gray.100">
							<Flex justify="space-between" align="flex-start">
								<Box minW={0}>
									<Text fontSize="sm" fontWeight={700} noOfLines={1}>
										{t.categoryName} — {t.code}
									</Text>
									<Text fontSize="xs" color="gray.400">
										{formatDate(t.occurredAt)} · {getPaymentMethodLabel(t.paymentMethod)}
										{t.orderCode ? ` · Đơn ${t.orderCode}` : ''}
									</Text>
								</Box>
								<Text fontSize="sm" fontWeight={700} color={t.direction === 'in' ? 'green.600' : 'red.500'} className="tabular-nums" whiteSpace="nowrap">
									{t.direction === 'in' ? '+' : '−'}
									{formatCurrency(t.amount)}
								</Text>
							</Flex>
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
					items.length === 0 && <EmptyState icon={<FiInbox />} title="Chưa có giao dịch" description="Thay đổi bộ lọc hoặc ghi nhận thu/chi để bắt đầu." />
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
					itemLabel="giao dịch"
				/>
			</Card>
		</Box>
	);
};

export default Transactions;
