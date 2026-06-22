import { lazy } from 'react';
import { Navigate } from 'react-router-dom';
import { AppLayout } from './AppLayout';
import { Permissions } from '../../constants/permissions';

// Lazy load pages
const AppDashboard = lazy(() => import('../../pages/dashboard/Dashboard'));
const OrdersList = lazy(() => import('../../pages/orders/List'));
const OrderCreate = lazy(() => import('../../pages/orders/Create'));
const OrderDetail = lazy(() => import('../../pages/orders/Detail'));
const CustomersList = lazy(() => import('../../pages/customers/List'));
const CustomerCreate = lazy(() => import('../../pages/customers/Create'));
const CustomerDetail = lazy(() => import('../../pages/customers/Detail'));
const CustomerEdit = lazy(() => import('../../pages/customers/Edit'));
const ServicesList = lazy(() => import('../../pages/services/List'));
const ServiceCreate = lazy(() => import('../../pages/services/Create'));
const ServiceEdit = lazy(() => import('../../pages/services/Edit'));
const EmployeesList = lazy(() => import('../../pages/employees/List'));
const EmployeeCreate = lazy(() => import('../../pages/employees/Create'));
const EmployeeEdit = lazy(() => import('../../pages/employees/Edit'));
const PermissionGroupsList = lazy(() => import('../../pages/permissionGroups/List'));
const PermissionGroupCreate = lazy(() => import('../../pages/permissionGroups/Create'));
const PermissionGroupEdit = lazy(() => import('../../pages/permissionGroups/Edit'));
const ManageEmployees = lazy(() => import('../../pages/permissionGroups/ManageEmployees'));
const Reports = lazy(() => import('../../pages/reports/Reports'));
const AppUnauthorized = lazy(() => import('../../pages/app/Unauthorized'));

export const appRoutes = [
  {
    path: '/app',
    element: <AppLayout />,
    children: [
      {
        index: true,
        element: <Navigate to="/app/dashboard" replace />,
      },
      {
        path: 'dashboard',
        element: <AppDashboard />,
      },
      {
        path: 'orders',
        element: <OrdersList />,
      },
      {
        path: 'orders/new',
        element: <OrderCreate />,
      },
      {
        path: 'orders/:id',
        element: <OrderDetail />,
      },
      {
        path: 'customers',
        element: <CustomersList />,
      },
      {
        path: 'customers/new',
        element: <CustomerCreate />,
      },
      {
        path: 'customers/:id',
        element: <CustomerDetail />,
      },
      {
        path: 'customers/:id/edit',
        element: <CustomerEdit />,
      },
      {
        path: 'services',
        element: <ServicesList />,
      },
      {
        path: 'services/new',
        element: <ServiceCreate />,
      },
      {
        path: 'services/:id/edit',
        element: <ServiceEdit />,
      },
      {
        path: 'employees',
        element: <EmployeesList />,
      },
      {
        path: 'employees/new',
        element: <EmployeeCreate />,
      },
      {
        path: 'employees/:id/edit',
        element: <EmployeeEdit />,
      },
      {
        path: 'permission-groups',
        element: <PermissionGroupsList />,
      },
      {
        path: 'permission-groups/new',
        element: <PermissionGroupCreate />,
      },
      {
        path: 'permission-groups/:id/edit',
        element: <PermissionGroupEdit />,
      },
      {
        path: 'permission-groups/:id/employees',
        element: <ManageEmployees />,
      },
      {
        path: 'reports',
        element: <Reports />,
      },
      {
        path: 'unauthorized',
        element: <AppUnauthorized />,
      },
    ],
  },
];
