import React, { useEffect, useState } from 'react';
import {
	Badge,
	Box,
	Button,
	Card,
	Flex,
	IconButton,
	Table,
	TableContainer,
	Tbody,
	Td,
	Th,
	Thead,
	Tr,
	Text,
} from '@chakra-ui/react';
import { AddIcon, EditIcon } from '@chakra-ui/icons';
import { FiInbox, FiTrash2, FiUserPlus } from 'react-icons/fi';
import { useNavigate } from 'react-router-dom';
import { deleteCustomer, getCustomers } from '../../api/customers';
import type { CustomerDto } from '../../api/customers';
import CustomerEditModal from '../../components/CustomerEditModal';
import CustomerCreateModal from '../../components/CustomerCreateModal';
import SearchInput from '../../components/SearchInput';
import PageHeader from '../../components/ui/PageHeader';
import Pagination from '../../components/ui/Pagination';
import EmptyState from '../../components/ui/EmptyState';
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
					<Button leftIcon={<AddIcon />} colorScheme="blue" onClick={() => setIsCreateModalOpen(true)}>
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

				{/* Table — laptop and up */}
				<Box flex="1" minH="0" overflowY="auto" display={{ base: 'none', md: 'block' }}>
					<TableContainer>
						<Table size="sm">
							<Thead position="sticky" top={0} zIndex={10}>
								<Tr>
									<Th>Mã</Th>
									<Th>Tên khách hàng</Th>
									<Th>SĐT</Th>
									<Th>Địa chỉ</Th>
									<Th>Trạng thái</Th>
									<Th textAlign="right">Thao tác</Th>
								</Tr>
							</Thead>
							<Tbody>
								{items.map((customer) => (
									<Tr
										key={customer.id}
										cursor="pointer"
										onClick={() => navigate(`/app/customers/${customer.id}`)}
									>
										<Td>
											<Button
												variant="link"
												colorScheme="blue"
												fontWeight={600}
												fontSize="sm"
												onClick={(e) => {
													e.stopPropagation();
													navigate(`/app/customers/${customer.id}`);
												}}
											>
												{customer.ref}
											</Button>
										</Td>
										<Td fontSize="sm" fontWeight={500}>
											{customer.name}
										</Td>
										<Td fontSize="sm" color="gray.600">
											{customer.phone}
										</Td>
										<Td fontSize="sm" color="gray.600" maxW="320px">
											<Text noOfLines={1}>{customer.address || '—'}</Text>
										</Td>
										<Td>
											<ActiveBadge active={customer.active} />
										</Td>
										<Td onClick={(e) => e.stopPropagation()} textAlign="right">
											<Flex justify="flex-end" gap={1}>
												<IconButton
													aria-label="Chỉnh sửa khách hàng"
													title="Chỉnh sửa"
													icon={<EditIcon />}
													size="sm"
													variant="ghost"
													colorScheme="blue"
													onClick={() => setEditingId(customer.id)}
												/>
												<IconButton
													aria-label="Xóa khách hàng"
													title="Xóa"
													icon={<FiTrash2 />}
													size="sm"
													variant="ghost"
													colorScheme="red"
													onClick={() => handleDelete(customer)}
												/>
											</Flex>
										</Td>
									</Tr>
								))}
							</Tbody>
						</Table>
					</TableContainer>
				</Box>

				{/* Cards — phone/tablet */}
				<Box display={{ base: 'block', md: 'none' }} flex="1" overflowY="auto">
					{items.map((customer) => (
						<Box
							key={customer.id}
							px={4}
							py={3}
							borderBottom="1px solid"
							borderColor="gray.100"
							onClick={() => navigate(`/app/customers/${customer.id}`)}
							cursor="pointer"
						>
							<Flex justify="space-between" align="center" mb={1}>
								<Text fontSize="sm" fontWeight={700} color="gray.900">
									{customer.name}
								</Text>
								<ActiveBadge active={customer.active} />
							</Flex>
							<Text fontSize="sm" color="gray.600">
								{customer.phone}
								{customer.ref ? <Text as="span" color="gray.400"> · {customer.ref}</Text> : null}
							</Text>
							{customer.address && (
								<Text fontSize="xs" color="gray.400" noOfLines={1} mt={1}>
									{customer.address}
								</Text>
							)}
							<Flex gap={2} mt={2} onClick={(e) => e.stopPropagation()}>
								<Button size="sm" variant="outline" flex={1} leftIcon={<EditIcon />} onClick={() => setEditingId(customer.id)}>
									Sửa
								</Button>
								<IconButton
									aria-label="Xóa khách hàng"
									icon={<FiTrash2 />}
									size="sm"
									variant="outline"
									colorScheme="red"
									onClick={() => handleDelete(customer)}
								/>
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
					items.length === 0 && (
						<EmptyState
							icon={<FiInbox />}
							title={search ? 'Không tìm thấy khách hàng' : 'Chưa có khách hàng nào'}
							description={
								search ? 'Thử tìm với từ khóa khác.' : 'Thêm khách hàng đầu tiên để bắt đầu tạo đơn.'
							}
							action={
								<Button leftIcon={<FiUserPlus />} colorScheme="blue" size="sm" onClick={() => setIsCreateModalOpen(true)}>
									Thêm khách hàng
								</Button>
							}
						/>
					)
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
