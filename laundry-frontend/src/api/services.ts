import { http } from './http';

export type ServiceDto = {
	id: string;
	name: string;
	unitPrice: number;
	unitOfMeasure: string;
	isWeightBased: boolean;
	minimumWeight?: number | null;
	minimumPrice?: number | null;
	description: string;
	defaultCode: string;
	imageName?: string | null;
	categoryId?: string | null;
	categoryName?: string | null;
	isPinned: boolean;
	active: boolean;
};

export type PagedResult<T> = {
	offset: number;
	limit: number;
	totalItems: number;
	items: T[];
};

export const getServices = async (params: { limit: number; offset: number; search?: string }) => {
	const { data } = await http.get<PagedResult<ServiceDto>>('/app/services', { params });
	return data;
};

export const getServiceById = async (id: string) => {
	const { data } = await http.get<ServiceDto>(`/app/services/${id}`);
	return data;
};

export type CreateServiceRequest = {
	name: string;
	unitPrice: number;
	unitOfMeasure?: string;
	isWeightBased: boolean;
	minimumWeight?: number | null;
	minimumPrice?: number | null;
	description: string;
	defaultCode?: string; // Optional, sẽ tự sinh ở backend
	imageName?: string | null;
	categoryId?: string | null;
	active: boolean;
};

export const createService = async (payload: CreateServiceRequest) => {
	await http.post('/app/services', payload);
};

export type UpdateServiceRequest = {
	id: string;
	name: string;
	unitPrice: number;
	unitOfMeasure?: string;
	isWeightBased: boolean;
	minimumWeight?: number | null;
	minimumPrice?: number | null;
	description: string;
	defaultCode?: string; // Optional, không được sửa
	imageName?: string | null;
	categoryId?: string | null;
	active: boolean;
};

export const updateService = async (id: string, payload: UpdateServiceRequest) => {
	await http.put(`/app/services/${id}`, payload);
};

export const deleteService = async (id: string) => {
	await http.delete(`/app/services/${id}`);
};

export const setServicePinned = async (id: string, isPinned: boolean) => {
	await http.put(`/app/services/${id}/pin`, { id, isPinned });
};

