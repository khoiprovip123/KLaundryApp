import React, { useEffect, useState } from 'react';
import {
	Badge,
	Box,
	Button,
	Card,
	Flex,
	HStack,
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
import { deleteEmployee, getEmployees } from '../../api/employees';
import type { EmployeeDto } from '../../api/employees';
import EmployeeEditModal from '../../components/EmployeeEditModal';
import EmployeeCreateModal from '../../components/EmployeeCreateModal';
import SearchInput from '../../components/SearchInput';
import PageHeader from '../../components/ui/PageHeader';
import Pagination from '../../components/ui/Pagination';
import EmptyState from '../../components/ui/EmptyState';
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
					<Button leftIcon={<AddIcon />} colorScheme="blue" onClick={() => setIsCreateModalOpen(true)}>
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

				<Box flex="1" minH="0" overflowY="auto" display={{ base: 'none', md: 'block' }}>
					<TableContainer>
						<Table size="sm">
							<Thead position="sticky" top={0} zIndex={10}>
								<Tr>
									<Th>Tên đăng nhập</Th>
									<Th>Email</Th>
									<Th>SĐT</Th>
									<Th>Vai trò</Th>
									<Th>Trạng thái</Th>
									<Th textAlign="right">Thao tác</Th>
								</Tr>
							</Thead>
							<Tbody>
								{items.map((employee) => (
									<Tr key={employee.id}>
										<Td fontSize="sm" fontWeight={600}>
											{employee.userName}
										</Td>
										<Td fontSize="sm" color="gray.600">
											{employee.email}
										</Td>
										<Td fontSize="sm" color="gray.600">
											{employee.phoneNumber || '—'}
										</Td>
										<Td>
											<RoleBadges roles={employee.roles} />
										</Td>
										<Td>
											<Badge colorScheme={employee.active ? 'green' : 'gray'}>
												{employee.active ? 'Hoạt động' : 'Ngưng'}
											</Badge>
										</Td>
										<Td textAlign="right">
											<Flex justify="flex-end" gap={1}>
												<IconButton
													aria-label="Chỉnh sửa nhân viên"
													title="Chỉnh sửa"
													icon={<EditIcon />}
													size="sm"
													variant="ghost"
													colorScheme="blue"
													onClick={() => setEditingId(employee.id)}
												/>
												<IconButton
													aria-label="Xóa nhân viên"
													title="Xóa"
													icon={<FiTrash2 />}
													size="sm"
													variant="ghost"
													colorScheme="red"
													onClick={() => handleDelete(employee)}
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
					{items.map((employee) => (
						<Box key={employee.id} px={4} py={3} borderBottom="1px solid" borderColor="gray.100">
							<Flex justify="space-between" align="center" mb={1}>
								<Text fontSize="sm" fontWeight={700} color="gray.900">
									{employee.userName}
								</Text>
								<Badge colorScheme={employee.active ? 'green' : 'gray'}>
									{employee.active ? 'Hoạt động' : 'Ngưng'}
								</Badge>
							</Flex>
							<Text fontSize="sm" color="gray.600">
								{employee.email}
							</Text>
							{employee.phoneNumber && (
								<Text fontSize="xs" color="gray.400">
									{employee.phoneNumber}
								</Text>
							)}
							<Box mt={2}>
								<RoleBadges roles={employee.roles} />
							</Box>
							<Flex gap={2} mt={2}>
								<Button size="sm" variant="outline" flex={1} leftIcon={<EditIcon />} onClick={() => setEditingId(employee.id)}>
									Sửa
								</Button>
								<IconButton
									aria-label="Xóa nhân viên"
									icon={<FiTrash2 />}
									size="sm"
									variant="outline"
									colorScheme="red"
									onClick={() => handleDelete(employee)}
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
							title={search ? 'Không tìm thấy nhân viên' : 'Chưa có nhân viên nào'}
							description={
								search ? 'Thử tìm với từ khóa khác.' : 'Thêm nhân viên và gán vai trò để bắt đầu.'
							}
							action={
								<Button leftIcon={<FiUserPlus />} colorScheme="blue" size="sm" onClick={() => setIsCreateModalOpen(true)}>
									Thêm nhân viên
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
