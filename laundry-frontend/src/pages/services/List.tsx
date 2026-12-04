import React, { useEffect, useState } from 'react';
import { Badge, Box, Button, Card, Flex, IconButton, Text } from '@chakra-ui/react';
import { FiEdit2, FiInbox, FiPlus, FiTag, FiTrash2 } from 'react-icons/fi';
import { deleteService, getServices } from '../../api/services';
import type { ServiceDto } from '../../api/services';
import ServiceCreateModal from '../../components/ServiceCreateModal';
import ServiceEditModal from '../../components/ServiceEditModal';
import SearchInput from '../../components/SearchInput';
import PageHeader from '../../components/ui/PageHeader';
import Pagination from '../../components/ui/Pagination';
import EmptyState from '../../components/ui/EmptyState';
import DataTable from '../../components/ui/DataTable';
import { useToast } from '../../hooks/useToast';

const formatCurrency = (amount: number) =>
	new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(amount);

const ServicesList: React.FC = () => {
	const [items, setItems] = useState<ServiceDto[]>([]);
	const [totalItems, setTotalItems] = useState(0);
	const [offset, setOffset] = useState(0);
	const [pageSize, setPageSize] = useState(10);
	const [keyword, setKeyword] = useState('');
	const [loading, setLoading] = useState(false);
	const [isCreateModalOpen, setIsCreateModalOpen] = useState(false);
	const [editingId, setEditingId] = useState<string | null>(null);
	const toast = useToast();

	const load = async () => {
		setLoading(true);
		try {
			const res = await getServices({ limit: pageSize, offset, search: keyword || undefined });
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
	}, [offset, pageSize, keyword]);

	const handleDelete = async (service: ServiceDto) => {
		try {
			await deleteService(service.id);
			toast({ status: 'success', title: 'Đã xóa dịch vụ' });
			void load();
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		}
	};

	return (
		<Box w="100%" display="flex" flexDirection="column">
			<PageHeader
				title="Dịch vụ"
				description="Bảng giá và cách tính tiền cho từng dịch vụ"
				actions={
					<Button leftIcon={<FiPlus />} colorScheme="blue" onClick={() => setIsCreateModalOpen(true)}>
						Thêm dịch vụ
					</Button>
				}
			/>

			<Card overflow="hidden" display="flex" flexDirection="column" flex={{ md: '1' }} minH="0">
				<Box px={{ base: 4, md: 5 }} py={4}>
					<Box maxW={{ md: '420px' }}>
						<SearchInput
							value={keyword}
							onChange={(value) => {
								setKeyword(value);
								setOffset(0);
							}}
							placeholder="Tìm theo tên, mã hoặc mô tả…"
							debounceMs={300}
						/>
					</Box>
				</Box>

				<DataTable
					items={items}
					rowKey={(s) => s.id}
					loading={loading}
					columns={[
						{
							key: 'code',
							header: 'Mã',
							render: (s) => (
								<Text fontSize="sm" color="gray.500" fontWeight={500}>
									{s.defaultCode || '—'}
								</Text>
							),
						},
						{
							key: 'name',
							header: 'Tên dịch vụ',
							render: (s) => (
								<Text fontSize="sm" fontWeight={600} color="gray.800">
									{s.name}
								</Text>
							),
						},
						{
							key: 'price',
							header: 'Đơn giá',
							isNumeric: true,
							render: (s) => (
								<Text fontSize="sm" fontWeight={600} className="tabular-nums">
									{formatCurrency(s.unitPrice)}
									{s.isWeightBased && (
										<Text as="span" fontSize="xs" color="gray.400" fontWeight={400}>
											/{s.unitOfMeasure || 'kg'}
										</Text>
									)}
								</Text>
							),
						},
						{
							key: 'calc',
							header: 'Cách tính',
							render: (s) => (
								<Badge colorScheme={s.isWeightBased ? 'purple' : 'gray'}>
									{s.isWeightBased ? 'Theo kg' : 'Theo món'}
								</Badge>
							),
						},
						{
							key: 'desc',
							header: 'Mô tả',
							render: (s) => (
								<Text fontSize="sm" color="gray.600" maxW="280px" noOfLines={1}>
									{s.description || '—'}
								</Text>
							),
						},
						{
							key: 'status',
							header: 'Trạng thái',
							render: (s) => (
								<Badge colorScheme={s.active ? 'green' : 'gray'}>{s.active ? 'Hoạt động' : 'Ngưng'}</Badge>
							),
						},
						{
							key: 'actions',
							header: 'Thao tác',
							isNumeric: true,
							isActions: true,
							render: (s) => (
								<Flex justify="flex-end" gap={1}>
									<IconButton
										aria-label="Chỉnh sửa dịch vụ"
										title="Chỉnh sửa"
										icon={<FiEdit2 />}
										size="sm"
										variant="ghost"
										colorScheme="blue"
										onClick={() => setEditingId(s.id)}
									/>
									<IconButton
										aria-label="Xóa dịch vụ"
										title="Xóa"
										icon={<FiTrash2 />}
										size="sm"
										variant="ghost"
										colorScheme="red"
										onClick={() => handleDelete(s)}
									/>
								</Flex>
							),
						},
					]}
					renderMobileCard={(s) => (
						<>
							<Flex justify="space-between" align="flex-start" gap={2}>
								<Box minW={0}>
									<Text fontSize="sm" fontWeight={700} color="gray.900" noOfLines={1}>
										{s.name}
									</Text>
									<Text fontSize="xs" color="gray.400">
										{s.defaultCode || 'Chưa có mã'}
									</Text>
								</Box>
								<Badge colorScheme={s.active ? 'green' : 'gray'}>{s.active ? 'Hoạt động' : 'Ngưng'}</Badge>
							</Flex>
							<Flex justify="space-between" align="baseline" mt={2}>
								<Text fontSize="sm" fontWeight={600} color="blue.700" className="tabular-nums">
									{formatCurrency(s.unitPrice)}
									{s.isWeightBased && (
										<Text as="span" fontSize="xs" color="gray.400" fontWeight={400}>
											/{s.unitOfMeasure || 'kg'}
										</Text>
									)}
								</Text>
								<Badge colorScheme={s.isWeightBased ? 'purple' : 'gray'}>
									{s.isWeightBased ? 'Theo kg' : 'Theo món'}
								</Badge>
							</Flex>
							<Flex gap={2} mt={3}>
								<Button size="sm" variant="outline" flex={1} leftIcon={<FiEdit2 />} onClick={() => setEditingId(s.id)}>
									Sửa
								</Button>
								<IconButton
									aria-label="Xóa dịch vụ"
									icon={<FiTrash2 />}
									size="sm"
									variant="outline"
									colorScheme="red"
									onClick={() => handleDelete(s)}
								/>
							</Flex>
						</>
					)}
					empty={
						<EmptyState
							icon={keyword ? <FiInbox /> : <FiTag />}
							title={keyword ? 'Không tìm thấy dịch vụ' : 'Chưa có dịch vụ nào'}
							description={keyword ? 'Thử tìm với từ khóa khác.' : 'Thêm dịch vụ và bảng giá để bắt đầu tạo đơn.'}
							action={
								<Button leftIcon={<FiPlus />} colorScheme="blue" size="sm" onClick={() => setIsCreateModalOpen(true)}>
									Thêm dịch vụ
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
					itemLabel="dịch vụ"
				/>
			</Card>

			{isCreateModalOpen && (
				<ServiceCreateModal
					isOpen={isCreateModalOpen}
					onClose={() => setIsCreateModalOpen(false)}
					onSuccess={() => {
						setIsCreateModalOpen(false);
						void load();
					}}
				/>
			)}

			{editingId && (
				<ServiceEditModal
					isOpen={!!editingId}
					onClose={() => setEditingId(null)}
					serviceId={editingId}
					onSuccess={() => {
						setEditingId(null);
						void load();
					}}
				/>
			)}
		</Box>
	);
};

export default ServicesList;
