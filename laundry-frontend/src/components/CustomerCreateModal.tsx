import {
	Box,
	Button,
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
	Stack,
} from '@chakra-ui/react';
import React, { useEffect, useState } from 'react';
import type { CreateCustomerRequest } from '../api/customers';
import { createCustomer } from '../api/customers';
import { useToast } from '../hooks/useToast';
import AddressAutocomplete, { type AddressSuggestion } from './AddressAutocomplete';

type Props = {
	isOpen: boolean;
	onClose: () => void;
	onSuccess?: () => void;
	/** Điền sẵn từ từ khóa đang tìm (VD empty-state "tạo nhanh" trên trang danh sách). */
	prefill?: { name?: string; phoneLastThreeDigits?: string };
};

const CustomerCreateModal: React.FC<Props> = ({ isOpen, onClose, onSuccess, prefill }) => {
	const [form, setForm] = useState<CreateCustomerRequest>({
		name: '',
		phone: '',
		phoneLastThreeDigits: '',
		address: '',
	});
	const [loading, setLoading] = useState(false);
	const toast = useToast();

	useEffect(() => {
		if (isOpen && prefill) {
			setForm((s) => ({
				...s,
				name: prefill.name || s.name,
				phoneLastThreeDigits: prefill.phoneLastThreeDigits || s.phoneLastThreeDigits,
			}));
		}
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [isOpen]);

	const handleAddressSelect = (address: AddressSuggestion) => {
		// Có thể lưu thêm thông tin địa chỉ chi tiết nếu cần
		// Ví dụ: cityCode, districtCode, wardCode từ address object
		if (address.address.city) {
			// Có thể cập nhật form với thông tin chi tiết hơn
		}
	};

	const update = <K extends keyof CreateCustomerRequest>(k: K, v: CreateCustomerRequest[K]) =>
		setForm((s) => ({ ...s, [k]: v }));

	const handlePhoneChange = (value: string) => {
		setForm((s) => {
			const updated = { ...s, phone: value };
			// Tự động điền 3 số cuối nếu chưa có
			if (!updated.phoneLastThreeDigits) {
				const digits = value.replace(/[^\d]/g, '');
				if (digits.length >= 3) updated.phoneLastThreeDigits = digits.slice(-3);
			}
			return updated;
		});
	};

	const handleSubmit = async (e: React.FormEvent) => {
		e.preventDefault();
		setLoading(true);
		try {
			await createCustomer(form);
			toast({ status: 'success', title: 'Tạo khách hàng thành công' });
			onClose();
			// Reset form
			setForm({
				name: '',
				phone: '',
				address: '',
				phoneLastThreeDigits: '',
			});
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
					<ModalHeader>Thêm khách hàng mới</ModalHeader>
					<ModalCloseButton />
					<ModalBody>
						<Stack spacing={4}>
							{/* Tên + 3 số cuối đặt ngang một hàng */}
							<Flex gap={3} align="flex-end">
								<FormControl isRequired flex={1}>
									<FormLabel>Tên khách hàng</FormLabel>
									<Input placeholder="Nhập tên khách hàng" value={form.name} onChange={(e) => update('name', e.target.value)} />
								</FormControl>
								<FormControl isRequired w="160px" flexShrink={0}>
									<FormLabel whiteSpace="nowrap">3 số cuối SĐT</FormLabel>
									<Input
										value={form.phoneLastThreeDigits ?? ''}
										onChange={(e) => {
											// Chỉ cho phép nhập số và tối đa 3 ký tự
											const value = e.target.value.replace(/[^\d]/g, '').slice(0, 3);
											update('phoneLastThreeDigits', value);
										}}
										maxLength={3}
										placeholder="Ví dụ: 123"
									/>
								</FormControl>
							</Flex>
							<FormControl>
								<FormLabel>SĐT (tùy chọn)</FormLabel>
								<Input value={form.phone} onChange={(e) => handlePhoneChange(e.target.value)} />
							</FormControl>
							<FormControl>
								<FormLabel>Địa chỉ</FormLabel>
								<AddressAutocomplete
									value={form.address ?? ''}
									onChange={(value) => update('address', value)}
									onSelect={handleAddressSelect}
									placeholder="Nhập địa chỉ"
								/>
							</FormControl>
						</Stack>
					</ModalBody>
					<ModalFooter>
						<Button 
							mr={3} 
							onClick={onClose}
							_focus={{ boxShadow: 'none', outline: 'none' }}
						>
							Hủy
						</Button>
						<Button 
							type="submit" 
							colorScheme="blue" 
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

export default CustomerCreateModal;

