import { client } from '../client';

export const customersApi = {
  getList: (params?: any) =>
    client.get('/api/app/customers', { params }),

  getById: (id: string) =>
    client.get(`/api/app/customers/${id}`),

  create: (data: any) =>
    client.post('/api/app/customers', data),

  update: (id: string, data: any) =>
    client.put(`/api/app/customers/${id}`, data),

  delete: (id: string) =>
    client.delete(`/api/app/customers/${id}`),
};
