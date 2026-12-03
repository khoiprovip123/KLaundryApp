import { useNavigate } from 'react-router-dom';
import AppShell from '../../components/layout/AppShell';
import { adminNavConfig } from './navConfig';
import { useAuthStore } from '../../store/auth';

export const AdminLayout = () => {
	const navigate = useNavigate();
	const { user, role, logout } = useAuthStore();

	const handleLogout = () => {
		logout();
		navigate('/admin/login');
	};

	return (
		<AppShell
			nav={adminNavConfig}
			brandSubtitle="Quản trị hệ thống"
			userName={user?.userName}
			userRoleLabel={role === 'SuperAdmin' ? 'Quản trị hệ thống' : role || 'Quản trị'}
			homePath="/admin/companies"
			onLogout={handleLogout}
		/>
	);
};
