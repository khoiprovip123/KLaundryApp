import { Navigate, useParams } from 'react-router-dom';
import { useAuthStore } from '../../store/auth';

// Component for login type redirect
const LoginTypeRedirect = () => {
  const { tokenType, isAuthenticated } = useAuthStore();

  if (!isAuthenticated()) {
    // No token - default to app login
    return <Navigate to="/app/login" replace />;
  }

  if (tokenType === 'admin') {
    return <Navigate to="/admin/dashboard" replace />;
  }

  return <Navigate to="/app/dashboard" replace />;
};

// Component for dashboard redirect
const DashboardRedirect = () => {
  const { tokenType, isAuthenticated } = useAuthStore();

  if (!isAuthenticated()) {
    return <Navigate to="/app/login" replace />;
  }

  if (tokenType === 'admin') {
    return <Navigate to="/admin/dashboard" replace />;
  }

  return <Navigate to="/app/dashboard" replace />;
};

/**
 * Redirect route cũ → mới, thay các path params (:id) bằng giá trị thật.
 * `<Navigate to=".../:id">` không interpolate — phải tự replace bằng useParams.
 */
const LegacyRedirect: React.FC<{ to: string }> = ({ to }) => {
  const params = useParams();
  const path = Object.entries(params).reduce(
    (acc, [key, value]) => acc.replace(`:${key}`, value ?? ''),
    to
  );
  return <Navigate to={path} replace />;
};

// Export legacy redirect routes for use in main routing
export const legacyRedirectRoutes = [
  // Login redirect - determine type based on token
  { path: '/login', element: <LoginTypeRedirect /> },

  // Dashboard redirect
  { path: '/dashboard', element: <DashboardRedirect /> },

  // Admin legacy redirects
  { path: '/companies', element: <Navigate to="/admin/companies" replace /> },
  { path: '/companies/new', element: <Navigate to="/admin/companies/new" replace /> },
  { path: '/companies/:id/edit', element: <LegacyRedirect to="/admin/companies/:id/edit" /> },

  // App legacy redirects
  { path: '/orders', element: <Navigate to="/app/orders" replace /> },
  { path: '/orders/new', element: <Navigate to="/app/orders/new" replace /> },
  { path: '/orders/:id', element: <LegacyRedirect to="/app/orders/:id" /> },
  { path: '/customers', element: <Navigate to="/app/customers" replace /> },
  { path: '/customers/new', element: <Navigate to="/app/customers/new" replace /> },
  { path: '/customers/:id/edit', element: <LegacyRedirect to="/app/customers/:id/edit" /> },
  { path: '/services', element: <Navigate to="/app/services" replace /> },
  { path: '/services/new', element: <Navigate to="/app/services/new" replace /> },
  { path: '/services/:id/edit', element: <LegacyRedirect to="/app/services/:id/edit" /> },
  { path: '/employees', element: <Navigate to="/app/employees" replace /> },
  { path: '/employees/new', element: <Navigate to="/app/employees/new" replace /> },
  { path: '/employees/:id/edit', element: <LegacyRedirect to="/app/employees/:id/edit" /> },
  { path: '/permission-groups', element: <Navigate to="/app/permission-groups" replace /> },
  { path: '/permission-groups/new', element: <Navigate to="/app/permission-groups/new" replace /> },
  { path: '/permission-groups/:id/edit', element: <LegacyRedirect to="/app/permission-groups/:id/edit" /> },
  { path: '/permission-groups/:id/employees', element: <LegacyRedirect to="/app/permission-groups/:id/employees" /> },
  { path: '/reports', element: <Navigate to="/app/reports" replace /> },
];
