import type { IconType } from 'react-icons';
import { FiBriefcase } from 'react-icons/fi';

export type AdminNavItem = {
	label: string;
	path: string;
	icon: IconType;
};

export const adminNavConfig: AdminNavItem[] = [
	{
		label: 'Cửa hàng',
		path: '/admin/companies',
		icon: FiBriefcase,
	},
];
