import { useToast as useChakraToast } from '@chakra-ui/react';

// Position mặc định (top-right) lấy từ ChakraProvider.toastOptions trong main.tsx.
export const useToast = () => {
	const toast = useChakraToast();
	return toast;
};

