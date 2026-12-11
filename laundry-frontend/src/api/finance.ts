import { httpGet, httpPost, httpPut } from './http';

export type FinanceCategoryDto = {
	id: string;
	kind: string;
	name: string;
	active: boolean;
	dateCreated: string;
	/** Số giao dịch active trong tháng hiện tại. */
	usageCount: number;
};

export type ExpenseDto = {
	id: string;
	expenseCode: string;
	amount: number;
	categoryId: string;
	categoryName: string;
	expenseDate: string;
	paymentMethod: string;
	payee?: string | null;
	note?: string | null;
	status: string;
	cancelReason?: string | null;
	createdByName?: string | null;
	dateCreated: string;
};

export type OtherIncomeDto = {
	id: string;
	incomeCode: string;
	amount: number;
	categoryId: string;
	categoryName: string;
	incomeDate: string;
	paymentMethod: string;
	source?: string | null;
	note?: string | null;
	status: string;
	cancelReason?: string | null;
	createdByName?: string | null;
	dateCreated: string;
};

export type CashbookTransactionDto = {
	id: string;
	sourceType: 'payment' | 'refund' | 'expense' | 'other_income';
	code: string;
	direction: 'in' | 'out';
	categoryName: string;
	content: string;
	paymentMethod: string;
	amount: number;
	occurredAt: string;
	status: string;
	/** Lý do hủy — chỉ khác null với dòng đã hủy (hiển thị mờ trong sổ). */
	cancelReason?: string | null;
	createdByName?: string | null;
	orderId?: string | null;
	orderCode?: string | null;
	partnerId?: string | null;
	partnerName?: string | null;
};

export type CashbookDashboardDto = {
	paymentIncome: number;
	paymentCount: number;
	otherIncome: number;
	otherIncomeCount: number;
	expenseTotal: number;
	expenseCount: number;
	refundTotal: number;
	refundCount: number;
	netFlow: number;
	expenseByCategory: { categoryId: string; categoryName: string; total: number; count: number }[];
	incomeByMethod: { paymentMethod: string; total: number; count: number }[];
};

export type RefundDto = {
	id: string;
	refundCode: string;
	orderId: string;
	orderCode: string;
	partnerId?: string | null;
	partnerName: string;
	amount: number;
	paymentMethod: string;
	refundDate?: string | null;
	reason?: string | null;
	status: string;
	createdByName?: string | null;
	dateCreated: string;
};

export type OutstandingOrderDto = {
	orderId: string;
	orderCode: string;
	dateCreated: string;
	netTotal: number;
	paidAmount: number;
	residual: number;
	status?: string | null;
};

export type CustomerDebtDto = {
	partnerId: string;
	partnerName: string;
	partnerRef: string;
	phone?: string | null;
	totalOrderValue: number;
	totalPaid: number;
	totalRefunded: number;
	outstanding: number;
	outstandingOrders: OutstandingOrderDto[];
};

export type PagedResult<T> = {
	offset: number;
	limit: number;
	totalItems: number;
	items: T[];
};

const dayStr = (d: Date) => d.toISOString().slice(0, 10);

export const getCashbookDashboard = async (params: { dateFrom?: string; dateTo?: string }) => {
	const { data } = await httpGet<CashbookDashboardDto>('/finance/dashboard', { params });
	return data;
};

export const getCashbookTransactions = async (query: {
	limit?: number;
	offset?: number;
	direction?: string;
	sourceType?: string;
	dateFrom?: string;
	dateTo?: string;
	search?: string;
}) => {
	const { data } = await httpGet<PagedResult<CashbookTransactionDto>>('/finance/transactions', { params: query });
	return data;
};

// ─── Danh mục ───
export const getFinanceCategories = async (kind?: string) => {
	const { data } = await httpGet<PagedResult<FinanceCategoryDto>>('/finance/categories', {
		params: kind ? { kind } : {},
	});
	return data;
};

export const createFinanceCategory = async (payload: { name: string; kind: string }) => {
	const { data } = await httpPost<{ id: string }>('/finance/categories', payload);
	return data;
};

export const updateFinanceCategory = async (id: string, name: string) => {
	await httpPut(`/finance/categories/${id}`, { name });
};

export const setFinanceCategoryActive = async (id: string, active: boolean) => {
	await httpPost(`/finance/categories/${id}/set-active`, { active });
};

// ─── Khoản chi ───
export const getExpenses = async (query: { limit?: number; offset?: number; dateFrom?: string; dateTo?: string; search?: string }) => {
	const { data } = await httpGet<PagedResult<ExpenseDto>>('/finance/expenses', { params: query });
	return data;
};

export const createExpense = async (payload: {
	amount: number;
	categoryId: string;
	expenseDate: string;
	paymentMethod: string;
	payee?: string | null;
	note?: string | null;
}) => {
	const { data } = await httpPost<{ id: string }>('/finance/expenses', payload);
	return data;
};

export const updateExpense = async (
	id: string,
	payload: {
		amount: number;
		categoryId: string;
		expenseDate: string;
		paymentMethod: string;
		payee?: string | null;
		note?: string | null;
	},
) => {
	await httpPut(`/finance/expenses/${id}`, payload);
};

export const cancelExpense = async (id: string, reason: string) => {
	await httpPost(`/finance/expenses/${id}/cancel`, { reason });
};

// ─── Khoản thu khác ───
export const getOtherIncomes = async (query: { limit?: number; offset?: number; dateFrom?: string; dateTo?: string; search?: string }) => {
	const { data } = await httpGet<PagedResult<OtherIncomeDto>>('/finance/incomes', { params: query });
	return data;
};

export const createOtherIncome = async (payload: {
	amount: number;
	categoryId: string;
	incomeDate: string;
	paymentMethod: string;
	source?: string | null;
	note?: string | null;
}) => {
	const { data } = await httpPost<{ id: string }>('/finance/incomes', payload);
	return data;
};

export const updateOtherIncome = async (
	id: string,
	payload: {
		amount: number;
		categoryId: string;
		incomeDate: string;
		paymentMethod: string;
		source?: string | null;
		note?: string | null;
	},
) => {
	await httpPut(`/finance/incomes/${id}`, payload);
};

export const cancelOtherIncome = async (id: string, reason: string) => {
	await httpPost(`/finance/incomes/${id}/cancel`, { reason });
};

// ─── Công nợ ───
export const getDebtors = async (query?: { limit?: number; offset?: number; search?: string }) => {
	const { data } = await httpGet<[CustomerDebtDto[], number]>('/finance/debts', { params: query });
	return data;
};

export const getCustomerDebt = async (partnerId: string) => {
	const { data } = await httpGet<CustomerDebtDto>(`/finance/debts/${partnerId}`);
	return data;
};

// ─── Hoàn tiền ───
export const getRefunds = async (query: { limit?: number; offset?: number; orderId?: string; partnerId?: string; dateFrom?: string; dateTo?: string }) => {
	const { data } = await httpGet<PagedResult<RefundDto>>('/refunds', { params: query });
	return data;
};

export const createRefund = async (payload: {
	orderId: string;
	amount: number;
	paymentMethod: string;
	refundDate: string;
	reason: string;
}) => {
	const { data } = await httpPost<{ id: string }>('/refunds', payload);
	return data;
};

export const cancelRefund = async (id: string, reason: string) => {
	await httpPost(`/refunds/${id}/cancel`, { reason });
};

export { dayStr };
