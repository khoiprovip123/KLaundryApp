import { useEffect, useMemo } from 'react';
import { useNavigate } from 'react-router-dom';
import AppShell from '../../components/layout/AppShell';
import { appNavConfig } from './navConfig';
import { useAuthStore } from '../../store/auth';

const ROLE_LABELS: Record<string, string> = {
	SuperAdmin: 'Quản trị hệ thống',
	UserRoot: 'Chủ cửa hàng',
	Manager: 'Quản lý',
	Employee: 'Nhân viên',
};

export const AppLayout = () => {
	const navigate = useNavigate();
	const { user, role, permissions, logout } = useAuthStore();

	// Navigation derived từ store: refreshPermissions cập nhật store → nav tự render lại.
	const nav = useMemo(
		() =>
			appNavConfig
				// UserRoot = chủ cửa hàng → thấy toàn bộ menu trong cửa hàng của mình.
				.filter((item) => !item.permission || role === 'SuperAdmin' || role === 'UserRoot' || permissions.includes(item.permission))
				.map(({ label, path, icon, children }) => ({ label, path, icon, children })),
		[role, permissions]
	);

	// Sync session lúc load trang (F5/reload): GET session-info → cập nhật user + quyền → menu đổi theo quyền mới.
	// Không polling: chỉ chạy 1 lần khi AppLayout mount.
	useEffect(() => {
		void useAuthStore.getState().syncSession();
	}, []);

	const handleLogout = () => {
		logout();
		navigate('/app/login');
	};

	return (
		<AppShell
			nav={nav}
			brandSubtitle={user?.companyName || 'Cửa hàng'}
			userName={user?.userName}
			userRoleLabel={(role && ROLE_LABELS[role]) || role || 'Người dùng'}
			homePath="/app/dashboard"
			onLogout={handleLogout}
		/>
	);
};
