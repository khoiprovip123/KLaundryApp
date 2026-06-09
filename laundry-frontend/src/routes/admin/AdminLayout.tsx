import { Outlet } from 'react-router-dom';
import { Box } from '@chakra-ui/react';
import { AdminSidebar } from './AdminSidebar';
import { AdminHeader } from './AdminHeader';

export const AdminLayout = () => (
  <Box minH="100vh" display="flex">
    <AdminSidebar />
    <Box flex="1" display="flex" flexDirection="column">
      <AdminHeader />
      <Box p="6" flex="1" overflow="auto">
        <Outlet />
      </Box>
    </Box>
  </Box>
);
