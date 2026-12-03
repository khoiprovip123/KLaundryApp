import {
	FiBarChart2,
	FiHome,
	FiPercent,
	FiPrinter,
	FiShield,
	FiShoppingBag,
	FiTag,
	FiUserCheck,
	FiUsers,
	FiDollarSign,
} from 'react-icons/fi';
import type { IconType } from 'react-icons';
import { Permissions, type Permission } from '../../constants/permissions';

export type AppNavItem = {
	label: string;
	path: string;
	icon: IconType;
	permission?: Permission;
};

/**
 * App navigation, in the order a shop employee uses it:
 * daily work first, administration last.
 */
export const appNavConfig: AppNavItem[] = [
	{
		label: 'Tổng quan',
		path: '/app/dashboard',
		icon: FiHome,
		permission: Permissions.Orders_View,
	},
	{
		label: 'Đơn hàng',
		path: '/app/orders',
		icon: FiShoppingBag,
		permission: Permissions.Orders_View,
	},
	{
		label: 'Khách hàng',
		path: '/app/customers',
		icon: FiUsers,
		permission: Permissions.Partners_View,
	},
	{
		label: 'Dịch vụ',
		path: '/app/services',
		icon: FiTag,
		permission: Permissions.Services_View,
	},
	{
		label: 'Thu/chi',
		path: '/app/finance',
		icon: FiDollarSign,
		permission: Permissions.Finance_View,
	},
	{
		label: 'Khuyến mãi',
		path: '/app/promotions',
		icon: FiPercent,
		permission: Permissions.Promotions_View,
	},
	{
		label: 'Mẫu in',
		path: '/app/printing',
		icon: FiPrinter,
		permission: Permissions.Orders_View,
	},
	{
		label: 'Báo cáo',
		path: '/app/reports',
		icon: FiBarChart2,
		permission: Permissions.Orders_View,
	},
	{
		label: 'Nhân viên',
		path: '/app/employees',
		icon: FiUserCheck,
		permission: Permissions.Companies_View,
	},
	{
		label: 'Nhóm quyền',
		path: '/app/permission-groups',
		icon: FiShield,
		permission: Permissions.Companies_View,
	},
];
