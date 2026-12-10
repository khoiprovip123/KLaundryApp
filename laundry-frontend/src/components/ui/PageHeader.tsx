import React from 'react';
import { Box, Flex, Heading, HStack, Text } from '@chakra-ui/react';

type PageHeaderProps = {
	title: React.ReactNode;
	description?: React.ReactNode;
	actions?: React.ReactNode;
	breadcrumb?: React.ReactNode;
};

/**
 * Consistent page title block: optional breadcrumb, title, short description,
 * and a right-aligned action group that stacks below the title on small screens.
 */
const PageHeader: React.FC<PageHeaderProps> = ({ title, description, actions, breadcrumb }) => (
	<Box mb={{ base: 4, md: 6 }}>
		{breadcrumb && <Box mb={2}>{breadcrumb}</Box>}
		<Flex
			direction={{ base: 'column', md: 'row' }}
			align={{ base: 'stretch', md: 'center' }}
			justify="space-between"
			gap={3}
		>
			<Box minW={0}>
				<Heading as="h1" fontSize={{ base: 'xl', md: '2xl' }} lineHeight="1.3" color="gray.900">
					{title}
				</Heading>
				{description && (
					<Text mt={1} fontSize="sm" color="gray.500">
						{description}
					</Text>
				)}
			</Box>
			{actions && (
				<HStack
					spacing={2}
					flexWrap="wrap"
					justifyContent="flex-end"
					alignSelf={{ base: 'flex-end', md: 'auto' }}
					flexShrink={0}
				>
					{actions}
				</HStack>
			)}
		</Flex>
	</Box>
);

export default PageHeader;
