import axios, { AxiosError } from 'axios';
import type { AxiosRequestConfig, AxiosResponse } from 'axios';
import { useAuthStore } from '../store/auth';
import { useToastStore } from '../store/toast';
import { parseError, formatErrorWithCode } from '../utils/errorHandler';

function resolveBaseUrl(): string {
	// 1) Biến môi trường Vite (ưu tiên cao nhất — được set lúc build)
	//    - Production k8s: VITE_API_BASE_URL=/api  → nginx proxy đến backend
	//    - Local dev:      VITE_API_BASE_URL=http://localhost:44337/api
	// eslint-disable-next-line @typescript-eslint/ban-ts-comment
	// @ts-ignore import.meta env typing
	const fromEnv = import.meta?.env?.VITE_API_BASE_URL as string | undefined;
	if (fromEnv) return fromEnv;

	// 2) Subdomain URL tự động (tiemgiatui.klaundry.com → API cùng subdomain)
	const fromSubdomain = resolveApiBaseUrlFromSubdomain();
	if (fromSubdomain) return fromSubdomain;

	// 3) Cấu hình runtime trong localStorage
	const fromStorage = typeof window !== 'undefined' ? localStorage.getItem('apiBaseUrl') : null;
	if (fromStorage) return fromStorage;

	// 4) Fallback: localhost IIS Express
	return 'https://localhost:44337/api';
}

/**
 * Resolve base API URL theo subdomain hiện tại.
 *
 * Production:  frontend chạy tại tiemgiatui.klaundry.com
 *              → gọi API tại https://tiemgiatui.klaundry.com/api
 *              → backend tự đọc subdomain từ Host header
 *
 * Dev local:   thêm hosts file: 127.0.0.1 tiemgiatui.klaundry.com
 *              → truy cập frontend tại http://tiemgiatui.klaundry.com:5173
 *              → gọi API tại http://tiemgiatui.klaundry.com:44337/api
 */
function resolveApiBaseUrlFromSubdomain(): string | null {
	if (typeof window === 'undefined') return null;

	const hostname = window.location.hostname; // "tiemgiatui.klaundry.com"

	// Bỏ qua nếu là địa chỉ IP (vd: 192.168.1.1, 172.29.141.135)
	const isIpAddress = /^(\d{1,3}\.){3}\d{1,3}$/.test(hostname);
	if (isIpAddress) return null;

	const parts = hostname.split('.');

	// Chỉ xử lý khi có subdomain (>= 3 phần)
	if (parts.length < 3 || parts[0] === 'www') return null;

	// Giữ nguyên subdomain, chỉ đổi path thành /api
	// VD: tiemgiatui.klaundry.com:5173 → http://tiemgiatui.klaundry.com:44337/api
	// @ts-ignore
	const apiPort = import.meta?.env?.VITE_API_PORT as string ?? '30081';
	return `${window.location.protocol}//${hostname}:${apiPort}/api`;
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
	(err: AxiosError) => {
		// Xử lý 401 Unauthorized
		if (err?.response?.status === 401) {
			useAuthStore.getState().logout();
			// Hard redirect to login
			window.location.href = '/login';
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
			position: 'top-right',
		});
	}
}


