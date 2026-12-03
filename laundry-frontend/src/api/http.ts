import axios, { AxiosError } from 'axios';
import type { AxiosRequestConfig, AxiosResponse } from 'axios';
import { useAuthStore } from '../store/auth';
import { useToastStore } from '../store/toast';
import { parseError, formatErrorWithCode } from '../utils/errorHandler';

// 401 xảy ra ở khu vực nào thì redirect về login khu vực đó
function loginPathForArea(): string {
	return window.location.pathname.startsWith('/admin') ? '/admin/login' : '/app/login';
}

function resolveBaseUrl(): string {
	// 1) Biến môi trường Vite (ưu tiên cao nhất — được set lúc build)
	//    - Production: VITE_API_BASE_URL=/api  → nginx proxy đến backend
	//    - Dev local : dùng vite proxy /api (vite.config.ts)
	const fromEnv = (import.meta as any).env?.VITE_API_BASE_URL as string | undefined;
	if (fromEnv) return fromEnv;

	// 2) Fallback: cùng origin (nginx proxy / vite proxy)
	return '/api';
}

const baseURL = resolveBaseUrl();

export const http = axios.create({
	baseURL,
	timeout: 30000, // 30 seconds timeout
});

http.interceptors.request.use(
	(config) => {
		config.headers = config.headers ?? {};

		// Tenant được resolve tự động từ subdomain trong Host header
		// Backend đọc: tiemgiatui.klaundry.com → tenant "tiemgiatui"
		// Không cần gửi __tenant header thủ công.

		const token = useAuthStore.getState().token;
		if (token) {
			config.headers.Authorization = `Bearer ${token}`;
		}

		return config;
	},
	(error) => {
		console.error('Request error:', error);
		return Promise.reject(error);
	}
);

http.interceptors.response.use(
	(res) => res,
	async (err: AxiosError) => {
		const config = err.config as any;

		// Xử lý 401 Unauthorized: thử refresh rồi retry 1 lần, fail thì logout
		if (err?.response?.status === 401) {
			// 401 ở chính endpoint refresh → refresh token hết hạn, logout ngay
			if (config?.url?.includes('/auth/refresh')) {
				useAuthStore.getState().logout();
				window.location.href = loginPathForArea();
				return Promise.reject(err);
			}

			if (config && !config._retry) {
				config._retry = true;
				try {
					await useAuthStore.getState().refreshSession();
					config.headers = config.headers ?? {};
					config.headers.Authorization = `Bearer ${useAuthStore.getState().token}`;
					return http(config);
				} catch {
					// refresh fail → rơi xuống logout bên dưới
				}
			}

			useAuthStore.getState().logout();
			// Redirect về login đúng khu vực (admin vào /admin, còn lại về /app)
			window.location.href = loginPathForArea();
			return Promise.reject(err);
		}

		// Parse error để có thông tin chi tiết
		const parsedError = parseError(err);
		
		// Log error để debug
		console.error('API Error:', {
			status: err?.response?.status,
			code: parsedError.code,
			message: parsedError.message,
			details: parsedError.details,
			url: err?.config?.url,
		});

		// Trả về error với thông tin đã được parse
		// Các component có thể access err.response.data để lấy ErrorResponse
		return Promise.reject(err);
	}
);

/**
 * Wrapper functions cho các phương thức HTTP với tự động parse và hiển thị lỗi
 * Sử dụng các functions này thay vì gọi trực tiếp http.get/post/put/patch/delete
 * để có xử lý lỗi đồng nhất cho cả project
 */

type HttpOptions = AxiosRequestConfig & {
	/**
	 * Tắt tự động hiển thị toast khi có lỗi (mặc định: false)
	 * Nếu true, sẽ không hiển thị toast, chỉ parse error và throw
	 */
	silent?: boolean;
};

/**
 * Wrapper cho http.get với tự động parse và hiển thị lỗi
 */
export const httpGet = async <T = any>(
	url: string,
	config?: HttpOptions
): Promise<AxiosResponse<T>> => {
	try {
		return await http.get<T>(url, config);
	} catch (err) {
		handleHttpError(err, config?.silent);
		throw err;
	}
};

/**
 * Wrapper cho http.post với tự động parse và hiển thị lỗi
 */
export const httpPost = async <T = any>(
	url: string,
	data?: any,
	config?: HttpOptions
): Promise<AxiosResponse<T>> => {
	try {
		return await http.post<T>(url, data, config);
	} catch (err) {
		handleHttpError(err, config?.silent);
		throw err;
	}
};

/**
 * Wrapper cho http.put với tự động parse và hiển thị lỗi
 */
export const httpPut = async <T = any>(
	url: string,
	data?: any,
	config?: HttpOptions
): Promise<AxiosResponse<T>> => {
	try {
		return await http.put<T>(url, data, config);
	} catch (err) {
		handleHttpError(err, config?.silent);
		throw err;
	}
};

/**
 * Wrapper cho http.patch với tự động parse và hiển thị lỗi
 */
export const httpPatch = async <T = any>(
	url: string,
	data?: any,
	config?: HttpOptions
): Promise<AxiosResponse<T>> => {
	try {
		return await http.patch<T>(url, data, config);
	} catch (err) {
		handleHttpError(err, config?.silent);
		throw err;
	}
};

/**
 * Wrapper cho http.delete với tự động parse và hiển thị lỗi
 */
export const httpDelete = async <T = any>(
	url: string,
	config?: HttpOptions
): Promise<AxiosResponse<T>> => {
	try {
		return await http.delete<T>(url, config);
	} catch (err) {
		handleHttpError(err, config?.silent);
		throw err;
	}
};

/**
 * Hàm xử lý lỗi HTTP: parse error và hiển thị toast
 */
function handleHttpError(err: unknown, silent?: boolean): void {
	// Không hiển thị toast nếu silent = true
	if (silent) {
		return;
	}

	// Không hiển thị toast cho lỗi 401 (đã được xử lý trong interceptor)
	if (err instanceof AxiosError && err?.response?.status === 401) {
		return;
	}

	// Parse error
	const errorWithCode = formatErrorWithCode(err);

	// Lấy toast function từ store
	const toast = useToastStore.getState().toast;

	// Hiển thị toast nếu có toast function
	if (toast) {
		const toastTitle = errorWithCode.code
			? `Có lỗi xảy ra [${errorWithCode.code}]`
			: 'Có lỗi xảy ra';

		toast({
			title: toastTitle,
			description: errorWithCode.message + (errorWithCode.details ? `\n${errorWithCode.details}` : ''),
			status: 'error',
			duration: 5000,
			isClosable: true,
			// position lấy từ ChakraProvider.toastOptions (top-right) — 1 chỗ duy nhất toàn app.
		});
	}
}


