import { httpGet } from './http';

export type RevenueReportDto = {
	dateFrom: string;
	dateTo: string;
	/** Doanh thu gộp (trước khuyến mãi) */
	totalRevenue: number;
	/** Tổng giảm giá KM */
	totalDiscount?: number;
	/** Doanh thu thuần = totalRevenue - totalDiscount */
	totalNetRevenue?: number;
	/** Tiền đã thu của các đơn trong kỳ (khác dòng tiền thực thu — xem cashflow) */
	totalCollected?: number;
	totalRefunded?: number;
	totalOrders: number;
	totalDebt: number;
	revenueByService: RevenueByServiceDto[];
	revenueByCustomer: RevenueByCustomerDto[];
	dailyDetails: DailyRevenueDetailDto[];
};

export type RevenueByServiceDto = {
	serviceId: string;
	serviceName: string;
	revenue: number;
	orderCount: number;
	quantity: number;
};

export type RevenueByCustomerDto = {
	partnerId: string;
	partnerName: string;
	partnerDisplayName: string;
	revenue: number;
	paidAmount: number;
	debtAmount: number;
	orderCount: number;
};

export type DailyRevenueDetailDto = {
	date: string;
	revenue: number;
	discountAmount?: number;
	netRevenue?: number;
	/** Tiền đã thu của các đơn tạo trong ngày */
	paidAmount?: number;
	orderCount: number;
	paidOrders: number;
	debtOrders: number;
};

export type GetRevenueReportQuery = {
	dateFrom: string;
	dateTo: string;
	includeByService?: boolean;
	includeByCustomer?: boolean;
	includeDailyDetails?: boolean;
};

export type DailyCashflowDto = {
	date: string;
	income: number;
	expense: number;
};

export const getRevenueReport = async (query: GetRevenueReportQuery) => {
	const { data } = await httpGet<RevenueReportDto>('/app/reports/revenue', {
		params: query,
	});
	return data;
};

export const getCashflowReport = async (query: { dateFrom: string; dateTo: string }) => {
	const { data } = await httpGet<DailyCashflowDto[]>('/app/reports/cashflow', { params: query });
	return data;
};

