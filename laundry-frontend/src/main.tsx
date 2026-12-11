import React, { Suspense, useEffect } from 'react';
import ReactDOM from 'react-dom/client';
import { ChakraProvider, useToast } from '@chakra-ui/react';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import {
  Alert,
  AlertDescription,
  AlertIcon,
  AlertTitle,
  Box,
  CloseButton,
  Spinner,
  type UseToastOptions,
} from '@chakra-ui/react';
import './style.css';
import theme from './theme';
import { AdminRoutes } from './routes/admin';
import { AppRoutes } from './routes/app';
import { legacyRedirectRoutes } from './routes/common';
import { AdminLogin } from './pages/admin/Login';
import { AppLogin } from './pages/app/Login';
import { useAuthStore } from './store/auth';
import { useToastStore } from './store/toast';
import { installNativeValidationMessages } from './utils/nativeValidation';

installNativeValidationMessages();

const ToastInitializer: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const toast = useToast();
  const setToast = useToastStore((s) => s.setToast);

  useEffect(() => {
    setToast(toast);
  }, [toast, setToast]);

  return <>{children}</>;
};

const LoadingFallback = () => (
  <Box display="flex" justifyContent="center" alignItems="center" minH="100vh" bg="gray.50">
    <Spinner size="xl" thickness="3px" color="blue.600" emptyColor="gray.200" />
  </Box>
);

// Toast mặc định của Chakra căn lề top (`alignItems: "start"`) và ghim nút X bằng
// position:absolute top:1 → icon/X "cao hơn" text. Render lại: mọi element căn
// giữa dọc, nút X nằm trong flow ngang hàng với nội dung.
const renderToast = (props: UseToastOptions & { onClose?: () => void }) => (
  <Alert
    status={props.status}
    variant={props.variant}
    colorScheme={props.colorScheme}
    alignItems="center"
    width="auto"
    borderRadius="md"
    boxShadow="lg"
    px={4}
    py={3}
    gap={1}
  >
    <AlertIcon />
    <Box flex="1" minW={0}>
      {props.title && <AlertTitle>{props.title}</AlertTitle>}
      {props.description && <AlertDescription display="block">{props.description}</AlertDescription>}
    </Box>
    {props.isClosable && <CloseButton size="sm" onClick={props.onClose} flexShrink={0} />}
  </Alert>
);

const RootApp: React.FC = () => {
  return (
    <ChakraProvider
      theme={theme}
      toastOptions={{
        defaultOptions: {
          position: 'top',
          duration: 4000,
          isClosable: true,
          variant: 'subtle',
          render: renderToast,
        },
      }}
    >
      <BrowserRouter>
        <ToastInitializer>
          <Suspense fallback={<LoadingFallback />}>
              <Routes>
                {/* Public routes - Login pages */}
                <Route path="/admin/login" element={<AdminLogin />} />
                <Route path="/app/login" element={<AppLogin />} />

                {/* Protected routes - Admin area */}
                <Route path="/admin/*" element={<AdminRoutes />} />

                {/* Protected routes - App area */}
                <Route path="/app/*" element={<AppRoutes />} />

                {/* Default redirect */}
                <Route path="/" element={<DefaultRedirect />} />

                {/* Legacy redirects for backward compatibility */}
                {legacyRedirectRoutes.map((route) => (
                  <Route key={route.path} path={route.path} element={route.element} />
                ))}

                {/* Catch all */}
                <Route path="*" element={<Navigate to="/" replace />} />
              </Routes>
            </Suspense>
          </ToastInitializer>
      </BrowserRouter>
    </ChakraProvider>
  );
};

const DefaultRedirect: React.FC = () => {
  const tokenType = useAuthStore((s) => s.tokenType);
  const isAuthenticated = useAuthStore((s) => s.isAuthenticated());

  if (!isAuthenticated) {
    return <Navigate to="/app/login" replace />;
  }

  if (tokenType === 'admin') {
    return <Navigate to="/admin/dashboard" replace />;
  }

  return <Navigate to="/app/dashboard" replace />;
};

ReactDOM.createRoot(document.getElementById('root')!).render(
  <React.StrictMode>
    <RootApp />
  </React.StrictMode>
);
