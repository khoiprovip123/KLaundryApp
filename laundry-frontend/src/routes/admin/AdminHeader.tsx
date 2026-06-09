import { Box, HStack, Text, Button } from '@chakra-ui/react';
import { useNavigate } from 'react-router-dom';
import { useAuthStore } from '../../store/auth';

export const AdminHeader = () => {
  const navigate = useNavigate();
  const { user, logout } = useAuthStore();

  const handleLogout = () => {
    logout();
    navigate('/admin/login');
  };

  return (
    <Box bg="white" borderBottom="1px" borderColor="gray.200" p="4">
      <HStack justify="space-between">
        <Text fontWeight="bold">Admin Dashboard</Text>
        <HStack>
          <Text>{user?.userName}</Text>
          <Button size="sm" onClick={handleLogout}>
            Logout
          </Button>
        </HStack>
      </HStack>
    </Box>
  );
};
