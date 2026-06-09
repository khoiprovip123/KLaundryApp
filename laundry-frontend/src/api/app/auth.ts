import { client } from '../client';

export const appAuthApi = {
  login: (email: string, password: string) =>
    client.post('/api/app/auth/login', { email, password }),

  refreshToken: (token: string) =>
    client.post('/api/app/auth/refresh', { token }),
};
