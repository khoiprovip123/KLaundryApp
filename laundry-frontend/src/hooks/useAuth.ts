import { useAuthStore } from '../store/auth';
import type { Permission } from '../constants/permissions';
import type { Role } from '../constants/roles';

/**
 * Hook để kiểm tra authorization và lấy thông tin user.
 * Đọc trực tiếp state của useAuthStore (user/role/permissions).
 */
export const useAuth = () => {
	const user = useAuthStore((s) => s.user);
	const token = useAuthStore((s) => s.token);
	const role = useAuthStore((s) => s.role);
	const permissions = useAuthStore((s) => s.permissions);

	const isSuperAdmin = role === 'SuperAdmin' || user?.isSuperAdmin === true;
	// Chủ cửa hàng (UserRoot) có full quyền trong cửa hàng của mình — không phụ thuộc permission list.
	const isUserRoot = role === 'UserRoot';
	const fullAccess = isSuperAdmin || isUserRoot;
	const userPermissions: string[] = permissions ?? [];

	const hasPermission = (permission: Permission | string): boolean =>
		fullAccess || userPermissions.includes(permission as string);

	const hasAnyPermission = (list: (Permission | string)[]): boolean =>
		fullAccess || list.some((p) => userPermissions.includes(p as string));

	const hasAllPermissions = (list: (Permission | string)[]): boolean =>
		fullAccess || list.every((p) => userPermissions.includes(p as string));

	const hasRole = (r: Role | string): boolean =>
		fullAccess || role === r;

	const hasAnyRole = (list: (Role | string)[]): boolean =>
		fullAccess || list.some((r) => role === r);

	const hasCompany = (): boolean => user?.companyId != null;

	return {
		userInfo: user,
		token,
		isAuthenticated: !!token && !!user,
		isSuperAdmin,
		isUserRoot,
		hasPermission,
		hasAnyPermission,
		hasAllPermissions,
		hasRole,
		hasAnyRole,
		hasCompany,
	};
};
