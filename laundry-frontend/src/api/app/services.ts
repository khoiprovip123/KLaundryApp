import { client } from '../client';

export const servicesApi = {
  getList: (params?: any) =>
    client.get('/api/app/services', { params }),

  getById: (id: string) =>
    client.get(`/api/app/services/${id}`),

  create: (data: any) =>
    client.post('/api/app/services', data),

  update: (id: string, data: any) =>
    client.put(`/api/app/services/${id}`, data),

  delete: (id: string) =>
    client.delete(`/api/app/services/${id}`),
};
