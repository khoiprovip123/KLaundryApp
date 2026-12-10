import { httpGet, httpPost, httpPut, httpDelete } from './http';

export type CompanyDto = {
	id: string;
	companyName: string;
	ownerName: string;
	phone: string;
	subscriptionStartDate: string;
	periodLockDate?: string | null;
	active: boolean;
};

export type PagedResult<T> = {
	offset: number;
	limit: number;
	totalItems: number;
	items: T[];
};

export type GetCompaniesQuery = {
	limit: number;
	offset: number;
};

export type CreateCompanyRequest = {
	companyName: string;
	ownerName: string;
	userName: string;
	password: string;
	phone: string;
	subscriptionStartDate: string;
	periodLockDate?: string | null;
	active: boolean;
	isActive: boolean;
};
export type UpdateCompanyRequest = {
	id: string;
	companyName: string;
	ownerName: string;
	phone: string;
	subscriptionStartDate: string;
	periodLockDate?: string | null;
	active: boolean;
};

export const getCompanies = async (query: GetCompaniesQuery) => {
	const { data } = await httpGet<PagedResult<CompanyDto>>('/admin/companies', {
		params: query,
	});
	return data;
};

export const getCompanyById = async (id: string) => {
	const { data } = await httpGet<CompanyDto>(`/admin/companies/${id}`);
	return data;
};

export const createCompany = async (payload: CreateCompanyRequest) => {
	await httpPost('/admin/companies', payload);
};

export const updateCompany = async (id: string, payload: UpdateCompanyRequest) => {
	await httpPut(`/admin/companies/${id}`, payload);
};

export const deleteCompany = async (id: string) => {
	await httpDelete(`/admin/companies/${id}`);
};

export const deleteCompanyData = async (companyId: string): Promise<void> => {
	await httpDelete(`/admin/companies/${companyId}/data`);
};
