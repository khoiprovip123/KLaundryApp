import { httpGet, httpPost } from './http';

export type LoyaltyProgramDto = {
	id: string;
	name: string;
	active: boolean;
	pointsPerUnit: number;
	pointValue: number;
	awardOn: string;
};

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

export type CustomerLoyaltyDto = {
	partnerId: string;
	partnerName: string;
	pointsBalance: number;
	washCount: number;
	program?: LoyaltyProgramDto | null;
	availableRewards: CustomerRewardDto[];
};

export type LoyaltyTransactionDto = {
	id: string;
	type: string;
	pointsDelta: number;
	washDelta: number;
	amountEligible?: number | null;
	sourceType?: string | null;
	sourceId?: string | null;
	reason?: string | null;
	dateCreated: string;
	createdByName?: string | null;
};

export type PromotionProgressDto = {
	promotionId: string;
	promotionName: string;
	conditionType: string;
	currentValue: number;
	targetValue: number;
	descriptionText?: string | null;
};

export type PagedResult<T> = { offset: number; limit: number; totalItems: number; items: T[] };

export const getLoyaltyProgram = async () => {
	const { data } = await httpGet<LoyaltyProgramDto | null>('/loyalty/program');
	return data;
};

export const updateLoyaltyProgram = async (payload: {
	name: string;
	active: boolean;
	pointsPerUnit: number;
	pointValue: number;
	awardOn: string;
}) => {
	const { data } = await httpPost<{ id: string }>('/loyalty/program', payload);
	return data;
};

export const getCustomerLoyalty = async (partnerId: string) => {
	const { data } = await httpGet<CustomerLoyaltyDto | null>(`/loyalty/customers/${partnerId}`);
	return data;
};

export const getLoyaltyTransactions = async (partnerId: string, limit = 50, offset = 0) => {
	const { data } = await httpGet<PagedResult<LoyaltyTransactionDto>>(`/loyalty/customers/${partnerId}/transactions`, {
		params: { limit, offset },
	});
	return data;
};

export const adjustLoyalty = async (
	partnerId: string,
	payload: { pointsDelta: number; washDelta: number; reason: string },
) => {
	await httpPost(`/loyalty/customers/${partnerId}/adjust`, payload);
};

export const redeemPoints = async (partnerId: string, points: number, expiresAt?: string) => {
	const { data } = await httpPost<{ id: string }>(`/loyalty/customers/${partnerId}/redeem-points`, {
		points,
		expiresAt: expiresAt ?? null,
	});
	return data;
};

export const getCustomerProgress = async (partnerId: string) => {
	const { data } = await httpGet<PromotionProgressDto[]>(`/promotions/customers/${partnerId}/progress`);
	return data;
};
