import React, { useEffect, useState } from 'react';
import {
	Badge,
	Box,
	Button,
	Card,
	FormControl,
	FormLabel,
	Flex,
	IconButton,
	Input,
	Modal,
	ModalBody,
	ModalCloseButton,
	ModalContent,
	ModalFooter,
	ModalHeader,
	ModalOverlay,
	Radio,
	RadioGroup,
	SimpleGrid,
	Text,
	useDisclosure,
	VStack,
} from '@chakra-ui/react';
import { AddIcon, EditIcon } from '@chakra-ui/icons';
import { FiTag } from 'react-icons/fi';
import PageHeader from '../../components/ui/PageHeader';
import FinanceTabs from './FinanceTabs';
import EmptyState from '../../components/ui/EmptyState';
import { ProtectedButton } from '../../components/ProtectedButton';
import { useToast } from '../../hooks/useToast';
import {
	createFinanceCategory,
	getFinanceCategories,
	setFinanceCategoryActive,
	updateFinanceCategory,
	type FinanceCategoryDto,
} from '../../api/finance';
import { Permissions } from '../../constants/permissions';

const Categories: React.FC = () => {
	const toast = useToast();
	const [items, setItems] = useState<FinanceCategoryDto[]>([]);
	const [loading, setLoading] = useState(false);
	const { isOpen, onOpen, onClose } = useDisclosure();
	const [editing, setEditing] = useState<FinanceCategoryDto | null>(null);
	const [name, setName] = useState('');
	const [kind, setKind] = useState('expense');
	const [saving, setSaving] = useState(false);

	const load = async () => {
		setLoading(true);
		try {
			const res = await getFinanceCategories();
			setItems(res.items ?? []);
		} catch {
			// handled
		} finally {
			setLoading(false);
		}
	};

	useEffect(() => {
		void load();
	}, []);

	const openCreate = () => {
		setEditing(null);
		setName('');
		setKind('expense');
		onOpen();
	};

	const openEdit = (c: FinanceCategoryDto) => {
		setEditing(c);
		setName(c.name);
		onOpen();
	};

	const submit = async () => {
		if (!name.trim()) {
			toast({ status: 'error', title: 'Nhập tên danh mục' });
			return;
		}
		setSaving(true);
		try {
			if (editing) await updateFinanceCategory(editing.id, name.trim());
			else await createFinanceCategory({ name: name.trim(), kind });
			toast({ status: 'success', title: 'Đã lưu danh mục' });
			onClose();
			await load();
		} catch {
			// handled
		} finally {
			setSaving(false);
		}
	};

	const toggleActive = async (c: FinanceCategoryDto) => {
		try {
			await setFinanceCategoryActive(c.id, !c.active);
			await load();
		} catch {
			// handled
		}
	};

	const group = (k: string) => items.filter((c) => c.kind === k);

	const renderList = (k: string, title: string) => (
		<Box flex={1} minW="280px">
			<Text fontWeight={700} mb={3}>
				{title}
			</Text>
			{group(k).length === 0 ? (
				<Text fontSize="sm" color="gray.400">
					Chưa có danh mục
				</Text>
			) : (
				<VStack align="stretch" spacing={2}>
					{group(k).map((c) => (
						<Flex key={c.id} borderWidth="1px" borderRadius="md" px={3} py={2} align="center" justify="space-between" opacity={c.active ? 1 : 0.5}>
							<Flex align="center" gap={2} minW={0}>
								<Box minW={0}>
									<Text fontSize="sm" fontWeight={500}>
										{c.name}
									</Text>
									<Text fontSize="xs" color="gray.400">
										{c.usageCount > 0 ? `${c.usageCount} giao dịch tháng này` : 'Chưa phát sinh tháng này'}
									</Text>
								</Box>
								{!c.active && (
									<Badge colorScheme="gray" size="sm">
										Ngừng dùng
									</Badge>
								)}
							</Flex>
							<Flex gap={1}>
								<ProtectedButton permission={Permissions.Finance_Categories}>
									<IconButton aria-label="Đổi tên" title="Đổi tên" icon={<EditIcon />} size="sm" variant="ghost" colorScheme="blue" onClick={() => openEdit(c)} />
								</ProtectedButton>
								<ProtectedButton permission={Permissions.Finance_Categories}>
									<Button size="sm" variant="ghost" onClick={() => toggleActive(c)}>
										{c.active ? 'Ngừng dùng' : 'Dùng lại'}
									</Button>
								</ProtectedButton>
							</Flex>
						</Flex>
					))}
				</VStack>
			)}
		</Box>
	);

	return (
		<Box w="100%" display="flex" flexDirection="column" gap={4}>
			<PageHeader
				title="Danh mục thu/chi"
				description="Danh mục dùng khi ghi khoản thu, khoản chi. Danh mục đã dùng không xóa — chỉ ngừng sử dụng."
				actions={
					<ProtectedButton permission={Permissions.Finance_Categories} leftIcon={<AddIcon />} colorScheme="blue" onClick={openCreate}>
						Thêm danh mục
					</ProtectedButton>
				}
			/>

			<FinanceTabs />
			<Card>
				<Box p={{ base: 4, md: 5 }}>
					{loading ? (
						<Text fontSize="sm" color="gray.400">
							Đang tải…
						</Text>
					) : items.length === 0 ? (
						<EmptyState icon={<FiTag />} title="Chưa có danh mục" description="Thêm danh mục chi/đơn thu để ghi sổ nhanh hơn." />
					) : (
						<Flex gap={8} direction={{ base: 'column', md: 'row' }} flexWrap="wrap">
							{renderList('expense', 'Danh mục chi')}
							{renderList('income', 'Danh mục thu')}
						</Flex>
					)}
				</Box>
			</Card>

			<Modal isOpen={isOpen} onClose={onClose} size="sm">
				<ModalOverlay />
				<ModalContent>
					<ModalHeader>{editing ? 'Đổi tên danh mục' : 'Thêm danh mục'}</ModalHeader>
					<ModalCloseButton />
					<ModalBody>
						<VStack spacing={3} align="stretch">
							{!editing && (
								<FormControl>
									<FormLabel>Loại</FormLabel>
									<RadioGroup value={kind} onChange={setKind}>
										<SimpleGrid columns={2} spacing={2}>
											<Radio value="expense">Danh mục chi</Radio>
											<Radio value="income">Danh mục thu</Radio>
										</SimpleGrid>
									</RadioGroup>
								</FormControl>
							)}
							<FormControl isRequired>
								<FormLabel>Tên danh mục</FormLabel>
								<Input value={name} onChange={(e) => setName(e.target.value)} placeholder="vd: Tiền điện" />
							</FormControl>
						</VStack>
					</ModalBody>
					<ModalFooter>
						<Button variant="ghost" mr={3} onClick={onClose}>
							Đóng
						</Button>
						<Button colorScheme="blue" onClick={submit} isLoading={saving}>
							Lưu
						</Button>
					</ModalFooter>
				</ModalContent>
			</Modal>
		</Box>
	);
};

export default Categories;
