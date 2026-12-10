import { AxiosError } from 'axios';
import { useToastStore } from '../store/toast';

export interface ApiError {
  message: string;
  statusCode?: number;
  details?: any;
}

export const handleApiError = (error: AxiosError): ApiError => {
  if (error.response) {
    const data = error.response.data as any;
    return {
      message: data?.error?.message || data?.message || 'An error occurred',
      statusCode: error.response.status,
      details: data,
    };
  }

  if (error.request) {
    return {
      message: 'No response from server',
      statusCode: 0,
    };
  }

  return {
    message: error.message || 'Unknown error',
  };
};

export const showErrorToast = (error: AxiosError) => {
  const apiError = handleApiError(error);
  const toast = useToastStore.getState().toast;

  if (toast) {
    toast({
      title: 'Error',
      description: apiError.message,
      status: 'error',
      duration: 5000,
      isClosable: true,
    });
  }
};
