import React from 'react';
import { Flex, Spinner, Text, VStack } from '@chakra-ui/react';

type PageLoaderProps = {
	label?: string;
	minH?: string;
};

const PageLoader: React.FC<PageLoaderProps> = ({ label = 'Đang tải dữ liệu…', minH = '320px' }) => (
	<Flex justify="center" align="center" minH={minH} w="full">
		<VStack spacing={3}>
			<Spinner size="lg" thickness="3px" color="blue.600" emptyColor="gray.200" />
			<Text fontSize="sm" color="gray.500">
				{label}
			</Text>
		</VStack>
	</Flex>
);

export default PageLoader;
