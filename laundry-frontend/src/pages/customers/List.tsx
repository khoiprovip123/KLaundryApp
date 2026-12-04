import React, { useEffect, useState } from 'react';
import { Badge, Box, Button, Card, Flex, IconButton, Text } from '@chakra-ui/react';
import { FiEdit2, FiInbox, FiPlus, FiTrash2, FiUserPlus } from 'react-icons/fi';
import { useNavigate } from 'react-router-dom';
import { deleteCustomer, getCustomers } from '../../api/customers';
import type { CustomerDto } from '../../api/customers';
import CustomerEditModal from '../../components/CustomerEditModal';
import CustomerCreateModal from '../../components/CustomerCreateModal';
import SearchInput from '../../components/SearchInput';
import PageHeader from '../../components/ui/PageHeader';
import Pagination from '../../components/ui/Pagination';
import EmptyState from '../../components/ui/EmptyState';
import DataTable from '../../components/ui/DataTable';
import { useToast } from '../../hooks/useToast';

const ActiveBadge: React.FC<{ active: boolean }> = ({ active }) => (
	<Badge colorScheme={active ? 'green' : 'gray'}>{active ? 'Hoạt động' : 'Ngưng'}</Badge>
);

const CustomersList: React.FC = () => {
	const [items, setItems] = useState<CustomerDto[]>([]);
	const [totalItems, setTotalItems] = useState(0);
	const [offset, setOffset] = useState(0);
	const [pageSize, setPageSize] = useState(10);
	const [search, setSearch] = useState('');
	const [loading, setLoading] = useState(false);
	const [isCreateModalOpen, setIsCreateModalOpen] = useState(false);
	const [editingId, setEditingId] = useState<string | null>(null);
	const toast = useToast();
	const navigate = useNavigate();

	const load = async () => {
		setLoading(true);
		try {
			const res = await getCustomers({
				limit: pageSize,
				offset,
				search: search || undefined,
			});
			setItems(res.items ?? []);
			setTotalItems(res.totalItems ?? 0);
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			setLoading(false);
		}
	};

	useEffect(() => {
		void load();
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [offset, pageSize, search]);

	const handleDelete = async (customer: CustomerDto) => {
		try {
			await deleteCustomer(customer.id);
			toast({ status: 'success', title: 'Đã xóa khách hàng' });
			void load();
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		}
	};

	return (
		<Box w="100%" display="flex" flexDirection="column">
			<PageHeader
				title="Khách hàng"
				description="Danh bạ khách hàng, công nợ và lịch sử đơn"
				actions={
					<Button leftIcon={<FiPlus />} colorScheme="blue" onClick={() => setIsCreateModalOpen(true)}>
						Thêm khách hàng
					</Button>
				}
			/>

			<Card overflow="hidden" display="flex" flexDirection="column" flex={{ md: '1' }} minH="0">
				<Box px={{ base: 4, md: 5 }} py={4}>
					<Box maxW={{ md: '420px' }}>
						<SearchInput
							value={search}
							onChange={(value) => {
								setSearch(value);
								setOffset(0);
							}}
							placeholder="Tìm theo tên, số điện thoại hoặc mã…"
							debounceMs={300}
						/>
					</Box>
				</Box>

				<DataTable
					items={items}
					rowKey={(c) => c.id}
					loading={loading}
					onRowClick={(c) => navigate(`/app/customers/${c.id}`)}
					columns={[
						{
							key: 'ref',
							header: 'Mã',
							render: (c) => (
								<Button
									variant="link"
									colorScheme="blue"
									fontWeight={600}
									fontSize="sm"
									onClick={(e) => {
										e.stopPropagation();
										navigate(`/app/customers/${c.id}`);
									}}
								>
									{c.ref}
								</Button>
							),
						},
						{
							key: 'name',
							header: 'Tên khách hàng',
							render: (c) => (
								<Text fontSize="sm" fontWeight={500}>
									{c.name}
								</Text>
							),
						},
						{
							key: 'phone',
							header: 'SĐT',
							render: (c) => (
								<Text fontSize="sm" color="gray.600">
									{c.phone}
								</Text>
							),
						},
						{
							key: 'address',
							header: 'Địa chỉ',
							render: (c) => (
								<Text fontSize="sm" color="gray.600" maxW="320px" noOfLines={1}>
									{c.address || '—'}
								</Text>
							),
						},
						{
							key: 'status',
							header: 'Trạng thái',
							render: (c) => <ActiveBadge active={c.active} />,
						},
						{
							key: 'actions',
							header: 'Thao tác',
							isNumeric: true,
							isActions: true,
							render: (c) => (
								<Flex justify="flex-end" gap={1}>
									<IconButton
										aria-label="Chỉnh sửa khách hàng"
										title="Chỉnh sửa"
										icon={<FiEdit2 />}
										size="sm"
										variant="ghost"
										colorScheme="blue"
										onClick={() => setEditingId(c.id)}
									/>
									<IconButton
										aria-label="Xóa khách hàng"
										title="Xóa"
										icon={<FiTrash2 />}
										size="sm"
										variant="ghost"
										colorScheme="red"
										onClick={() => handleDelete(c)}
									/>
								</Flex>
							),
						},
					]}
					renderMobileCard={(c) => (
						<>
							<Flex justify="space-between" align="center" mb={1}>
								<Text fontSize="sm" fontWeight={700} color="gray.900">
									{c.name}
								</Text>
								<ActiveBadge active={c.active} />
							</Flex>
							<Text fontSize="sm" color="gray.600">
								{c.phone}
								{c.ref ? <Text as="span" color="gray.400"> · {c.ref}</Text> : null}
							</Text>
							{c.address && (
								<Text fontSize="xs" color="gray.400" noOfLines={1} mt={1}>
									{c.address}
								</Text>
							)}
							<Flex gap={2} mt={2} onClick={(e) => e.stopPropagation()}>
								<Button size="sm" variant="outline" flex={1} leftIcon={<FiEdit2 />} onClick={() => setEditingId(c.id)}>
									Sửa
								</Button>
								<IconButton
									aria-label="Xóa khách hàng"
									icon={<FiTrash2 />}
									size="sm"
									variant="outline"
									colorScheme="red"
									onClick={() => handleDelete(c)}
								/>
							</Flex>
						</>
					)}
					empty={
						<EmptyState
							icon={<FiInbox />}
							title={search ? 'Không tìm thấy khách hàng' : 'Chưa có khách hàng nào'}
							description={search ? 'Thử tìm với từ khóa khác.' : 'Thêm khách hàng đầu tiên để bắt đầu tạo đơn.'}
							action={
								<Button leftIcon={<FiUserPlus />} colorScheme="blue" size="sm" onClick={() => setIsCreateModalOpen(true)}>
									Thêm khách hàng
								</Button>
							}
						/>
					}
				/>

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
					itemLabel="khách hàng"
				/>
			</Card>

			{isCreateModalOpen && (
				<CustomerCreateModal
					isOpen={isCreateModalOpen}
					onClose={() => setIsCreateModalOpen(false)}
					onSuccess={() => {
						setIsCreateModalOpen(false);
						void load();
					}}
				/>
			)}

			{editingId && (
				<CustomerEditModal
					isOpen={!!editingId}
					onClose={() => setEditingId(null)}
					customerId={editingId}
					onSuccess={() => {
						setEditingId(null);
						void load();
					}}
				/>
			)}
		</Box>
	);
};

export default CustomersList;
