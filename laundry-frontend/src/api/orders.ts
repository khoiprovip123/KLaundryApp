import { httpGet, httpPost, httpPut, httpDelete } from './http';

export type OrderDto = {
	id: string;
	code: string;
	partnerId: string;
	partnerName: string;
	partnerRef: string;
	partnerDisplayName?: string | null;
	partnerPhone?: string | null;
	totalAmount: number;
	paidAmount: number;
	remainingAmount: number;
	status: string;
	paymentStatus?: string;
	notes?: string | null;
	dateCreated: string;
	dateUpdated?: string | null;
	createdBy?: string | null;
	updatedBy?: string | null;
	orderItems: OrderItemDto[];
	orderItemCount?: number;
	unweighedItemCount?: number;
};

export type OrderItemDto = {
	id: string;
	orderId: string;
	serviceId: string;
	serviceName: string;
	serviceCode: string;
	quantity: number;
	unitPrice: number;
	totalPrice: number;
	unitOfMeasure: string;
	weightInKg: number;
	isWeightBased: boolean;
	minimumWeight?: number | null;
	minimumPrice?: number | null;
};

export type PagedResult<T> = {
	offset: number;
	limit: number;
	totalItems: number;
	items: T[];
};

export type GetOrdersQuery = {
	limit?: number;
	offset?: number;
	partnerId?: string;
	search?: string;
	status?: string;
	dateFrom?: string;
	dateTo?: string;
};

export type CreateOrderRequest = {
	partnerId: string;
	orderItems: CreateOrderItemRequest[];
	notes?: string | null;
	customerRewardId?: string | null;
};

export type CreateOrderItemRequest = {
	serviceId: string;
	quantity: number;
	unitPrice: number;
};

export type UpdateOrderRequest = {
	id: string;
	partnerId?: string;
	orderItems?: CreateOrderItemRequest[];
	notes?: string | null;
	status?: string;
};

export type UpdateOrderItemRequest = {
	orderItemId: string;
	quantity: number;
	unitPrice: number;
	totalPrice: number;
	weightInKg?: number | null;
};

export type OrderPrintDto = {
	orderId: string;
	orderCode: string;
	orderDate: string;
	partnerName: string;
	partnerDisplayName: string;
	partnerPhone: string;
	partnerAddress: string;
	companyName: string;
	companyPhone: string;
	companyAddress: string;
	items: OrderItemPrintDto[];
	totalAmount: number;
	paidAmount: number;
	remainingAmount: number;
	status: string;
	paymentStatus: string;
	notes: string;
	printType: string;
};

export type OrderItemPrintDto = {
	serviceName: string;
	quantity: number;
	unitOfMeasure: string;
	unitPrice: number;
	totalPrice: number;
};

export const getOrders = async (query: GetOrdersQuery) => {
	const { data } = await httpGet<PagedResult<OrderDto>>('/app/orders', {
		params: query,
	});
	return data;
};

export const getOrderById = async (id: string) => {
	const { data } = await httpGet<OrderDto>(`/app/orders/${id}`);
	return data;
};

export const createOrder = async (payload: CreateOrderRequest) => {
	const { data } = await httpPost<{ id: string }>('/app/orders', payload);
	return data;
};

export const updateOrder = async (id: string, payload: UpdateOrderRequest) => {
	await httpPut(`/app/orders/${id}`, payload);
};

export const deleteOrder = async (id: string) => {
	await httpDelete(`/app/orders/${id}`);
};

export const updateOrderStatus = async (orderId: string, status: string) => {
	await httpPut(`/app/orders/${orderId}/status`, { orderId, status });
};

export const updateOrderItem = async (orderItemId: string, payload: UpdateOrderItemRequest) => {
	await httpPut(`/orderitems/${orderItemId}`, payload);
};

/** Ưu đãi (voucher khách + promotion tức thời) có thể áp lên đơn; discountAmount do server tính. */
export type ApplicableOfferDto = {
	kind: 'reward' | 'promotion';
	id: string;
	name: string;
	code?: string | null;
	rewardType: string;
	rewardValue: number;
	rewardMaxAmount?: number | null;
	discountAmount: number;
	/** false → reward khách có nhưng không áp được lên đơn này (hiện mờ kèm lý do). */
	applicable?: boolean;
	notApplicableReason?: string | null;
	expiresAt?: string | null;
	description: string;
};

export const getApplicableOffers = async (orderId: string) => {
	const { data } = await httpGet<ApplicableOfferDto[]>(`/app/orders/${orderId}/applicable-offers`);
	return data;
};

export const getOrderPrint = async (orderId: string, printType: 'Receive' | 'Delivery' = 'Receive') => {
	const { data } = await httpGet<OrderPrintDto>(`/app/orders/${orderId}/print`, {
		params: { printType },
	});
	return data;
};
