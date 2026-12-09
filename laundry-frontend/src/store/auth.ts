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
  isSuperAdmin?: boolean;
}

interface AuthState {
  // Token info
  token: string | null;
  refreshToken: string | null;
  tokenType: 'admin' | 'app' | null;

  // User info
  user: User | null;
  role: string | null;
  permissions: Permission[];

  // Actions
  login: (email: string, password: string, area: 'admin' | 'app') => Promise<void>;
  logout: () => void;
  refreshSession: () => Promise<void>;
  syncSession: () => Promise<void>;
  isAuthenticated: () => boolean;
  hasPermission: (permission: Permission) => boolean;
  isAdmin: () => boolean;
  isApp: () => boolean;
}

export const useAuthStore = create<AuthState>()(
  persist(
    (set, get) => ({
      token: null,
      refreshToken: null,
      tokenType: null,
      user: null,
      role: null,
      permissions: [],

      login: async (email: string, password: string, area: 'admin' | 'app') => {
        try {
          const endpoint = area === 'admin'
            ? '/admin/auth/login'
            : '/app/auth/login';

          const response = await client.post(endpoint, { email, password });

          const { token, refreshToken, tokenType, user } = response.data;

          set({
            token,
            refreshToken: refreshToken ?? null,
            tokenType,
            user: {
              userId: user.userId,
              userName: user.userName,
              email: user.email,
              companyId: user.companyId,
              companyName: user.companyName,
              isSuperAdmin: user.isSuperAdmin ?? false,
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
          refreshToken: null,
          tokenType: null,
          user: null,
          role: null,
          permissions: [],
        });
      },

      refreshSession: async () => {
        const { refreshToken, tokenType } = get();
        if (!refreshToken || !tokenType) {
          throw new Error('No refresh token');
        }

        const endpoint = tokenType === 'admin'
          ? '/admin/auth/refresh'
          : '/app/auth/refresh';

        // Backend nhận { refreshToken } — không phải { token }
        const response = await client.post(endpoint, { refreshToken });
        set({
          token: response.data.token,
          refreshToken: response.data.refreshToken ?? refreshToken,
        });
      },

      // Gọi lúc F5/reload trang: lấy lại user + quyền mới nhất từ backend (session-info),
      // để menu/permission phản ánh thay đổi nhóm quyền mà không cần đăng nhập lại.
      syncSession: async () => {
        const { tokenType, token } = get();
        if (tokenType !== 'app' || !token) return; // admin = SuperAdmin, quyền luôn full
        try {
          // client KHÔNG có interceptor gắn token (tránh circular import với http.ts) → tự gắn header
          const response = await client.get('/app/auth/session-info', {
            headers: { Authorization: `Bearer ${token}` },
          });
          const u = response.data?.user;
          if (!u) return;
          set({
            user: {
              userId: u.userId,
              userName: u.userName,
              email: u.email,
              companyId: u.companyId,
              companyName: u.companyName,
              isSuperAdmin: u.isSuperAdmin ?? false,
            },
            role: u.role,
            permissions: response.data.permissions || u.permissions || [],
          });
        } catch {
          // Im lặng: giữ session hiện tại (401 do interceptor lo, lỗi tạm thời không phiền user)
        }
      },

      isAuthenticated: () => {
        const { token } = get();
        return !!token;
      },

      hasPermission: (permission: Permission) => {
        const { permissions, role } = get();
        if (role === 'SuperAdmin' || role === 'UserRoot') return true;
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
        refreshToken: state.refreshToken,
        tokenType: state.tokenType,
        user: state.user,
        role: state.role,
        permissions: state.permissions,
      }),
    }
  )
);
