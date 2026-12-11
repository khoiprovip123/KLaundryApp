import {
	FiBarChart2,
	FiHome,
	FiPercent,
	FiPrinter,
	FiShield,
	FiShoppingBag,
	FiSmartphone,
	FiTag,
	FiUserCheck,
	FiUsers,
	FiDollarSign,
	FiZap,
} from 'react-icons/fi';
import type { IconType } from 'react-icons';
import { Permissions, type Permission } from '../../constants/permissions';

export type AppNavChild = {
	label: string;
	path: string;
};

export type AppNavItem = {
	label: string;
	path: string;
	icon: IconType;
	permission?: Permission;
	/** Có con → render dạng menu có sổ xuống (Báo cáo). */
	children?: AppNavChild[];
};

/**
 * App navigation, in the order a shop employee uses it:
 * daily work first, administration last.
 */
export const appNavConfig: AppNavItem[] = [
	{
		label: 'Bán hàng',
		path: '/app/sales',
		icon: FiZap,
		permission: Permissions.Orders_Create,
	},
	{
		label: 'Trang chủ',
		path: '/app/home',
		icon: FiSmartphone,
		permission: Permissions.Orders_View,
	},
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
		children: [
			{ label: 'Tổng quan', path: '/app/reports' },
			{ label: 'Báo cáo ngày', path: '/app/reports/day' },
			{ label: 'Danh thu tháng', path: '/app/reports/monthly' },
		],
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
