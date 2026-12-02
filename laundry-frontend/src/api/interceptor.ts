import { client } from './client';
import { useAuthStore } from '../store/auth';

// 401 xảy ra ở khu vực nào thì redirect về login khu vực đó
const loginPathForArea = () =>
  window.location.pathname.startsWith('/admin') ? '/admin/login' : '/app/login';

// Request interceptor - Add auth header
client.interceptors.request.use(
  (config) => {
    const token = useAuthStore.getState().token;
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  },
  (error) => {
    return Promise.reject(error);
  }
);

// Response interceptor - Handle refresh & errors
client.interceptors.response.use(
  (response) => response,
  async (error) => {
    const originalRequest = error.config as any;
    const status = error.response?.status;

    // Endpoint refresh tự trả 401 → refresh token hết hạn, logout ngay (tránh vòng lặp)
    if (status === 401 && originalRequest?.url?.includes('/auth/refresh')) {
      useAuthStore.getState().logout();
      window.location.href = loginPathForArea();
      return Promise.reject(error);
    }

    // Token hết hạn - thử refresh rồi retry request gốc 1 lần
    if (status === 401 && originalRequest && !originalRequest._retry) {
      originalRequest._retry = true;

      try {
        await useAuthStore.getState().refreshSession();
        const newToken = useAuthStore.getState().token;
        originalRequest.headers.Authorization = `Bearer ${newToken}`;
        return client(originalRequest);
      } catch (refreshError) {
        // Refresh failed - logout + redirect về login đúng khu vực
        useAuthStore.getState().logout();
        window.location.href = loginPathForArea();
        return Promise.reject(refreshError);
      }
    }

    return Promise.reject(error);
  }
);

export default client;
