import React from 'react';
import {
	Modal,
	ModalOverlay,
	ModalContent,
	ModalHeader,
	ModalFooter,
	ModalBody,
	Button,
	Text,
	VStack,
	Icon,
	Box,
} from '@chakra-ui/react';
import {
	WarningTwoIcon,
	InfoIcon,
	CheckCircleIcon,
	QuestionOutlineIcon,
	DeleteIcon,
} from '@chakra-ui/icons';

export type ConfirmModalType = 'info' | 'success' | 'warning' | 'error' | 'delete' | 'confirm';

export interface ConfirmModalProps {
	isOpen: boolean;
	onClose: () => void;
	onConfirm: () => void;
	title?: string;
	bodyText?: React.ReactNode;
	isLoading?: boolean;
	type?: ConfirmModalType;
	confirmText?: string;
	cancelText?: string;
}

const ConfirmModal: React.FC<ConfirmModalProps> = ({
	isOpen,
	onClose,
	onConfirm,
	title,
	bodyText,
	isLoading = false,
	type = 'confirm',
	confirmText,
	cancelText = 'Đóng',
}) => {
	const getConfig = () => {
		switch (type) {
			case 'delete':
				return {
					icon: DeleteIcon,
					color: 'red.500',
					bgIcon: 'red.100',
					buttonColor: 'red',
					defaultTitle: 'Xác nhận xóa',
					defaultConfirmText: 'Xác nhận',
				};
			case 'error':
				return {
					icon: WarningTwoIcon,
					color: 'red.500',
					bgIcon: 'red.100',
					buttonColor: 'red',
					defaultTitle: 'Lỗi',
					defaultConfirmText: 'Xác nhận',
				};
			case 'warning':
				return {
					icon: WarningTwoIcon,
					color: 'orange.500',
					bgIcon: 'orange.100',
					buttonColor: 'orange',
					defaultTitle: 'Cảnh báo',
					defaultConfirmText: 'Xác nhận',
				};
			case 'success':
				return {
					icon: CheckCircleIcon,
					color: 'green.500',
					bgIcon: 'green.100',
					buttonColor: 'green',
					defaultTitle: 'Thành công',
					defaultConfirmText: 'Xác nhận',
				};
			case 'info':
				return {
					icon: InfoIcon,
					color: 'blue.500',
					bgIcon: 'blue.100',
					buttonColor: 'blue',
					defaultTitle: 'Thông tin',
					defaultConfirmText: 'Đã hiểu',
				};
			case 'confirm':
			default:
				return {
					icon: QuestionOutlineIcon,
					color: 'blue.500',
					bgIcon: 'blue.100',
					buttonColor: 'blue',
					defaultTitle: 'Xác nhận',
					defaultConfirmText: 'Xác nhận',
				};
		}
	};

	const config = getConfig();

	return (
		<Modal isOpen={isOpen} onClose={onClose} isCentered size="md">
			<ModalOverlay />
			<ModalContent borderRadius="xl" overflow="hidden" boxShadow="xl">
				<ModalBody pt={8} pb={6} px={6} textAlign="center">
					<VStack spacing={4}>
						<Box
							w={16}
							h={16}
							borderRadius="full"
							bg={config.color}
							display="flex"
							alignItems="center"
							justifyContent="center"
							boxShadow="sm"
						>
							<Icon as={config.icon} color="white" boxSize={8} />
						</Box>
						<Text fontSize="xl" fontWeight="bold" color="gray.800" mt={2}>
							{title || config.defaultTitle}
						</Text>
						<Box color="gray.600" fontSize="md">
							{typeof bodyText === 'string' ? <Text>{bodyText}</Text> : bodyText}
						</Box>
					</VStack>
				</ModalBody>
				<ModalFooter justifyContent="center" pb={8} pt={0} gap={3}>
					<Button
						variant="outline"
						onClick={onClose}
						isDisabled={isLoading}
						w="120px"
						borderRadius="md"
						borderColor="gray.300"
						_hover={{ bg: 'gray.50' }}
						fontWeight="semibold"
					>
						{cancelText}
					</Button>
					<Button
						colorScheme={config.buttonColor}
						onClick={onConfirm}
						isLoading={isLoading}
						w="120px"
						borderRadius="md"
						fontWeight="semibold"
					>
						{confirmText || config.defaultConfirmText}
					</Button>
				</ModalFooter>
			</ModalContent>
		</Modal>
	);
};

export default ConfirmModal;
