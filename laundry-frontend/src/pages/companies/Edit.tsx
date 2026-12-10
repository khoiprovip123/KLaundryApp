import {
    Box,
    Button,
    FormControl,
    FormLabel,
    HStack,
    Input,
    Stack,
    Switch,
    useToast,
} from '@chakra-ui/react';
import React, { useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import type { UpdateCompanyRequest } from '../../api/companies';
import { getCompanyById, updateCompany } from '../../api/companies';
import Breadcrumb from '../../components/Breadcrumb';
import PageHeader from '../../components/ui/PageHeader';

const CompanyEdit: React.FC = () => {
	const params = useParams<{ id: string }>();
	const id = params.id!;
	const [form, setForm] = useState<UpdateCompanyRequest>({
		id,
		companyName: '',
		ownerName: '',
		phone: '',
		subscriptionStartDate: new Date().toISOString().slice(0, 10),
		periodLockDate: null,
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
				const data = await getCompanyById(id);
				setForm({
					id,
					companyName: data.companyName,
					ownerName: data.ownerName,
					phone: data.phone,
					subscriptionStartDate: data.subscriptionStartDate.slice(0, 10),
					periodLockDate: data.periodLockDate ? data.periodLockDate.slice(0, 10) : null,
					active: data.active,
				});
				setLoaded(true);
			} catch (err: any) {
				// Toast error đã được xử lý tự động bởi http wrapper
			}
		})();
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [id]);

	const update = <K extends keyof UpdateCompanyRequest>(k: K, v: UpdateCompanyRequest[K]) =>
		setForm((s: UpdateCompanyRequest) => ({ ...s, [k]: v }));

	const handleSubmit = async (e: React.FormEvent) => {
		e.preventDefault();
		setLoading(true);
		try {
			await updateCompany(id, {
				...form,
				subscriptionStartDate: new Date(form.subscriptionStartDate).toISOString(),
				periodLockDate: form.periodLockDate ? new Date(form.periodLockDate).toISOString() : null,
			});
			toast({ status: 'success', title: 'Cập nhật thành công' });
			navigate('/companies');
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			setLoading(false);
		}
	};

	return (
		<Box className="flex flex-col h-full w-full">
			<PageHeader
				title="Sửa cửa hàng"
				breadcrumb={<Breadcrumb items={[{ label: 'Cửa hàng', to: '/admin/companies' }, { label: 'Sửa' }]} />}
			/>

			<div className="flex-1 w-full overflow-auto">
				<div className="bg-white w-full h-full rounded-lg border border-gray-200 flex flex-col overflow-hidden p-4">
					<Box as="form" onSubmit={handleSubmit} className="h-full flex flex-col">
						<Stack spacing={4} className="flex-1">
							<FormControl isRequired>
								<FormLabel>Tên cửa hàng</FormLabel>
								<Input value={form.companyName} onChange={(e: React.ChangeEvent<HTMLInputElement>) => update('companyName', e.target.value)} />
							</FormControl>
							<FormControl isRequired>
								<FormLabel>Chủ sở hữu</FormLabel>
								<Input value={form.ownerName} onChange={(e: React.ChangeEvent<HTMLInputElement>) => update('ownerName', e.target.value)} />
							</FormControl>
							<FormControl isRequired>
								<FormLabel>SĐT</FormLabel>
								<Input value={form.phone} onChange={(e: React.ChangeEvent<HTMLInputElement>) => update('phone', e.target.value)} />
							</FormControl>
							<HStack>
								<FormControl isRequired>
									<FormLabel>Ngày bắt đầu</FormLabel>
									<Input
										type="date"
										value={form.subscriptionStartDate}
										onChange={(e: React.ChangeEvent<HTMLInputElement>) => update('subscriptionStartDate', e.target.value)}
										lang="vi-VN"
									/>
								</FormControl>
								<FormControl>
									<FormLabel>Khóa kỳ</FormLabel>
									<Input
										type="date"
										value={form.periodLockDate ?? ''}
										onChange={(e: React.ChangeEvent<HTMLInputElement>) => update('periodLockDate', e.target.value || null)}
										lang="vi-VN"
									/>
								</FormControl>
							</HStack>
							<FormControl display="flex" alignItems="center">
								<FormLabel mb="0">Active</FormLabel>
								<Switch isChecked={form.active} onChange={(e: React.ChangeEvent<HTMLInputElement>) => update('active', e.target.checked)} />
							</FormControl>
							<HStack mt="auto" pt={4}>
								<Button variant="ghost" onClick={() => navigate('/companies')}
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

export default CompanyEdit;


