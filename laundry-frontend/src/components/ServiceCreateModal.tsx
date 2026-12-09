import React, { useState } from 'react';
import {
	Modal,
	ModalOverlay,
	ModalContent,
	ModalFooter,
	ModalBody,
	ModalCloseButton,
	Button,
	Flex,
	FormControl,
	FormLabel,
	Icon,
	Input,
	InputGroup,
	InputLeftElement,
	InputRightElement,
	Stack,
	Switch,
	Text,
	Textarea,
	Box,
	Divider,
	Heading,
} from '@chakra-ui/react';
import { FiDollarSign, FiInfo, FiSave, FiSettings } from 'react-icons/fi';
// @ts-ignore
import { FaTshirt } from 'react-icons/fa';
import { useToast } from '../hooks/useToast';
import { createService } from '../api/services';
import ServiceCategorySelect from './ServiceCategorySelect';
import type { CreateServiceRequest } from '../api/services';
import { formatPriceInput, parsePriceInput } from '../utils/currencyFormat';

type Props = {
	isOpen: boolean;
	onClose: () => void;
	onSuccess?: () => void;
};

/** Banner tiêu đề section (nền xanh nhạt + icon). */
const SectionBanner: React.FC<{ icon: any; title: string }> = ({ icon, title }) => (
	<Flex bg="blue.50" borderRadius="md" px={4} py={2.5} align="center" gap={2}>
		<Icon as={icon} color="blue.600" boxSize={4} />
		<Text fontWeight={700} fontSize="sm" color="blue.900">
			{title}
		</Text>
	</Flex>
);

/** Hàng toggle: switch + label đậm + mô tả nhỏ bên dưới. */
const ToggleRow: React.FC<{
	isChecked: boolean;
	onChange: (checked: boolean) => void;
	label: string;
	description: string;
}> = ({ isChecked, onChange, label, description }) => (
	<Flex align="flex-start" gap={3}>
		<Switch isChecked={isChecked} onChange={(e) => onChange(e.target.checked)} mt={1} />
		<Box>
			<Text fontSize="sm" fontWeight={600} color="gray.800">
				{label}
			</Text>
			<Text fontSize="xs" color="gray.500" mt={0.5}>
				{description}
			</Text>
		</Box>
	</Flex>
);

const ServiceCreateModal: React.FC<Props> = ({ isOpen, onClose, onSuccess }) => {
	const [form, setForm] = useState<Omit<CreateServiceRequest, 'defaultCode'>>({
		name: '',
		unitPrice: 0,
		unitOfMeasure: 'chiếc',
		isWeightBased: false,
		minimumWeight: null,
		minimumPrice: null,
		description: '',
		categoryId: null,
		active: true,
	});
	const [unitPriceDisplay, setUnitPriceDisplay] = useState<string>('');
	const [minimumPriceDisplay, setMinimumPriceDisplay] = useState<string>('');
	const [loading, setLoading] = useState(false);
	const toast = useToast();

	const update = <K extends keyof Omit<CreateServiceRequest, 'defaultCode'>>(k: K, v: Omit<CreateServiceRequest, 'defaultCode'>[K]) =>
		setForm((s) => ({ ...s, [k]: v }));

	const handleUnitPriceChange = (value: string) => {
		const formatted = formatPriceInput(value);
		setUnitPriceDisplay(formatted);
		const parsed = parsePriceInput(value);
		update('unitPrice', parsed);
	};

	const handleMinimumPriceChange = (value: string) => {
		const formatted = formatPriceInput(value);
		setMinimumPriceDisplay(formatted);
		const parsed = parsePriceInput(value);
		update('minimumPrice', parsed || null);
	};

	const handleSubmit = async (e: React.FormEvent) => {
		e.preventDefault();
		setLoading(true);
		try {
			// Đảm bảo gửi đầy đủ các trường
			const payload: CreateServiceRequest = {
				name: form.name,
				unitPrice: form.unitPrice,
				unitOfMeasure: form.unitOfMeasure || 'chiếc',
				isWeightBased: form.isWeightBased,
				minimumWeight: form.isWeightBased ? form.minimumWeight : null,
				minimumPrice: form.isWeightBased ? form.minimumPrice : null,
				description: form.description,
				categoryId: form.categoryId,
				active: form.active,
			};
			await createService(payload);
			toast({ status: 'success', title: 'Tạo dịch vụ thành công' });
			onClose();
			// Reset form
			setForm({
				name: '',
				unitPrice: 0,
				unitOfMeasure: 'chiếc',
				isWeightBased: false,
				minimumWeight: null,
				minimumPrice: null,
				description: '',
				categoryId: null,
				active: true,
			});
			setUnitPriceDisplay('');
			setMinimumPriceDisplay('');
			onSuccess?.();
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			setLoading(false);
		}
	};

	return (
		<Modal isOpen={isOpen} onClose={onClose} size="lg">
			<ModalOverlay />
			<ModalContent>
				<Box as="form" onSubmit={handleSubmit}>
					{/* Header: icon + tiêu đề + subtitle */}
					<Flex align="center" gap={3} px={6} pt={6} pb={2}>
						<Flex w={12} h={12} borderRadius="xl" bg="blue.50" align="center" justify="center" flexShrink={0}>
							<Icon as={FaTshirt} color="blue.500" boxSize={6} />
						</Flex>
						<Box flex="1" minW={0}>
							<Heading size="md" color="gray.900" letterSpacing="-0.01em">
								Thêm dịch vụ mới
							</Heading>
							<Text fontSize="sm" color="gray.500" mt={0.5}>
								Nhập thông tin dịch vụ để thêm vào hệ thống
							</Text>
						</Box>
					</Flex>
					<ModalCloseButton top={5} right={5} />

					<ModalBody px={6} pt={4}>
						<Stack spacing={4}>
							{/* ── Thông tin dịch vụ ── */}
							<SectionBanner icon={FiInfo} title="Thông tin dịch vụ" />

							<FormControl isRequired>
								<FormLabel>Tên dịch vụ</FormLabel>
								<Input
									value={form.name}
									onChange={(e) => update('name', e.target.value)}
									placeholder="Ví dụ: Giặt áo sơ mi"
								/>
							</FormControl>

							<ServiceCategorySelect value={form.categoryId ?? null} onChange={(v) => update('categoryId', v)} />

							<FormControl>
								<FormLabel>Mô tả</FormLabel>
								<Textarea
									value={form.description}
									onChange={(e) => update('description', e.target.value)}
									placeholder="Nhập mô tả dịch vụ (nếu có)..."
									rows={4}
								/>
							</FormControl>

							<Divider />

							{/* ── Cấu hình giá ── */}
							<SectionBanner icon={FiSettings} title="Cấu hình giá" />

							<FormControl isRequired>
								<FormLabel>Giá theo đơn vị (VND)</FormLabel>
								<InputGroup>
									<InputLeftElement pointerEvents="none" h="full">
										<Icon as={FiDollarSign} color="gray.400" />
									</InputLeftElement>
									<Input
										value={unitPriceDisplay}
										onChange={(e) => handleUnitPriceChange(e.target.value)}
										placeholder="1.000.000"
										type="text"
										inputMode="numeric"
										pl={9}
									/>
									<InputRightElement h="full" width="14" pointerEvents="none">
										<Text fontSize="sm" fontWeight={600} color="gray.500">
											VND
										</Text>
									</InputRightElement>
								</InputGroup>
							</FormControl>

							<ToggleRow
								isChecked={form.isWeightBased}
								onChange={(checked) => {
									update('isWeightBased', checked);
									if (checked) {
										update('unitOfMeasure', 'kg');
									} else {
										update('unitOfMeasure', 'chiếc');
										update('minimumWeight', null);
										update('minimumPrice', null);
										setMinimumPriceDisplay('');
									}
								}}
								label="Tính trên kg"
								description="Áp dụng giá theo trọng lượng (kg) thay vì theo lần dịch vụ"
							/>

							{form.isWeightBased && (
								<Stack spacing={4} pl={8}>
									<FormControl>
										<FormLabel>Số kg tối thiểu</FormLabel>
										<Input
											type="number"
											value={form.minimumWeight ?? ''}
											onChange={(e) => update('minimumWeight', e.target.value ? parseFloat(e.target.value) : null)}
											placeholder="VD: 2.5"
											step="0.1"
											min="0"
										/>
									</FormControl>
									<FormControl>
										<FormLabel>Số tiền tối thiểu (VNĐ)</FormLabel>
										<Input
											value={minimumPriceDisplay}
											onChange={(e) => handleMinimumPriceChange(e.target.value)}
											placeholder="VD: 50.000"
											type="text"
											inputMode="numeric"
										/>
										<Box mt={1} fontSize="xs" color="gray.500">
											Tự động điền trên FE, có thể tùy chỉnh khi tạo đơn hàng
										</Box>
									</FormControl>
								</Stack>
							)}

							<ToggleRow
								isChecked={form.active}
								onChange={(checked) => update('active', checked)}
								label="Hoạt động"
								description="Dịch vụ này sẽ được hiển thị và sử dụng trong hệ thống"
							/>
						</Stack>
					</ModalBody>

					<ModalFooter px={6} py={4} justifyContent="flex-end" gap={3}>
						<Button variant="outline" onClick={onClose} _focus={{ boxShadow: 'none', outline: 'none' }}>
							Hủy
						</Button>
						<Button
							type="submit"
							colorScheme="blue"
							leftIcon={<FiSave />}
							isLoading={loading}
							_focus={{ boxShadow: 'none', outline: 'none' }}
						>
							Lưu
						</Button>
					</ModalFooter>
				</Box>
			</ModalContent>
		</Modal>
	);
};

export default ServiceCreateModal;
