import React, { useEffect, useState } from 'react';
import PageHeader from '../../components/ui/PageHeader';
import { Box, Button, FormControl, FormLabel, HStack, Input, Stack, Switch } from '@chakra-ui/react';
import { useToast } from '../../hooks/useToast';
import { getCustomerById, updateCustomer } from '../../api/customers';
import type { UpdateCustomerRequest } from '../../api/customers';
import { useNavigate, useParams } from 'react-router-dom';
import Breadcrumb from '../../components/Breadcrumb';
import AddressSuggest from '../../components/AddressSuggest';

const CustomerEdit: React.FC = () => {
	const params = useParams<{ id: string }>();
	const id = params.id!;
	const [form, setForm] = useState<UpdateCustomerRequest>({
		id,
		name: '',
		phone: '',
		phoneLastThreeDigits: '',
		address: '',
		active: true,
	});
	const [loading, setLoading] = useState(false);
	// Chỉ cho lưu khi đã tải xong dữ liệu hiện tại — tránh ghi đè bằng form rỗng khi API lỗi.
	const [loaded, setLoaded] = useState(false);
	const toast = useToast();
	const navigate = useNavigate();

	useEffect(() => {
		(async () => {
			try {
				const data = await getCustomerById(id);
				setForm({
					id,
					name: data.name,
					phone: data.phone,
					phoneLastThreeDigits: data.phoneLastThreeDigits ?? '',
					address: data.address ?? '',
					dateOfBirth: data.dateOfBirth ? data.dateOfBirth.substring(0, 10) : null,
					active: data.active,
				});
				setLoaded(true);
			} catch (err: any) {
				// Toast error đã được xử lý tự động bởi http wrapper
			}
		})();
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [id]);

	const update = <K extends keyof UpdateCustomerRequest>(k: K, v: UpdateCustomerRequest[K]) =>
		setForm((s) => ({ ...s, [k]: v }));

	// Hàm tự động lấy 3 số cuối từ số điện thoại
	const extractLastThreeDigits = (phone: string): string => {
		if (!phone) return '';
		// Tìm tất cả các chuỗi số trong phone
		const digitsOnly = phone.match(/\d+/g);
		if (digitsOnly && digitsOnly.length > 0) {
			const lastMatch = digitsOnly[digitsOnly.length - 1];
			if (lastMatch.length >= 3) {
				return lastMatch.substring(lastMatch.length - 3);
			} else if (lastMatch.length > 0) {
				return lastMatch;
			}
		}
		return '';
	};

	// Xử lý khi thay đổi số điện thoại
	const handlePhoneChange = (value: string) => {
		update('phone', value);
		// Nếu chưa có phoneLastThreeDigits hoặc đang rỗng, tự động điền từ phone
		if (!form.phoneLastThreeDigits || form.phoneLastThreeDigits === '') {
			const lastThree = extractLastThreeDigits(value);
			if (lastThree) {
				update('phoneLastThreeDigits', lastThree);
			}
		}
	};

	const handleSubmit = async (e: React.FormEvent) => {
		e.preventDefault();
		setLoading(true);
		try {
			await updateCustomer(id, form);
			toast({ status: 'success', title: 'Cập nhật thành công' });
			navigate('/customers');
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			setLoading(false);
		}
	};

	return (
		<Box className="flex flex-col h-full w-full">
			<PageHeader
				title="Sửa khách hàng"
				breadcrumb={<Breadcrumb items={[{ label: 'Khách hàng', to: '/app/customers' }, { label: 'Sửa' }]} />}
			/>

			<div className="flex-1 w-full overflow-auto">
				<div className="bg-white w-full h-full rounded-lg border border-gray-200 flex flex-col overflow-hidden p-4">
					<Box as="form" onSubmit={handleSubmit} className="h-full flex flex-col">
						<Stack spacing={4} className="flex-1">
							<FormControl isRequired>
								<FormLabel>Tên khách hàng</FormLabel>
								<Input value={form.name} onChange={(e) => update('name', e.target.value)} />
							</FormControl>
							<FormControl isRequired>
								<FormLabel>SĐT</FormLabel>
								<Input 
									value={form.phone} 
									onChange={(e) => handlePhoneChange(e.target.value)} 
									placeholder="VD: 0123456789"
								/>
							</FormControl>
							<FormControl>
								<FormLabel>3 số cuối SĐT (để tìm kiếm nhanh)</FormLabel>
								<Input 
									value={form.phoneLastThreeDigits ?? ''} 
									onChange={(e) => {
										// Chỉ cho phép nhập số và tối đa 3 ký tự
										const value = e.target.value.replace(/[^\d]/g, '').slice(0, 3);
										update('phoneLastThreeDigits', value);
									}}
									maxLength={3}
									placeholder="Tự động điền từ SĐT hoặc nhập thủ công"
									disabled={!!form.phone && extractLastThreeDigits(form.phone) === form.phoneLastThreeDigits}
								/>
							</FormControl>
							<FormControl>
								<FormLabel>Địa chỉ</FormLabel>
								<AddressSuggest
									value={form.address ?? ''}
									onChange={(v) => update('address', v)}
									placeholder="Gõ tên phường/xã hoặc tỉnh để gợi ý — thêm số nhà, tên đường phía trước"
								/>
							</FormControl>
							<FormControl>
								<FormLabel>Ngày sinh (dùng cho khuyến mãi sinh nhật)</FormLabel>
								<Input
									type="date"
									value={form.dateOfBirth ?? ''}
									onChange={(e) => update('dateOfBirth', e.target.value || null)}
								/>
							</FormControl>
							<FormControl display="flex" alignItems="center">
								<FormLabel mb="0">Active</FormLabel>
								<Switch isChecked={form.active} onChange={(e) => update('active', e.target.checked)} />
							</FormControl>
							<HStack mt="auto" pt={4}>
								<Button variant="ghost" onClick={() => navigate('/customers')}
									_focus={{ boxShadow: 'none', outline: 'none' }}
								>
									Hủy
								</Button>
								<Button
									type="submit"
									colorScheme="blue"
									isLoading={loading}
									isDisabled={!loaded}
									_focus={{ boxShadow: 'none', outline: 'none' }}
								>
									Lưu
								</Button>
							</HStack>
						</Stack>
					</Box>
				</div>
			</div>
		</Box>
	);
};

export default CustomerEdit;


