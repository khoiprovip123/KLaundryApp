import { client } from '../client';

export const employeesApi = {
  getList: (params?: any) =>
    client.get('/api/app/employees', { params }),

  getById: (id: string) =>
    client.get(`/api/app/employees/${id}`),

  create: (data: any) =>
    client.post('/api/app/employees', data),

  update: (id: string, data: any) =>
    client.put(`/api/app/employees/${id}`, data),

  delete: (id: string) =>
    client.delete(`/api/app/employees/${id}`),
};
