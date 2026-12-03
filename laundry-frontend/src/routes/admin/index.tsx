import { Routes } from 'react-router-dom';
import { Route } from 'react-router-dom';
import ProtectedRoute from '../../components/ProtectedRoute';
import { AdminLayout } from './AdminLayout';
import { adminRoutes } from './routes';

/**
 * Mounted as element của <Route path="/admin/*"> — xem ghi chú tương ứng ở routes/app/index.tsx.
 */
export const AdminRoutes = () => (
  <ProtectedRoute area="admin">
    <Routes>
      {adminRoutes.map((route) => (
        <Route key={route.path} path={route.path} element={route.element}>
          {route.children?.map((child) =>
            'index' in child && child.index ? (
              <Route key="index" index element={child.element} />
            ) : (
              <Route key={child.path} path={child.path} element={child.element} />
            )
          )}
        </Route>
      ))}
    </Routes>
  </ProtectedRoute>
);

export { AdminLayout };
