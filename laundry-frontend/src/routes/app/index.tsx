import { Routes } from 'react-router-dom';
import { Route } from 'react-router-dom';
import { AppLayout } from './AppLayout';
import { appRoutes } from './routes';

export const AppRoutes = () => (
  <Routes>
    {appRoutes.map((route) => (
      <Route key={route.path} path={route.path} element={route.element}>
        {route.children?.map((child) => (
          <Route key={child.path} path={child.path} element={child.element} />
        ))}
      </Route>
    ))}
  </Routes>
);

export { AppLayout };
