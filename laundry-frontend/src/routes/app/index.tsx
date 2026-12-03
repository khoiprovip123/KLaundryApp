import { Routes } from 'react-router-dom';
import { Route } from 'react-router-dom';
import ProtectedRoute from '../../components/ProtectedRoute';
import { AppLayout } from './AppLayout';
import { appRoutes } from './routes';

/**
 * Mounted as element của <Route path="/app/*">, nên route con phải là path TƯƠNG ĐỐI
 * (path: '' + 'dashboard', ...) — path tuyệt đối '/app' ở đây không match và render trang trắng.
 */
export const AppRoutes = () => (
  <ProtectedRoute area="app">
    <Routes>
      {appRoutes.map((route) => (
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

export { AppLayout };
