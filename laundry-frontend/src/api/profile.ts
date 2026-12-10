import { httpPost } from './http';

export const changePassword = (currentPassword: string, newPassword: string) =>
	httpPost('/app/auth/change-password', { currentPassword, newPassword });
