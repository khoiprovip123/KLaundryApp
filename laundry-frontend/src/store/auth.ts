import { create } from 'zustand';
import { persist } from 'zustand/middleware';
import { client } from '../api/client';
import type { Permission } from '../constants/permissions';

interface User {
  userId: string;
  userName: string;
  email: string;
  companyId?: string;
  companyName?: string;
}

interface AuthState {
  // Token info
  token: string | null;
  tokenType: 'admin' | 'app' | null;

  // User info
  user: User | null;
  role: string | null;
  permissions: Permission[];

  // Actions
  login: (email: string, password: string, area: 'admin' | 'app') => Promise<void>;
  logout: () => void;
  refreshToken: () => Promise<void>;
  isAuthenticated: () => boolean;
  hasPermission: (permission: Permission) => boolean;
  isAdmin: () => boolean;
  isApp: () => boolean;
}

export const useAuthStore = create<AuthState>()(
  persist(
    (set, get) => ({
      token: null,
      tokenType: null,
      user: null,
      role: null,
      permissions: [],

      login: async (email: string, password: string, area: 'admin' | 'app') => {
        try {
          const endpoint = area === 'admin'
            ? '/api/admin/auth/login'
            : '/api/app/auth/login';

          const response = await client.post(endpoint, { email, password });

          const { token, tokenType, user } = response.data;

          set({
            token,
            tokenType,
            user: {
              userId: user.userId,
              userName: user.userName,
              email: user.email,
              companyId: user.companyId,
              companyName: user.companyName,
            },
            role: user.role,
            permissions: user.permissions || [],
          });
        } catch (error) {
          throw error;
        }
      },

      logout: () => {
        set({
          token: null,
          tokenType: null,
          user: null,
          role: null,
          permissions: [],
        });
      },

      refreshToken: async () => {
        const { token, tokenType } = get();
        if (!token || !tokenType) {
          throw new Error('No token to refresh');
        }

        const endpoint = tokenType === 'admin'
          ? '/api/admin/auth/refresh'
          : '/api/app/auth/refresh';

        try {
          const response = await client.post(endpoint, { token });
          set({ token: response.data.token });
        } catch (error) {
          throw error;
        }
      },

      isAuthenticated: () => {
        const { token } = get();
        return !!token;
      },

      hasPermission: (permission: Permission) => {
        const { permissions } = get();
        return permissions.includes(permission);
      },

      isAdmin: () => {
        const { tokenType } = get();
        return tokenType === 'admin';
      },

      isApp: () => {
        const { tokenType } = get();
        return tokenType === 'app';
      },
    }),
    {
      name: 'auth-storage',
      partialize: (state) => ({
        token: state.token,
        tokenType: state.tokenType,
        user: state.user,
        role: state.role,
        permissions: state.permissions,
      }),
    }
  )
);
