import { Navigate, useLocation, useParams } from 'react-router-dom';
import { useAuthStore } from '../../store/auth';

// Component for login type redirect
const LoginTypeRedirect = () => {
  const { tokenType, isAuthenticated } = useAuthStore();

  if (!isAuthenticated()) {
    // No token - default to app login
    return <Navigate to="/app/login" replace />;
  }

  if (tokenType === 'admin') {
    return <Navigate to="/admin/companies" replace />;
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
    return <Navigate to="/admin/companies" replace />;
  }

  return <Navigate to="/app/dashboard" replace />;
};

/**
 * Redirect route cũ → mới, thay các path params (:id) bằng giá trị thật,
 * GIỮ query/hash (vd. /orders?status=Completed, /orders/new?customerId=...).
 * `<Navigate to=".../:id">` không interpolate — phải tự replace bằng useParams.
 */
const useLegacyTo = (to: string) => {
  const params = useParams();
  const location = useLocation();
  const pathname = Object.entries(params).reduce(
    (acc, [key, value]) => acc.replace(`:${key}`, value ?? ''),
    to
  );
  return { pathname, search: location.search, hash: location.hash };
};

const LegacyRedirect: React.FC<{ to: string }> = ({ to }) => (
  <Navigate to={useLegacyTo(to)} replace />
);

// Export legacy redirect routes for use in main routing
export const legacyRedirectRoutes = [
  // Login redirect - determine type based on token
  { path: '/login', element: <LoginTypeRedirect /> },

  // Dashboard redirect
  { path: '/dashboard', element: <DashboardRedirect /> },

  // Admin legacy redirects
  { path: '/companies', element: <LegacyRedirect to="/admin/companies" /> },
  { path: '/companies/new', element: <LegacyRedirect to="/admin/companies/new" /> },
  { path: '/companies/:id/edit', element: <LegacyRedirect to="/admin/companies/:id/edit" /> },

  // App legacy redirects
  { path: '/orders', element: <LegacyRedirect to="/app/orders" /> },
  { path: '/orders/new', element: <LegacyRedirect to="/app/orders/new" /> },
  { path: '/orders/:id', element: <LegacyRedirect to="/app/orders/:id" /> },
  { path: '/customers', element: <LegacyRedirect to="/app/customers" /> },
  { path: '/customers/new', element: <LegacyRedirect to="/app/customers/new" /> },
  { path: '/customers/:id', element: <LegacyRedirect to="/app/customers/:id" /> },
  { path: '/customers/:id/edit', element: <LegacyRedirect to="/app/customers/:id/edit" /> },
  { path: '/services', element: <LegacyRedirect to="/app/services" /> },
  { path: '/services/new', element: <LegacyRedirect to="/app/services/new" /> },
  { path: '/services/:id/edit', element: <LegacyRedirect to="/app/services/:id/edit" /> },
  { path: '/employees', element: <LegacyRedirect to="/app/employees" /> },
  { path: '/employees/new', element: <LegacyRedirect to="/app/employees/new" /> },
  { path: '/employees/:id/edit', element: <LegacyRedirect to="/app/employees/:id/edit" /> },
  { path: '/permission-groups', element: <LegacyRedirect to="/app/permission-groups" /> },
  { path: '/permission-groups/new', element: <LegacyRedirect to="/app/permission-groups/new" /> },
  { path: '/permission-groups/:id/edit', element: <LegacyRedirect to="/app/permission-groups/:id/edit" /> },
  { path: '/permission-groups/:id/employees', element: <LegacyRedirect to="/app/permission-groups/:id/employees" /> },
  { path: '/reports', element: <LegacyRedirect to="/app/reports" /> },
];
