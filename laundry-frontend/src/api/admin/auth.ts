import { client } from '../client';

export const adminAuthApi = {
  login: (email: string, password: string) =>
    client.post('/api/admin/auth/login', { email, password }),

  refreshToken: (token: string) =>
    client.post('/api/admin/auth/refresh', { token }),
};
