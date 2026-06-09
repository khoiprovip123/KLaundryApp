import { Box, Text, VStack } from '@chakra-ui/react';
import { NavLink, useLocation } from 'react-router-dom';
import { adminNavConfig } from './navConfig';

export const AdminSidebar = () => {
  const location = useLocation();

  return (
    <Box w="250px" bg="gray.900" color="white" p="4">
      <Text fontSize="xl" fontWeight="bold" mb="8" color="blue.400">
        Admin Panel
      </Text>

      <VStack spacing="2" align="stretch">
        {adminNavConfig.map((item) => (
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
