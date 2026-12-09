import { http } from './http';

export type ServiceCategoryDto = {
	id: string;
	name: string;
	active: boolean;
	serviceCount?: number;
};

export const getServiceCategories = async () => {
	const { data } = await http.get('/app/service-categories', { params: { limit: 200 } });
	return data as { items: ServiceCategoryDto[]; totalItems: number };
};

export const createServiceCategory = async (name: string): Promise<ServiceCategoryDto> => {
	const { data } = await http.post('/app/service-categories', { name, active: true });
	return data as ServiceCategoryDto;
};

export const updateServiceCategory = async (id: string, payload: { name: string; active: boolean }) => {
	await http.put(`/app/service-categories/${id}`, { id, ...payload });
};

export const deleteServiceCategory = async (id: string) => {
	await http.delete(`/app/service-categories/${id}`);
};
