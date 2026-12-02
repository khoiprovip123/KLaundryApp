import React from 'react';
import { Navigate, useLocation } from 'react-router-dom';
import { useAuthStore } from '../store/auth';

type Props = {
	children: React.ReactNode;
	/** Khu vực yêu cầu: token phải khớp tokenType ('admin' | 'app') */
	area: 'admin' | 'app';
};

/**
 * Route guard theo area: chặn truy cập khi chưa đăng nhập hoặc
 * đang dùng token của khu vực sai (token admin vào /app hoặc ngược lại).
 * Permission chi tiết do backend enforce qua [CheckAccess] — guard này chỉ làm UX layer.
 */
const ProtectedRoute: React.FC<Props> = ({ children, area }) => {
	const token = useAuthStore((s) => s.token);
	const tokenType = useAuthStore((s) => s.tokenType);
	const location = useLocation();

	if (!token) {
		return <Navigate to={`/${area}/login`} replace state={{ from: location }} />;
	}

	// Đã đăng nhập nhưng sai khu vực → đưa về dashboard đúng area
	if (tokenType !== area) {
		return <Navigate to={tokenType === 'admin' ? '/admin/dashboard' : '/app/dashboard'} replace />;
	}

	return <>{children}</>;
};

export default ProtectedRoute;
