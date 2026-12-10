import React, { useState } from 'react';
import {
	Box,
	Button,
	Divider,
	FormControl,
	FormHelperText,
	FormLabel,
	Grid,
	Heading,
	Input,
	Modal,
	ModalBody,
	ModalCloseButton,
	ModalContent,
	ModalHeader,
	ModalOverlay,
	Stack,
	Text,
} from '@chakra-ui/react';
import { useAuthStore } from '../store/auth';
import { changePassword } from '../api/profile';
import { useToast } from '../hooks/useToast';

type Props = {
	isOpen: boolean;
	onClose: () => void;
	userRoleLabel?: string;
};

/** Modal hồ sơ: thông tin cơ bản (chỉ xem) + đổi mật khẩu. */
const ProfileModal: React.FC<Props> = ({ isOpen, onClose, userRoleLabel }) => {
	const user = useAuthStore((s) => s.user);
	const toast = useToast();
	const [currentPassword, setCurrentPassword] = useState('');
	const [newPassword, setNewPassword] = useState('');
	const [confirmPassword, setConfirmPassword] = useState('');
	const [loading, setLoading] = useState(false);

	const resetForm = () => {
		setCurrentPassword('');
		setNewPassword('');
		setConfirmPassword('');
	};

	const handleClose = () => {
		resetForm();
		onClose();
	};

	const handleSubmit = async (e: React.FormEvent) => {
		e.preventDefault();
		if (newPassword !== confirmPassword) {
			toast({ status: 'error', title: 'Xác nhận mật khẩu không khớp' });
			return;
		}
		setLoading(true);
		try {
			await changePassword(currentPassword, newPassword);
			toast({ status: 'success', title: 'Đổi mật khẩu thành công' });
			handleClose();
		} catch {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			setLoading(false);
		}
	};

	return (
		<Modal isOpen={isOpen} onClose={handleClose} size="lg">
			<ModalOverlay />
			<ModalContent>
				<ModalHeader>Hồ sơ của tôi</ModalHeader>
				<ModalCloseButton />
				<ModalBody pb={6}>
					{/* Thông tin cơ bản — chỉ xem, sửa qua quản lý nhân viên */}
					<Grid templateColumns="130px 1fr" gap={2} fontSize="sm" mb={6}>
						<Text color="gray.500">Tài khoản</Text>
						<Text fontWeight={600}>{user?.userName || '—'}</Text>
						<Text color="gray.500">Email</Text>
						<Text fontWeight={600}>{user?.email || '—'}</Text>
						<Text color="gray.500">Cửa hàng</Text>
						<Text fontWeight={600}>{user?.companyName || '—'}</Text>
						<Text color="gray.500">Vai trò</Text>
						<Text fontWeight={600}>{userRoleLabel || 'Người dùng'}</Text>
					</Grid>
					<Divider mb={6} />

					<Heading size="sm" mb={4}>
						Đổi mật khẩu
					</Heading>
					<Box as="form" onSubmit={handleSubmit}>
						<Stack spacing={4}>
							<FormControl isRequired>
								<FormLabel fontSize="sm">Mật khẩu hiện tại</FormLabel>
								<Input
									type="password"
									value={currentPassword}
									onChange={(e) => setCurrentPassword(e.target.value)}
								/>
							</FormControl>
							<FormControl isRequired>
								<FormLabel fontSize="sm">Mật khẩu mới</FormLabel>
								<Input
									type="password"
									value={newPassword}
									onChange={(e) => setNewPassword(e.target.value)}
								/>
								<FormHelperText>Tối thiểu 8 ký tự, có ít nhất 1 chữ số.</FormHelperText>
							</FormControl>
							<FormControl isRequired>
								<FormLabel fontSize="sm">Nhập lại mật khẩu mới</FormLabel>
								<Input
									type="password"
									value={confirmPassword}
									onChange={(e) => setConfirmPassword(e.target.value)}
								/>
							</FormControl>
							<Button type="submit" colorScheme="blue" isLoading={loading} alignSelf="flex-end">
								Đổi mật khẩu
							</Button>
						</Stack>
					</Box>
				</ModalBody>
			</ModalContent>
		</Modal>
	);
};

export default ProfileModal;
