import { client } from '../client';

export const ordersApi = {
  getList: (params?: any) =>
    client.get('/api/app/orders', { params }),

  getById: (id: string) =>
    client.get(`/api/app/orders/${id}`),

  create: (data: any) =>
    client.post('/api/app/orders', data),

  updateStatus: (id: string, data: any) =>
    client.put(`/api/app/orders/${id}/status`, data),

  delete: (id: string) =>
    client.delete(`/api/app/orders/${id}`),

  getPrint: (id: string, params?: any) =>
    client.get(`/api/app/orders/${id}/print`, { params }),
};
