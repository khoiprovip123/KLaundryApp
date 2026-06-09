import { lazy } from 'react';
import { Navigate } from 'react-router-dom';
import { AppLayout } from './AppLayout';
import { Permissions } from '../../constants/permissions';

// Lazy load pages
const AppDashboard = lazy(() => import('../../pages/app/dashboard/Dashboard'));
const OrdersList = lazy(() => import('../../pages/app/orders/List'));
const OrderCreate = lazy(() => import('../../pages/app/orders/Create'));
const OrderDetail = lazy(() => import('../../pages/app/orders/Detail'));
const CustomersList = lazy(() => import('../../pages/app/customers/List'));
const CustomerCreate = lazy(() => import('../../pages/app/customers/Create'));
const CustomerDetail = lazy(() => import('../../pages/app/customers/Detail'));
const CustomerEdit = lazy(() => import('../../pages/app/customers/Edit'));
const ServicesList = lazy(() => import('../../pages/app/services/List'));
const ServiceCreate = lazy(() => import('../../pages/app/services/Create'));
const ServiceEdit = lazy(() => import('../../pages/app/services/Edit'));
const EmployeesList = lazy(() => import('../../pages/app/employees/List'));
const EmployeeCreate = lazy(() => import('../../pages/app/employees/Create'));
const EmployeeEdit = lazy(() => import('../../pages/app/employees/Edit'));
const PermissionGroupsList = lazy(() => import('../../pages/app/permissionGroups/List'));
const PermissionGroupCreate = lazy(() => import('../../pages/app/permissionGroups/Create'));
const PermissionGroupEdit = lazy(() => import('../../pages/app/permissionGroups/Edit'));
const ManageEmployees = lazy(() => import('../../pages/app/permissionGroups/ManageEmployees'));
const Reports = lazy(() => import('../../pages/app/reports/Reports'));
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
