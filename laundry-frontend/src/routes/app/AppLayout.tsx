import { Outlet } from 'react-router-dom';
import { Box } from '@chakra-ui/react';
import { AppSidebar } from './AppSidebar';
import { AppHeader } from './AppHeader';

export const AppLayout = () => (
  <Box minH="100vh" display="flex">
    <AppSidebar />
    <Box flex="1" display="flex" flexDirection="column">
      <AppHeader />
      <Box p="6" flex="1" overflow="auto">
        <Outlet />
      </Box>
    </Box>
  </Box>
);
