import { client } from '../client';

export const companiesApi = {
  getList: (params?: any) =>
    client.get('/api/admin/companies', { params }),

  getById: (id: string) =>
    client.get(`/api/admin/companies/${id}`),

  create: (data: any) =>
    client.post('/api/admin/companies', data),

  update: (id: string, data: any) =>
    client.put(`/api/admin/companies/${id}`, data),

  delete: (id: string) =>
    client.delete(`/api/admin/companies/${id}`),

  // Tenant-specific endpoints for SuperAdmin to view tenant data
  getCompanyOrders: (companyId: string, params?: any) =>
    client.get(`/api/admin/companies/${companyId}/orders`, { params }),

  getCompanyCustomers: (companyId: string) =>
    client.get(`/api/admin/companies/${companyId}/customers`),

  getCompanyServices: (companyId: string) =>
    client.get(`/api/admin/companies/${companyId}/services`),
};
