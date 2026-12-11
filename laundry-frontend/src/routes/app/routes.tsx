import { lazy } from 'react';
import { Navigate } from 'react-router-dom';
import { AppLayout } from './AppLayout';

// Lazy load pages
const AppDashboard = lazy(() => import('../../pages/dashboard/Dashboard'));
const HomeMobile = lazy(() => import('../../pages/home/HomeMobile'));
const SalesPos = lazy(() => import('../../pages/sales/Pos'));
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
const DayReport = lazy(() => import('../../pages/reports/DayReport'));
const MonthlyRevenue = lazy(() => import('../../pages/reports/MonthlyRevenue'));
const AppUnauthorized = lazy(() => import('../../pages/app/Unauthorized'));
const FinanceDashboard = lazy(() => import('../../pages/finance/FinanceDashboard'));
const FinanceTransactions = lazy(() => import('../../pages/finance/Transactions'));
const FinanceExpenses = lazy(() => import('../../pages/finance/Expenses'));
const FinanceOtherIncome = lazy(() => import('../../pages/finance/OtherIncome'));
const FinanceCategories = lazy(() => import('../../pages/finance/Categories'));
const FinanceDebts = lazy(() => import('../../pages/finance/Debts'));
const PromotionsList = lazy(() => import('../../pages/promotions/List'));
const PromotionForm = lazy(() => import('../../pages/promotions/Form'));
const PromotionDetail = lazy(() => import('../../pages/promotions/Detail'));
const PromotionProgress = lazy(() => import('../../pages/promotions/Progress'));
const PrintingList = lazy(() => import('../../pages/printing/List'));
const PrintingEdit = lazy(() => import('../../pages/printing/Edit'));

export const appRoutes = [
  {
    path: '',
    element: <AppLayout />,
    children: [
      {
        index: true,
        element: <Navigate to="/app/dashboard" replace />,
      },
      {
        path: 'sales',
        element: <SalesPos />,
      },
      {
        path: 'dashboard',
        element: <AppDashboard />,
      },
      {
        path: 'home',
        element: <HomeMobile />,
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
        path: 'finance',
        element: <FinanceDashboard />,
      },
      {
        path: 'finance/transactions',
        element: <FinanceTransactions />,
      },
      {
        path: 'finance/expenses',
        element: <FinanceExpenses />,
      },
      {
        path: 'finance/incomes',
        element: <FinanceOtherIncome />,
      },
      {
        path: 'finance/categories',
        element: <FinanceCategories />,
      },
      {
        path: 'finance/debts',
        element: <FinanceDebts />,
      },
      {
        path: 'promotions',
        element: <PromotionsList />,
      },
      {
        path: 'promotions/new',
        element: <PromotionForm />,
      },
      {
        path: 'promotions/progress',
        element: <PromotionProgress />,
      },
      {
        path: 'promotions/:id',
        element: <PromotionDetail />,
      },
      {
        path: 'promotions/:id/edit',
        element: <PromotionForm />,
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
        path: 'printing',
        element: <PrintingList />,
      },
      {
        path: 'printing/:id',
        element: <PrintingEdit />,
      },
      {
        path: 'reports',
        element: <Reports />,
      },
      {
        path: 'reports/day',
        element: <DayReport />,
      },
      {
        path: 'reports/monthly',
        element: <MonthlyRevenue />,
      },
      {
        path: 'unauthorized',
        element: <AppUnauthorized />,
      },
    ],
  },
];
