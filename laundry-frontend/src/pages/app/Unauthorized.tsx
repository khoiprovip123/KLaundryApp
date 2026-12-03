import { Box, Button, Flex, Icon, Text } from '@chakra-ui/react';
import { FiLock } from 'react-icons/fi';
import { useNavigate } from 'react-router-dom';

export const AppUnauthorized = () => {
	const navigate = useNavigate();

	return (
		<Flex direction="column" align="center" justify="center" minH="70vh" textAlign="center" px={4}>
			<Box display="flex" alignItems="center" justifyContent="center" w={14} h={14} borderRadius="full" bg="gray.100" color="gray.400" mb={5}>
				<Icon as={FiLock} boxSize={6} />
			</Box>
			<Text fontSize="xl" fontWeight={700} color="gray.900">
				Không có quyền truy cập
			</Text>
			<Text mt={2} mb={6} fontSize="sm" color="gray.500" maxW="sm">
				Tài khoản của bạn không được phép xem trang này. Liên hệ quản lý cửa hàng nếu cần cấp quyền.
			</Text>
			<Button colorScheme="blue" onClick={() => navigate('/app/dashboard')}>
				Về trang tổng quan
			</Button>
		</Flex>
	);
};

export default AppUnauthorized;
