import React from 'react';
import { Box, Flex, Text, VStack } from '@chakra-ui/react';

type EmptyStateProps = {
	icon?: React.ReactNode;
	title: string;
	description?: React.ReactNode;
	action?: React.ReactNode;
};

const EmptyState: React.FC<EmptyStateProps> = ({ icon, title, description, action }) => (
	<Flex direction="column" align="center" justify="center" py={{ base: 12, md: 16 }} px={4} textAlign="center">
		<VStack spacing={3}>
			{icon && (
				<Box
					display="flex"
					alignItems="center"
					justifyContent="center"
					w={12}
					h={12}
					borderRadius="full"
					bg="gray.100"
					color="gray.400"
					fontSize="xl"
				>
					{icon}
				</Box>
			)}
			<Box>
				<Text fontWeight={600} fontSize="md" color="gray.700">
					{title}
				</Text>
				{description && (
					<Text mt={1} fontSize="sm" color="gray.500" maxW="sm">
						{description}
					</Text>
				)}
			</Box>
			{action}
		</VStack>
	</Flex>
);

export default EmptyState;
