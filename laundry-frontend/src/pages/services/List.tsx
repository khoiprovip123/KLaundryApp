import React, { useEffect, useState } from 'react';
import {
	Box,
	Button,
	Flex,
	FormControl,
	FormLabel,
	IconButton,
	Input,
	Modal,
	Stack,
	ModalBody,
	ModalCloseButton,
	ModalContent,
	ModalFooter,
	ModalHeader,
	ModalOverlay,
	Switch,
	Tab,
	TabList,
	TabPanel,
	TabPanels,
	Tabs,
	Text,
	Badge,
	Card,
} from '@chakra-ui/react';
import { FiEdit2, FiInbox, FiPlus, FiStar, FiTag, FiTrash2 } from 'react-icons/fi';
import { deleteService, getServices, setServicePinned } from '../../api/services';
import type { ServiceDto } from '../../api/services';
import { deleteServiceCategory, getServiceCategories, updateServiceCategory, createServiceCategory } from '../../api/serviceCategories';
import type { ServiceCategoryDto } from '../../api/serviceCategories';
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
	const [tabIndex, setTabIndex] = useState(0);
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

	const handleTogglePin = async (service: ServiceDto) => {
		try {
			await setServicePinned(service.id, !service.isPinned);
			toast({ status: 'success', title: service.isPinned ? 'Đã bỏ ghim dịch vụ' : 'Đã ghim dịch vụ' });
			void load();
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		}
	};

	const handleDelete = async (service: ServiceDto) => {
		try {
			await deleteService(service.id);
			toast({ status: 'success', title: 'Đã xóa dịch vụ' });
			void load();
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		}
	};

	// ── Tab Loại dịch vụ ──
	const [categories, setCategories] = useState<ServiceCategoryDto[]>([]);
	const [catLoading, setCatLoading] = useState(false);
	const [isCatCreateOpen, setIsCatCreateOpen] = useState(false);
	const [catForm, setCatForm] = useState<{ name: string; active: boolean }>({ name: '', active: true });
	const [editingCat, setEditingCat] = useState<ServiceCategoryDto | null>(null);
	const [savingCat, setSavingCat] = useState(false);

	const loadCategories = async () => {
		setCatLoading(true);
		try {
			const res = await getServiceCategories();
			setCategories(res.items ?? []);
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			setCatLoading(false);
		}
	};

	useEffect(() => {
		void loadCategories();
	}, []);

	const openEditCat = (cat: ServiceCategoryDto) => {
		setEditingCat(cat);
		setCatForm({ name: cat.name, active: cat.active });
	};

	const handleSaveCat = async () => {
		if (!catForm.name.trim()) {
			toast({ status: 'warning', title: 'Nhập tên loại dịch vụ' });
			return;
		}
		setSavingCat(true);
		try {
			if (editingCat) {
				await updateServiceCategory(editingCat.id, { name: catForm.name.trim(), active: catForm.active });
				toast({ status: 'success', title: 'Đã cập nhật loại dịch vụ' });
			} else {
				await createServiceCategory(catForm.name.trim());
				toast({ status: 'success', title: 'Đã thêm loại dịch vụ' });
			}
			setEditingCat(null);
			setIsCatCreateOpen(false);
			void loadCategories();
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			setSavingCat(false);
		}
	};

	const handleDeleteCat = async (cat: ServiceCategoryDto) => {
		try {
			await deleteServiceCategory(cat.id);
			toast({ status: 'success', title: `Đã xóa loại "${cat.name}"` });
			void loadCategories();
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper (vd: đang được dịch vụ dùng)
		}
	};

	const catFormBody = (
		<Stack>
			<FormControl isRequired>
				<FormLabel>Tên loại</FormLabel>
				<Input
					value={catForm.name}
					onChange={(e) => setCatForm((s) => ({ ...s, name: e.target.value }))}
					placeholder="VD: Giặt hấp cao cấp"
					onKeyDown={(e) => e.key === 'Enter' && handleSaveCat()}
				/>
			</FormControl>
			<FormControl display="flex" alignItems="center">
				<FormLabel mb="0">Hoạt động</FormLabel>
				<Switch isChecked={catForm.active} onChange={(e) => setCatForm((s) => ({ ...s, active: e.target.checked }))} />
			</FormControl>
		</Stack>
	);

	return (
		<Box w="100%" display="flex" flexDirection="column">
			<PageHeader
				title="Dịch vụ"
				description="Bảng giá, cách tính tiền và loại dịch vụ"
				actions={
					tabIndex === 0 ? (
						<Button leftIcon={<FiPlus />} colorScheme="blue" onClick={() => setIsCreateModalOpen(true)}>
							Thêm dịch vụ
						</Button>
					) : (
						<Button
							leftIcon={<FiPlus />}
							colorScheme="blue"
							onClick={() => {
								setEditingCat(null);
								setCatForm({ name: '', active: true });
								setIsCatCreateOpen(true);
							}}
						>
							Thêm loại
						</Button>
					)
				}
			/>

			<Tabs
				variant="unstyled"
				index={tabIndex}
				onChange={setTabIndex}
				isLazy
				lazyBehavior="keepMounted"
				display="flex"
				flexDirection="column"
				flex={{ md: '1' }}
				minH="0"
			>
				<TabList gap={2} mb={{ base: 3, md: 0 }}>
					<Tab
						_selected={{ color: 'white', bg: 'blue.500', borderRadius: 'md' }}
						color="gray.600"
						fontWeight={600}
						fontSize="sm"
						px={4}
						py={2}
						_focus={{ boxShadow: 'none', outline: 'none' }}
					>
						Dịch vụ
					</Tab>
					<Tab
						_selected={{ color: 'white', bg: 'blue.500', borderRadius: 'md' }}
						color="gray.600"
						fontWeight={600}
						fontSize="sm"
						px={4}
						py={2}
						_focus={{ boxShadow: 'none', outline: 'none' }}
					>
						Loại dịch vụ
					</Tab>
				</TabList>

				<TabPanels display="flex" flexDirection="column" flex={{ md: '1' }} minH="0">
					{/* ── Tab 1: Dịch vụ ── */}
					<TabPanel px={0} display="flex" flexDirection="column" flex="1" minH="0">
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
										key: 'category',
										header: 'Loại',
										render: (s) => (
											<Badge colorScheme="blue">{s.categoryName || 'Chưa phân loại'}</Badge>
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
													aria-label={s.isPinned ? 'Bỏ ghim dịch vụ' : 'Ghim dịch vụ'}
													title={s.isPinned ? 'Bỏ ghim' : 'Ghim'}
													icon={<FiStar fill={s.isPinned ? 'currentColor' : 'none'} />}
													size="sm"
													variant="ghost"
													colorScheme={s.isPinned ? 'yellow' : 'gray'}
													onClick={() => handleTogglePin(s)}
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
												aria-label={s.isPinned ? 'Bỏ ghim dịch vụ' : 'Ghim dịch vụ'}
												icon={<FiStar fill={s.isPinned ? 'currentColor' : 'none'} />}
												size="sm"
												variant="outline"
												colorScheme={s.isPinned ? 'yellow' : 'gray'}
												onClick={() => handleTogglePin(s)}
											/>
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
					</TabPanel>

					{/* ── Tab 2: Loại dịch vụ ── */}
					<TabPanel px={0} display="flex" flexDirection="column" flex="1" minH="0">
						<Card overflow="hidden" display="flex" flexDirection="column" flex={{ md: '1' }} minH="0">
							<Box px={{ base: 4, md: 5 }} py={4}>
								<Text fontSize="sm" color="gray.500">
									Loại dùng để nhóm dịch vụ trên màn hình tạo đơn hàng. Không xóa được loại đang có dịch vụ sử dụng.
								</Text>
							</Box>

							<DataTable
								items={categories}
								rowKey={(c) => c.id}
								loading={catLoading}
								columns={[
									{
										key: 'name',
										header: 'Tên loại',
										render: (c) => (
											<Text fontSize="sm" fontWeight={600} color="gray.800">
												{c.name}
											</Text>
										),
									},
									{
										key: 'count',
										header: 'Số dịch vụ đang dùng',
										render: (c) => (
											<Text fontSize="sm" color="gray.600" className="tabular-nums">
												{c.serviceCount ?? 0}
											</Text>
										),
									},
									{
										key: 'status',
										header: 'Trạng thái',
										render: (c) => (
											<Badge colorScheme={c.active ? 'green' : 'gray'}>{c.active ? 'Hoạt động' : 'Ngưng'}</Badge>
										),
									},
									{
										key: 'actions',
										header: 'Thao tác',
										isNumeric: true,
										isActions: true,
										render: (c) => (
											<Flex justify="flex-end" gap={1}>
												<IconButton
													aria-label="Sửa loại"
													title="Sửa"
													icon={<FiEdit2 />}
													size="sm"
													variant="ghost"
													colorScheme="blue"
													onClick={() => openEditCat(c)}
												/>
												<IconButton
													aria-label="Xóa loại"
													title="Xóa"
													icon={<FiTrash2 />}
													size="sm"
													variant="ghost"
													colorScheme="red"
													onClick={() => handleDeleteCat(c)}
												/>
											</Flex>
										),
									},
								]}
								renderMobileCard={(c) => (
									<>
										<Flex justify="space-between" align="flex-start" gap={2}>
											<Text fontSize="sm" fontWeight={700} color="gray.900" noOfLines={1}>
												{c.name}
											</Text>
											<Badge colorScheme={c.active ? 'green' : 'gray'}>{c.active ? 'Hoạt động' : 'Ngưng'}</Badge>
										</Flex>
										<Text fontSize="xs" color="gray.500" mt={1}>
											{c.serviceCount ?? 0} dịch vụ đang dùng
										</Text>
									</>
								)}
								empty={
									<EmptyState
										icon={<FiTag />}
										title="Chưa có loại dịch vụ nào"
										description="Thêm loại để nhóm dịch vụ trên màn hình tạo đơn."
										action={
											<Button
												leftIcon={<FiPlus />}
												colorScheme="blue"
												size="sm"
												onClick={() => {
													setEditingCat(null);
													setCatForm({ name: '', active: true });
													setIsCatCreateOpen(true);
												}}
											>
												Thêm loại
											</Button>
										}
									/>
								}
							/>
						</Card>
					</TabPanel>
				</TabPanels>
			</Tabs>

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

			{/* Modal thêm loại */}
			<Modal isOpen={isCatCreateOpen} onClose={() => setIsCatCreateOpen(false)} size="sm" isCentered>
				<ModalOverlay />
				<ModalContent>
					<ModalHeader>Thêm loại dịch vụ</ModalHeader>
					<ModalCloseButton />
					<ModalBody>{catFormBody}</ModalBody>
					<ModalFooter>
						<Button variant="ghost" mr={3} onClick={() => setIsCatCreateOpen(false)} _focus={{ boxShadow: 'none', outline: 'none' }}>
							Hủy
						</Button>
						<Button colorScheme="blue" isLoading={savingCat} onClick={handleSaveCat} _focus={{ boxShadow: 'none', outline: 'none' }}>
							Thêm
						</Button>
					</ModalFooter>
				</ModalContent>
			</Modal>

			{/* Modal sửa loại */}
			<Modal isOpen={!!editingCat} onClose={() => setEditingCat(null)} size="sm" isCentered>
				<ModalOverlay />
				<ModalContent>
					<ModalHeader>Sửa loại dịch vụ</ModalHeader>
					<ModalCloseButton />
					<ModalBody>{catFormBody}</ModalBody>
					<ModalFooter>
						<Button variant="ghost" mr={3} onClick={() => setEditingCat(null)} _focus={{ boxShadow: 'none', outline: 'none' }}>
							Hủy
						</Button>
						<Button colorScheme="blue" isLoading={savingCat} onClick={handleSaveCat} _focus={{ boxShadow: 'none', outline: 'none' }}>
							Lưu
						</Button>
					</ModalFooter>
				</ModalContent>
			</Modal>
		</Box>
	);
};

export default ServicesList;
