import axios from 'axios';
import type { AxiosInstance } from 'axios';

// VITE_API_BASE_URL set lúc build (Dockerfile: /api) → đi qua nginx proxy.
// Dev local: dùng vite proxy /api (vite.config.ts) → cùng origin, không lệch env var.
const baseURL =
  ((import.meta as any).env?.VITE_API_BASE_URL as string | undefined) || '/api';

export const client: AxiosInstance = axios.create({
  baseURL,
  timeout: 30000,
  headers: {
    'Content-Type': 'application/json',
  },
});

export default client;
