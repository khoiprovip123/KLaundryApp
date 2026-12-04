import React, { useEffect, useState } from 'react';
import { Badge, Box, Button, Card, Flex, HStack, IconButton, Text } from '@chakra-ui/react';
import { FiEdit2, FiInbox, FiPlus, FiTrash2, FiUserPlus } from 'react-icons/fi';
import { deleteEmployee, getEmployees } from '../../api/employees';
import type { EmployeeDto } from '../../api/employees';
import EmployeeEditModal from '../../components/EmployeeEditModal';
import EmployeeCreateModal from '../../components/EmployeeCreateModal';
import SearchInput from '../../components/SearchInput';
import PageHeader from '../../components/ui/PageHeader';
import Pagination from '../../components/ui/Pagination';
import EmptyState from '../../components/ui/EmptyState';
import DataTable from '../../components/ui/DataTable';
import { useToast } from '../../hooks/useToast';

const RoleBadges: React.FC<{ roles?: string[] }> = ({ roles }) =>
	roles && roles.length > 0 ? (
		<HStack spacing={1} flexWrap="wrap">
			{roles.map((role) => (
				<Badge key={role} colorScheme="blue">
					{role}
				</Badge>
			))}
		</HStack>
	) : (
		<Badge colorScheme="gray">Chưa có vai trò</Badge>
	);

const EmployeesList: React.FC = () => {
	const [items, setItems] = useState<EmployeeDto[]>([]);
	const [totalItems, setTotalItems] = useState(0);
	const [offset, setOffset] = useState(0);
	const [pageSize, setPageSize] = useState(10);
	const [search, setSearch] = useState('');
	const [loading, setLoading] = useState(false);
	const [isCreateModalOpen, setIsCreateModalOpen] = useState(false);
	const [editingId, setEditingId] = useState<string | null>(null);
	const toast = useToast();

	const load = async () => {
		setLoading(true);
		try {
			const res = await getEmployees({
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

	const handleDelete = async (employee: EmployeeDto) => {
		try {
			await deleteEmployee(employee.id);
			toast({ status: 'success', title: 'Đã xóa nhân viên' });
			void load();
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		}
	};

	return (
		<Box w="100%" display="flex" flexDirection="column">
			<PageHeader
				title="Nhân viên"
				description="Tài khoản đăng nhập và vai trò của nhân viên trong cửa hàng"
				actions={
					<Button leftIcon={<FiPlus />} colorScheme="blue" onClick={() => setIsCreateModalOpen(true)}>
						Thêm nhân viên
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
							placeholder="Tìm theo tên đăng nhập, email…"
							debounceMs={300}
						/>
					</Box>
				</Box>

				<DataTable
					items={items}
					rowKey={(e) => e.id}
					loading={loading}
					columns={[
						{
							key: 'username',
							header: 'Tên đăng nhập',
							render: (e) => (
								<Text fontSize="sm" fontWeight={600}>
									{e.userName}
								</Text>
							),
						},
						{
							key: 'email',
							header: 'Email',
							render: (e) => (
								<Text fontSize="sm" color="gray.600">
									{e.email}
								</Text>
							),
						},
						{
							key: 'phone',
							header: 'SĐT',
							render: (e) => (
								<Text fontSize="sm" color="gray.600">
									{e.phoneNumber || '—'}
								</Text>
							),
						},
						{ key: 'roles', header: 'Vai trò', render: (e) => <RoleBadges roles={e.roles} /> },
						{
							key: 'status',
							header: 'Trạng thái',
							render: (e) => (
								<Badge colorScheme={e.active ? 'green' : 'gray'}>{e.active ? 'Hoạt động' : 'Ngưng'}</Badge>
							),
						},
						{
							key: 'actions',
							header: 'Thao tác',
							isNumeric: true,
							isActions: true,
							render: (e) => (
								<Flex justify="flex-end" gap={1}>
									<IconButton
										aria-label="Chỉnh sửa nhân viên"
										title="Chỉnh sửa"
										icon={<FiEdit2 />}
										size="sm"
										variant="ghost"
										colorScheme="blue"
										onClick={() => setEditingId(e.id)}
									/>
									<IconButton
										aria-label="Xóa nhân viên"
										title="Xóa"
										icon={<FiTrash2 />}
										size="sm"
										variant="ghost"
										colorScheme="red"
										onClick={() => handleDelete(e)}
									/>
								</Flex>
							),
						},
					]}
					renderMobileCard={(e) => (
						<>
							<Flex justify="space-between" align="center" mb={1}>
								<Text fontSize="sm" fontWeight={700} color="gray.900">
									{e.userName}
								</Text>
								<Badge colorScheme={e.active ? 'green' : 'gray'}>{e.active ? 'Hoạt động' : 'Ngưng'}</Badge>
							</Flex>
							<Text fontSize="sm" color="gray.600">
								{e.email}
							</Text>
							{e.phoneNumber && (
								<Text fontSize="xs" color="gray.400">
									{e.phoneNumber}
								</Text>
							)}
							<Box mt={2}>
								<RoleBadges roles={e.roles} />
							</Box>
							<Flex gap={2} mt={2}>
								<Button size="sm" variant="outline" flex={1} leftIcon={<FiEdit2 />} onClick={() => setEditingId(e.id)}>
									Sửa
								</Button>
								<IconButton
									aria-label="Xóa nhân viên"
									icon={<FiTrash2 />}
									size="sm"
									variant="outline"
									colorScheme="red"
									onClick={() => handleDelete(e)}
								/>
							</Flex>
						</>
					)}
					empty={
						<EmptyState
							icon={<FiInbox />}
							title={search ? 'Không tìm thấy nhân viên' : 'Chưa có nhân viên nào'}
							description={search ? 'Thử tìm với từ khóa khác.' : 'Thêm nhân viên và gán vai trò để bắt đầu.'}
							action={
								<Button leftIcon={<FiUserPlus />} colorScheme="blue" size="sm" onClick={() => setIsCreateModalOpen(true)}>
									Thêm nhân viên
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
					itemLabel="nhân viên"
				/>
			</Card>

			{isCreateModalOpen && (
				<EmployeeCreateModal
					isOpen={isCreateModalOpen}
					onClose={() => setIsCreateModalOpen(false)}
					onSuccess={() => {
						setIsCreateModalOpen(false);
						void load();
					}}
				/>
			)}

			{editingId && (
				<EmployeeEditModal
					isOpen={!!editingId}
					onClose={() => setEditingId(null)}
					employeeId={editingId}
					onSuccess={() => {
						setEditingId(null);
						void load();
					}}
				/>
			)}
		</Box>
	);
};

export default EmployeesList;
