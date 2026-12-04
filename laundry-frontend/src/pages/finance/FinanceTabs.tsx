import React from 'react';
import { Box, HStack } from '@chakra-ui/react';
import { NavLink } from 'react-router-dom';

const ITEMS = [
	{ to: '/app/finance', label: 'Tổng quan' },
	{ to: '/app/finance/transactions', label: 'Sổ giao dịch' },
	{ to: '/app/finance/expenses', label: 'Khoản chi' },
	{ to: '/app/finance/incomes', label: 'Thu khác' },
	{ to: '/app/finance/debts', label: 'Công nợ' },
	{ to: '/app/finance/categories', label: 'Danh mục' },
];

/** Tab điều hướng dùng chung cho các màn thu/chi — route con trước đây không có chỗ nào link tới. */
const FinanceTabs: React.FC = () => (
	<Box mb={{ base: 3, md: 4 }} overflowX="auto">
		<HStack spacing={1} as="nav" aria-label="Mục thu/chi">
			{ITEMS.map((item) => (
				<NavLink key={item.to} to={item.to} end={item.to === '/app/finance'}>
					{({ isActive }) => (
						<Box
							px={3}
							py={1.5}
							borderRadius="md"
							fontSize="sm"
							fontWeight={isActive ? 600 : 500}
							whiteSpace="nowrap"
							color={isActive ? 'blue.700' : 'gray.500'}
							bg={isActive ? 'blue.50' : 'transparent'}
							_hover={{ color: isActive ? 'blue.700' : 'gray.800', bg: isActive ? 'blue.50' : 'gray.100' }}
						>
							{item.label}
						</Box>
					)}
				</NavLink>
			))}
		</HStack>
	</Box>
);

export default FinanceTabs;
