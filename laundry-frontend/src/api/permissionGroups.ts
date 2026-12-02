import { http } from './http';
import type { PagedResult } from './companies';

export type PermissionGroupDto = {
	id: string;
	name: string;
	description: string;
	companyId: string | null;
	companyName: string;
	permissions: string[];
	active: boolean;
	employeeCount: number;
};

export type GetPermissionGroupsQuery = {
	limit?: number;
	offset?: number;
	companyId?: string;
};

export type CreatePermissionGroupRequest = {
	name: string;
	description: string;
	companyId?: string | null;
	permissions: string[];
	active: boolean;
};

export type UpdatePermissionGroupRequest = {
	id: string;
	name: string;
	description: string;
	permissions: string[];
	active: boolean;
};

export type AddEmployeesToPermissionGroupRequest = {
	permissionGroupId: string;
	employeeIds: string[];
};

export type RemoveEmployeesFromPermissionGroupRequest = {
	permissionGroupId: string;
	employeeIds: string[];
};

export const getPermissionGroups = async (query: GetPermissionGroupsQuery) => {
	const { data } = await http.get<PagedResult<PermissionGroupDto>>('/app/permission-groups', {
		params: query,
	});
	return data;
};

export const getPermissionGroupById = async (id: string) => {
	const { data } = await http.get<PermissionGroupDto>(`/app/permission-groups/${id}`);
	return data;
};

export const getEmployeesByPermissionGroup = async (id: string) => {
	const { data } = await http.get(`/app/permission-groups/${id}/employees`);
	return data;
};

export const createPermissionGroup = async (payload: CreatePermissionGroupRequest) => {
	const { data } = await http.post<{ id: string }>('/app/permission-groups', payload);
	return data;
};

export const updatePermissionGroup = async (id: string, payload: UpdatePermissionGroupRequest) => {
	await http.put(`/app/permission-groups/${id}`, payload);
};

export const deletePermissionGroup = async (id: string) => {
	await http.delete(`/app/permission-groups/${id}`);
};

export const addEmployeesToPermissionGroup = async (id: string, payload: AddEmployeesToPermissionGroupRequest) => {
	await http.post(`/app/permission-groups/${id}/employees`, payload);
};

export const removeEmployeesFromPermissionGroup = async (id: string, payload: RemoveEmployeesFromPermissionGroupRequest) => {
	await http.delete(`/app/permission-groups/${id}/employees`, { data: payload });
};

