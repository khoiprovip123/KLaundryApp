import { Permissions } from '../../constants/permissions';

export const appNavConfig = [
  {
    label: 'Dashboard',
    path: '/app/dashboard',
    icon: 'dashboard',
    permission: Permissions.Orders_View,
  },
  {
    label: 'Orders',
    path: '/app/orders',
    icon: 'shopping-cart',
    permission: Permissions.Orders_View,
  },
  {
    label: 'Customers',
    path: '/app/customers',
    icon: 'users',
    permission: Permissions.Partners_View,
  },
  {
    label: 'Services',
    path: '/app/services',
    icon: 'list',
    permission: Permissions.Services_View,
  },
  {
    label: 'Employees',
    path: '/app/employees',
    icon: 'user',
    permission: Permissions.Companies_View,
  },
  {
    label: 'Permission Groups',
    path: '/app/permission-groups',
    icon: 'lock',
    permission: Permissions.Companies_View,
  },
  {
    label: 'Reports',
    path: '/app/reports',
    icon: 'bar-chart',
    permission: Permissions.Orders_View,
  },
];
