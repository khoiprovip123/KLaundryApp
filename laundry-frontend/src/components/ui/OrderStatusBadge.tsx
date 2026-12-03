import React from 'react';
import { Badge } from '@chakra-ui/react';
import { getOrderStatusColor, getOrderStatusLabel } from '../../constants/orderStatus';

type OrderStatusBadgeProps = {
	status: string;
	size?: 'sm' | 'md';
};

/** Single source of truth for the visual treatment of an order status. */
const OrderStatusBadge: React.FC<OrderStatusBadgeProps> = ({ status, size = 'sm' }) => (
	<Badge
		colorScheme={getOrderStatusColor(status)}
		variant="subtle"
		px={2.5}
		py={size === 'md' ? 1 : 0.5}
		fontSize={size === 'md' ? 'sm' : 'xs'}
	>
		{getOrderStatusLabel(status)}
	</Badge>
);

export default OrderStatusBadge;
