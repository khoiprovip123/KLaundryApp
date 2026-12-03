import React from 'react';
import { Box, Card, CardBody, Flex, HStack, Icon, Text } from '@chakra-ui/react';
import type { IconType } from 'react-icons';

type StatCardProps = {
	label: string;
	value: React.ReactNode;
	hint?: React.ReactNode;
	icon: IconType;
	color?: string;
	bg?: string;
	emphasis?: boolean;
};

/** Compact KPI tile used on the dashboard and report summaries. */
const StatCard: React.FC<StatCardProps> = ({
	label,
	value,
	hint,
	icon,
	color = 'gray.600',
	bg = 'gray.50',
	emphasis = false,
}) => (
	<Card>
		<CardBody>
			<HStack justify="space-between" align="flex-start" mb={3}>
				<Text fontSize="sm" color="gray.500" fontWeight={500}>
					{label}
				</Text>
				<Flex align="center" justify="center" w={8} h={8} borderRadius="md" bg={bg} color={color}>
					<Icon as={icon} boxSize={4} />
				</Flex>
			</HStack>
			<Box fontSize={emphasis ? '2xl' : 'xl'} fontWeight={700} color="gray.900" lineHeight="1.2" className="tabular-nums">
				{value}
			</Box>
			{hint && (
				<Text mt={1} fontSize="xs" color="gray.400">
					{hint}
				</Text>
			)}
		</CardBody>
	</Card>
);

export default StatCard;
