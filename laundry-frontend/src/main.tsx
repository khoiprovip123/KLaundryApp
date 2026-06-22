import React, { Suspense, useEffect } from 'react';
import ReactDOM from 'react-dom/client';
import { ChakraProvider, useToast } from '@chakra-ui/react';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { Spinner, Box } from '@chakra-ui/react';
import './style.css';
import { AdminRoutes } from './routes/admin';
import { AppRoutes } from './routes/app';
import { legacyRedirectRoutes } from './routes/common';
import { AdminLogin } from './pages/admin/Login';
import { AppLogin } from './pages/app/Login';
import { useAuthStore } from './store/auth';
import { useToastStore } from './store/toast';

const ToastInitializer: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const toast = useToast();
  const setToast = useToastStore((s) => s.setToast);

  useEffect(() => {
    setToast(toast);
  }, [toast, setToast]);

  return <>{children}</>;
};

const SessionLoader: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const token = useAuthStore((s) => s.token);
  const isAuthenticated = useAuthStore((s) => s.isAuthenticated);

  useEffect(() => {
    // Session will be validated by API calls
    // Token exists = session is active
  }, [token, isAuthenticated]);

  return <>{children}</>;
};

const LoadingFallback = () => (
  <Box display="flex" justifyContent="center" alignItems="center" minH="100vh">
    <Spinner size="xl" />
  </Box>
);

const RootApp: React.FC = () => {
  return (
    <ChakraProvider>
      <BrowserRouter>
        <ToastInitializer>
          <SessionLoader>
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
          </SessionLoader>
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
