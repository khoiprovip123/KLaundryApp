import React, { useCallback, useEffect, useState } from 'react';
import {
	Button,
	FormControl,
	FormLabel,
	Icon,
	Input,
	Modal,
	ModalBody,
	ModalCloseButton,
	ModalContent,
	ModalFooter,
	ModalHeader,
	ModalOverlay,
	Select,
	HStack,
	Text,
	useDisclosure,
} from '@chakra-ui/react';
import { FiInfo, FiPlus } from 'react-icons/fi';
import { getServiceCategories, createServiceCategory } from '../api/serviceCategories';
import type { ServiceCategoryDto } from '../api/serviceCategories';
import { useToast } from '../hooks/useToast';

type Props = {
	value: string | null;
	onChange: (categoryId: string | null) => void;
	/** Gọi lại khi danh sách loại thay đổi (tạo/sửa ở chỗ khác) */
	onListChanged?: (categories: ServiceCategoryDto[]) => void;
};

/**
 * Select Loại dịch vụ + nút "Thêm loại" tạo nhanh ngay tại chỗ.
 * Dùng chung cho form/modal tạo & sửa dịch vụ.
 */
const ServiceCategorySelect: React.FC<Props> = ({ value, onChange, onListChanged }) => {
	const [categories, setCategories] = useState<ServiceCategoryDto[]>([]);
	const { isOpen, onOpen, onClose } = useDisclosure();
	const [newName, setNewName] = useState('');
	const [creating, setCreating] = useState(false);
	const toast = useToast();

	const reload = useCallback(async () => {
		try {
			const res = await getServiceCategories();
			const list = (res.items ?? []).filter((c) => c.active);
			setCategories(list);
			onListChanged?.(list);
		} catch {
			// Toast lỗi đã xử lý bởi http wrapper
		}
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, []);

	useEffect(() => {
		void reload();
	}, [reload]);

	const handleQuickCreate = async () => {
		if (!newName.trim()) return;
		setCreating(true);
		try {
			const created = await createServiceCategory(newName.trim());
			await reload();
			onChange(created.id); // chọn luôn loại vừa tạo
			toast({ status: 'success', title: `Đã thêm loại "${created.name}"` });
			onClose();
			setNewName('');
		} catch {
			// Toast lỗi đã xử lý bởi http wrapper
		} finally {
			setCreating(false);
		}
	};

	return (
		<>
			<FormControl>
				<FormLabel>Loại dịch vụ</FormLabel>
				<HStack align="center" gap={3}>
					<Select
						flex="1"
						value={value ?? ''}
						onChange={(e) => onChange(e.target.value || null)}
						placeholder="Chưa phân loại"
					>
						{categories.map((c) => (
							<option key={c.id} value={c.id}>
								{c.name}
							</option>
						))}
					</Select>
					<Button
						leftIcon={<FiPlus size={15} />}
						variant="outline"
						colorScheme="blue"
						onClick={onOpen}
						flexShrink={0}
						_focus={{ boxShadow: 'none', outline: 'none' }}
					>
						Thêm loại
					</Button>
				</HStack>
				<HStack mt={1.5} spacing={1.5} align="flex-start">
					<Icon as={FiInfo} boxSize={3.5} color="gray.400" mt="2px" flexShrink={0} />
					<Text fontSize="xs" color="gray.500" lineHeight={1.4}>
						Nhấn + để thêm nhanh loại mới — dùng để nhóm dịch vụ trên màn hình tạo đơn
					</Text>
				</HStack>
			</FormControl>

			<Modal isOpen={isOpen} onClose={onClose} size="sm" isCentered>
				<ModalOverlay />
				<ModalContent>
					<ModalHeader>Thêm loại dịch vụ</ModalHeader>
					<ModalCloseButton />
					<ModalBody>
						<FormControl isRequired>
							<FormLabel>Tên loại</FormLabel>
							<Input
								value={newName}
								onChange={(e) => setNewName(e.target.value)}
								placeholder="VD: Giặt hấp cao cấp"
								autoFocus
								onKeyDown={(e) => e.key === 'Enter' && handleQuickCreate()}
							/>
						</FormControl>
					</ModalBody>
					<ModalFooter>
						<Button variant="outline" mr={3} onClick={onClose} _focus={{ boxShadow: 'none', outline: 'none' }}>
							Hủy
						</Button>
						<Button
							colorScheme="blue"
							isLoading={creating}
							onClick={handleQuickCreate}
							_focus={{ boxShadow: 'none', outline: 'none' }}
						>
							Thêm
						</Button>
					</ModalFooter>
				</ModalContent>
			</Modal>
		</>
	);
};

export default ServiceCategorySelect;
