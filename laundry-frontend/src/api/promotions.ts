import { httpGet, httpPost, httpPut, httpDelete } from './http';

export type PromotionDto = {
	id: string;
	name: string;
	description?: string | null;
	status: string;
	startDate?: string | null;
	endDate?: string | null;
	conditionType: string;
	conditionCount?: number | null;
	conditionAmount?: number | null;
	conditionPeriodDays?: number | null;
	conditionServiceId?: string | null;
	conditionServiceName?: string | null;
	weekDays?: string | null;
	isNewCustomerOnly: boolean;
	isBirthdayOnly: boolean;
	minWeight?: number | null;
	minOrderAmount?: number | null;
	perCustomerLimit?: number | null;
	autoApply: boolean;
	stackable: boolean;
	rewardType: string;
	rewardValue: number;
	rewardMaxAmount?: number | null;
	rewardFreeServiceId?: string | null;
	rewardFreeServiceName?: string | null;
	rewardFreeMaxWeight?: number | null;
	rewardValidityDays?: number | null;
	repeatCycle: boolean;
	dateCreated: string;
};

export type CreatePromotionRequest = Omit<PromotionDto, 'id' | 'status' | 'dateCreated'> & { activate?: boolean };

export type CustomerRewardDto = {
	id: string;
	partnerId: string;
	code: string;
	rewardType: string;
	rewardValue: number;
	rewardMaxAmount?: number | null;
	freeServiceId?: string | null;
	freeServiceName?: string | null;
	freeMaxWeight?: number | null;
	status: string;
	issuedAt: string;
	expiresAt?: string | null;
	note?: string | null;
	promotionId?: string | null;
	promotionName?: string | null;
};

export type RewardRedemptionDto = {
	id: string;
	customerRewardId: string;
	rewardCode: string;
	rewardType: string;
	orderId: string;
	orderCode: string;
	partnerName?: string | null;
	discountAmount: number;
	redeemedAt: string;
	redeemedByName?: string | null;
};

export type PagedResult<T> = { offset: number; limit: number; totalItems: number; items: T[] };

export const getPromotions = async (query: { limit?: number; offset?: number; status?: string; search?: string }) => {
	const { data } = await httpGet<PagedResult<PromotionDto>>('/promotions', { params: query });
	return data;
};

export const getPromotionById = async (id: string) => {
	const { data } = await httpGet<PromotionDto | null>(`/promotions/${id}`);
	return data;
};

export const createPromotion = async (payload: CreatePromotionRequest) => {
	const { data } = await httpPost<{ id: string }>('/promotions', payload);
	return data;
};

export const updatePromotion = async (id: string, payload: Partial<CreatePromotionRequest>) => {
	await httpPut(`/promotions/${id}`, payload);
};

export const activatePromotion = async (id: string) => {
	await httpPost(`/promotions/${id}/activate`, {});
};

export const pausePromotion = async (id: string) => {
	await httpPost(`/promotions/${id}/pause`, {});
};

export const deletePromotion = async (id: string) => {
	await httpDelete(`/promotions/${id}`);
};

export const getCustomerRewards = async (partnerId: string) => {
	const { data } = await httpGet<CustomerRewardDto[]>(`/promotions/customers/${partnerId}/rewards`);
	return data;
};

export const getAvailableRewards = async (partnerId: string) => {
	const { data } = await httpGet<CustomerRewardDto[]>(`/promotions/customers/${partnerId}/rewards/available`);
	return data;
};

export const getRedemptions = async (query: { limit?: number; offset?: number; partnerId?: string; orderId?: string }) => {
	const { data } = await httpGet<PagedResult<RewardRedemptionDto>>('/promotions/redemptions', { params: query });
	return data;
};

/** Tiến độ tích lũy của khách đối với 1 chương trình milestone (tính từ đơn đã hoàn thành). */
export type PromotionCustomerProgressDto = {
	partnerId: string;
	partnerName: string;
	phone?: string | null;
	currentValue: number;
	targetValue: number;
	rewardIssuedCount: number;
	lastAchievedAt?: string | null;
	reached: boolean;
};

export const getPromotionCustomerProgress = async (promotionId: string) => {
	const { data } = await httpGet<PromotionCustomerProgressDto[]>(`/promotions/${promotionId}/customers-progress`);
	return data;
};
