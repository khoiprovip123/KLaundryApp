import { lazy } from 'react';
import { Navigate } from 'react-router-dom';
import { AdminLayout } from './AdminLayout';

// Lazy load pages
const AdminDashboard = lazy(() => import('../../pages/admin/Dashboard'));
const CompaniesList = lazy(() => import('../../pages/admin/companies/List'));
const CompanyCreate = lazy(() => import('../../pages/admin/companies/Create'));
const CompanyEdit = lazy(() => import('../../pages/admin/companies/Edit'));
const AdminUnauthorized = lazy(() => import('../../pages/admin/Unauthorized'));

export const adminRoutes = [
  {
    path: '/admin',
    element: <AdminLayout />,
    children: [
      {
        index: true,
        element: <Navigate to="/admin/dashboard" replace />,
      },
      {
        path: 'dashboard',
        element: <AdminDashboard />,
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
