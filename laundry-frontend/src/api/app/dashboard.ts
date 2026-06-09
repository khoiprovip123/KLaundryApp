import { client } from '../client';

export const dashboardApi = {
  getStats: () =>
    client.get('/api/app/dashboard/stats'),

  getRecentOrders: (params?: any) =>
    client.get('/api/app/dashboard/recent-orders', { params }),
};
