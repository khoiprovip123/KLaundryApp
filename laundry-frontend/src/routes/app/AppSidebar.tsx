import { Box, Text, VStack } from '@chakra-ui/react';
import { NavLink, useLocation } from 'react-router-dom';
import { useAuthStore } from '../../store/auth';
import { appNavConfig } from './navConfig';

export const AppSidebar = () => {
  const location = useLocation();
  const { hasPermission } = useAuthStore();

  const filteredNav = appNavConfig.filter((item) => {
    if (!item.permission) return true;
    return hasPermission(item.permission);
  });

  return (
    <Box w="250px" bg="gray.800" color="white" p="4">
      <Text fontSize="xl" fontWeight="bold" mb="4" color="blue.400">
        {useAuthStore.getState().user?.companyName || 'Laundry App'}
      </Text>

      <VStack spacing="2" align="stretch">
        {filteredNav.map((item) => (
          <NavLink
            key={item.path}
            to={item.path}
            style={{ textDecoration: 'none' }}
          >
            {({ isActive }) => (
              <Box
                p="3"
                borderRadius="md"
                bg={isActive ? 'blue.600' : 'transparent'}
                _hover={{ bg: 'blue.700' }}
                color="white"
              >
                <Text>{item.label}</Text>
              </Box>
            )}
          </NavLink>
        ))}
      </VStack>
    </Box>
  );
};
