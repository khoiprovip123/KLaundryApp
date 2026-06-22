import axios, { AxiosError } from 'axios';
import type { AxiosInstance } from 'axios';

export const client: AxiosInstance = axios.create({
  baseURL: import.meta.env.VITE_API_URL || 'https://localhost:44337',
  timeout: 30000,
  headers: {
    'Content-Type': 'application/json',
  },
});

export default client;
