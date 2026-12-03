import { FiBriefcase } from 'react-icons/fi';
import type { IconType } from 'react-icons';

export type AdminNavItem = {
	label: string;
	path: string;
	icon: IconType;
};

export const adminNavConfig: AdminNavItem[] = [
	{
		label: 'Công ty',
		path: '/admin/companies',
		icon: FiBriefcase,
	},
];
