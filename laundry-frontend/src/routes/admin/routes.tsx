import { lazy } from 'react';
import { Navigate } from 'react-router-dom';
import { AdminLayout } from './AdminLayout';

// Lazy load pages
const CompaniesList = lazy(() => import('../../pages/companies/List'));
const CompanyCreate = lazy(() => import('../../pages/companies/Create'));
const CompanyEdit = lazy(() => import('../../pages/companies/Edit'));
const AdminUnauthorized = lazy(() => import('../../pages/admin/Unauthorized'));

export const adminRoutes = [
  {
    path: '',
    element: <AdminLayout />,
    children: [
      // Admin không có dashboard riêng: Dashboard page gọi API app (/api/app/*) nên
      // sẽ 401 với token admin. Mặc định đưa thẳng vào Companies.
      {
        index: true,
        element: <Navigate to="/admin/companies" replace />,
      },
      {
        path: 'dashboard',
        element: <Navigate to="/admin/companies" replace />,
      },
      {
        path: 'companies',
        element: <CompaniesList />,
      },
      {
        path: 'companies/new',
        element: <CompanyCreate />,
      },
      {
        path: 'companies/:id/edit',
        element: <CompanyEdit />,
      },
      {
        path: 'unauthorized',
        element: <AdminUnauthorized />,
      },
    ],
  },
];
