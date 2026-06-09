import { Routes } from 'react-router-dom';
import { Route } from 'react-router-dom';
import { AdminLayout } from './AdminLayout';
import { adminRoutes } from './routes';

export const AdminRoutes = () => (
  <Routes>
    {adminRoutes.map((route) => (
      <Route key={route.path} path={route.path} element={route.element}>
        {route.children?.map((child) => (
          <Route key={child.path} path={child.path} element={child.element} />
        ))}
      </Route>
    ))}
  </Routes>
);

export { AdminLayout };
