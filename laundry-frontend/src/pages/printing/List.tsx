import React, { useEffect, useMemo, useState } from 'react';
import {
	Box,
	Button,
	Card,
	Flex,
	FormControl,
	FormLabel,
	Input,
	Modal,
	ModalBody,
	ModalCloseButton,
	ModalContent,
	ModalFooter,
	ModalHeader,
	ModalOverlay,
	Select,
	Textarea,
	Badge,
	Table,
	TableContainer,
	Tbody,
	Td,
	Text,
	Th,
	Thead,
	Tr,
} from '@chakra-ui/react';
import { AddIcon, EditIcon } from '@chakra-ui/icons';
import { FiFileText, FiInbox } from 'react-icons/fi';
import { useNavigate } from 'react-router-dom';
import { getPrintTemplates, getPrintDocumentDefinitions, createPrintTemplate } from '../../api/printing';
import type { PrintTemplateListItem, PrintDocumentDefinition } from '../../api/printing';
import { buildTemplate, defaultBuilderOptions } from '../../utils/printTemplateBuilder';
import PageHeader from '../../components/ui/PageHeader';
import EmptyState from '../../components/ui/EmptyState';
import { useToast } from '../../hooks/useToast';

const statusBadge = (published?: number | null, isActive?: boolean) => {
	if (!isActive) return <Badge colorScheme="gray">Ngưng</Badge>;
	if (published) return <Badge colorScheme="green">Đã publish v{published}</Badge>;
	return <Badge colorScheme="orange">Chưa publish</Badge>;
};

const List: React.FC = () => {
	const [items, setItems] = useState<PrintTemplateListItem[]>([]);
	const [definitions, setDefinitions] = useState<PrintDocumentDefinition[]>([]);
	const [loading, setLoading] = useState(false);
	const [isCreateOpen, setIsCreateOpen] = useState(false);
	const [form, setForm] = useState({ code: '', name: '', description: '', definitionCode: '' });
	const [creating, setCreating] = useState(false);
	const toast = useToast();
	const navigate = useNavigate();

	const load = async () => {
		setLoading(true);
		try {
			const [templates, defs] = await Promise.all([getPrintTemplates(), getPrintDocumentDefinitions()]);
			setItems(templates);
			setDefinitions(defs);
		} catch (err) {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			setLoading(false);
		}
	};

	useEffect(() => {
		void load();
	}, []);

	const definitionOptions = useMemo(
		() =>
			definitions.filter(
				(d) => !items.some((t) => t.code.toLowerCase() === d.code.toLowerCase())
			),
		[definitions, items]
	);

	const handleCreate = async () => {
		const def = definitions.find((d) => d.code === form.definitionCode);
		if (!def) {
			toast({ status: 'error', title: 'Chọn loại tài liệu' });
			return;
		}
		setCreating(true);
		try {
			await createPrintTemplate({
				code: form.definitionCode, // code trùng definition để renderer tìm được DataProvider
				name: form.name,
				description: form.description || null,
				content: buildTemplate(defaultBuilderOptions), // sinh từ builder để mở editor là vào chế độ đơn giản
			});
			toast({ status: 'success', title: 'Đã tạo template' });
			setIsCreateOpen(false);
			setForm({ code: '', name: '', description: '', definitionCode: '' });
			void load();
		} catch (err) {
			// Toast error đã được xử lý tự động
		} finally {
			setCreating(false);
		}
	};

	return (
		<Box w="100%" display="flex" flexDirection="column">
			<PageHeader
				title="Mẫu in"
				description="Quản lý mẫu in chứng từ — chỉnh sửa nội dung, phiên bản và khổ giấy"
				actions={
					<Button
						leftIcon={<AddIcon />}
						colorScheme="blue"
						onClick={() => setIsCreateOpen(true)}
						isDisabled={definitionOptions.length === 0}
					>
						Thêm mẫu in
					</Button>
				}
			/>

			<Card overflow="hidden" display="flex" flexDirection="column" flex={{ md: '1' }} minH="0">
				<Box flex="1" minH="0" overflowY="auto" display={{ base: 'none', md: 'block' }}>
					<TableContainer>
						<Table size="sm">
							<Thead position="sticky" top={0} zIndex={10}>
								<Tr>
									<Th>Mã</Th>
									<Th>Tên mẫu in</Th>
									<Th>Loại</Th>
									<Th>Trạng thái</Th>
									<Th>Phạm vi</Th>
									<Th>Cập nhật</Th>
									<Th textAlign="right">Thao tác</Th>
								</Tr>
							</Thead>
							<Tbody>
								{items.map((t) => (
									<Tr key={t.id}>
										<Td fontSize="sm" color="gray.500" fontWeight={500}>
											{t.code}
										</Td>
										<Td fontSize="sm" fontWeight={600} color="gray.800">
											{t.name}
										</Td>
										<Td fontSize="sm" color="gray.600">
											{definitions.find((d) => d.code === t.code)?.name ?? t.code}
										</Td>
										<Td>{statusBadge(t.publishedVersion, t.isActive)}</Td>
										<Td>
											<Badge colorScheme={t.isGlobal ? 'purple' : 'blue'}>
												{t.isGlobal ? 'Dùng chung' : 'Cửa hàng'}
											</Badge>
										</Td>
										<Td fontSize="sm" color="gray.500">
											{t.lastModified ? new Date(t.lastModified).toLocaleString('vi-VN') : '—'}
										</Td>
										<Td textAlign="right">
											<Button
												size="sm"
												variant="ghost"
												colorScheme="blue"
												leftIcon={<EditIcon />}
												onClick={() => navigate(`/app/printing/${t.id}`)}
											>
												Chỉnh sửa
											</Button>
										</Td>
									</Tr>
								))}
							</Tbody>
						</Table>
					</TableContainer>
				</Box>

				{/* Cards — phone/tablet */}
				<Box display={{ base: 'block', md: 'none' }} flex="1" overflowY="auto">
					{items.map((t) => (
						<Box
							key={t.id}
							px={4}
							py={3}
							borderBottom="1px solid"
							borderColor="gray.100"
							cursor="pointer"
							onClick={() => navigate(`/app/printing/${t.id}`)}
						>
							<Flex justify="space-between" align="flex-start" gap={2}>
								<Box minW={0}>
									<Text fontSize="sm" fontWeight={700} color="gray.900" noOfLines={1}>
										{t.name}
									</Text>
									<Text fontSize="xs" color="gray.400">
										{t.code}
									</Text>
								</Box>
								{statusBadge(t.publishedVersion, t.isActive)}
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
							icon={<FiFileText />}
							title="Chưa có mẫu in nào"
							description="Mẫu in mặc định sẽ xuất hiện sau khi khởi tạo hệ thống, hoặc thêm mới từ danh sách loại tài liệu."
						/>
					)
				)}
			</Card>

			<Modal isOpen={isCreateOpen} onClose={() => setIsCreateOpen(false)} size="lg">
				<ModalOverlay />
				<ModalContent>
					<ModalHeader>Thêm mẫu in</ModalHeader>
					<ModalCloseButton />
					<ModalBody display="flex" flexDirection="column" gap={4}>
						<FormControl isRequired>
							<FormLabel>Loại tài liệu</FormLabel>
							<Select
								placeholder="Chọn loại tài liệu…"
								value={form.definitionCode}
								onChange={(e) => setForm({ ...form, definitionCode: e.target.value })}
							>
								{definitionOptions.map((d) => (
									<option key={d.code} value={d.code}>
										{d.name} ({d.code})
									</option>
								))}
							</Select>
						</FormControl>
						<FormControl isRequired>
							<FormLabel>Tên mẫu in</FormLabel>
							<Input
								value={form.name}
								onChange={(e) => setForm({ ...form, name: e.target.value })}
								placeholder="VD: Hóa đơn giặt ủi"
							/>
						</FormControl>
						<FormControl>
							<FormLabel>Mô tả</FormLabel>
							<Textarea
								value={form.description}
								onChange={(e) => setForm({ ...form, description: e.target.value })}
								rows={2}
							/>
						</FormControl>
					</ModalBody>
					<ModalFooter>
						<Button onClick={() => setIsCreateOpen(false)}>Huỷ</Button>
						<Button
							colorScheme="blue"
							ml={2}
							isLoading={creating}
							isDisabled={!form.definitionCode || !form.name.trim()}
							onClick={handleCreate}
						>
							Tạo
						</Button>
					</ModalFooter>
				</ModalContent>
			</Modal>

			{!loading && definitionOptions.length === 0 && items.length === 0 && (
				<Text fontSize="sm" color="gray.400" mt={2}>
					<FiInbox style={{ display: 'inline', marginRight: 4 }} />
					Chưa có loại tài liệu nào khả dụng.
				</Text>
			)}
		</Box>
	);
};

export default List;
