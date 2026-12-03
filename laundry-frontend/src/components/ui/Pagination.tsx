import React from 'react';
import { Box, Button, Flex, HStack, IconButton, Select, Text } from '@chakra-ui/react';
import { ChevronLeftIcon, ChevronRightIcon } from '@chakra-ui/icons';

type PaginationProps = {
	totalItems: number;
	pageSize: number;
	offset: number;
	onPageChange: (page: number) => void;
	onPageSizeChange?: (size: number) => void;
	isDisabled?: boolean;
	/** Optional custom label, defaults to "bản ghi" */
	itemLabel?: string;
};

const PAGE_SIZES = [10, 20, 50, 100];

const buildPageNumbers = (current: number, total: number): (number | '...')[] => {
	if (total <= 7) return Array.from({ length: total }, (_, i) => i + 1);
	if (current <= 4) return [1, 2, 3, 4, 5, '...', total];
	if (current >= total - 3) return [1, '...', total - 4, total - 3, total - 2, total - 1, total];
	return [1, '...', current - 1, current, current + 1, '...', total];
};

/**
 * Shared list footer: range summary, page-size selector and page navigation.
 * Renders a compact "Trang x / y" control on phones instead of a shrinking row of buttons.
 */
const Pagination: React.FC<PaginationProps> = ({
	totalItems,
	pageSize,
	offset,
	onPageChange,
	onPageSizeChange,
	isDisabled = false,
	itemLabel = 'bản ghi',
}) => {
	const totalPages = Math.max(1, Math.ceil(totalItems / pageSize));
	const currentPage = Math.min(totalPages, Math.floor(offset / pageSize) + 1);
	const from = totalItems === 0 ? 0 : offset + 1;
	const to = Math.min(offset + pageSize, totalItems);
	const pages = buildPageNumbers(currentPage, totalPages);

	return (
		<Flex
			direction={{ base: 'column', sm: 'row' }}
			justify="space-between"
			align={{ base: 'stretch', sm: 'center' }}
			gap={3}
			px={{ base: 4, md: 5 }}
			py={3}
			borderTop="1px solid"
			borderColor="gray.200"
			bg="white"
			flexWrap="wrap"
		>
			<HStack spacing={2} flexWrap="wrap">
				<Text fontSize="sm" color="gray.500" whiteSpace="nowrap">
					{from}–{to} / {totalItems} {itemLabel}
				</Text>
				{onPageSizeChange && (
					<HStack spacing={2}>
						<Select
							value={pageSize}
							onChange={(e) => onPageSizeChange(Number(e.target.value))}
							size="sm"
							w="76px"
							bg="white"
							isDisabled={isDisabled}
							aria-label="Số dòng mỗi trang"
						>
							{PAGE_SIZES.map((size) => (
								<option key={size} value={size}>
									{size}
								</option>
							))}
						</Select>
						<Text fontSize="sm" color="gray.500" whiteSpace="nowrap">
							/ trang
						</Text>
					</HStack>
				)}
			</HStack>

			<HStack spacing={1} justify={{ base: 'space-between', sm: 'flex-end' }}>
				<IconButton
					aria-label="Trang trước"
					icon={<ChevronLeftIcon />}
					size="sm"
					variant="outline"
					onClick={() => onPageChange(currentPage - 1)}
					isDisabled={isDisabled || currentPage <= 1}
				/>

				<Box display={{ base: 'none', sm: 'flex' }} gap={1}>
					{pages.map((page, index) =>
						page === '...' ? (
							<Box key={`gap-${index}`} px={1.5} py={1} fontSize="sm" color="gray.400">
								…
							</Box>
						) : (
							<Button
								key={page}
								size="sm"
								minW="9"
								variant={page === currentPage ? 'solid' : 'ghost'}
								colorScheme={page === currentPage ? 'blue' : 'gray'}
								onClick={() => onPageChange(page)}
								isDisabled={isDisabled}
							>
								{page}
							</Button>
						)
					)}
				</Box>

				<Text display={{ base: 'block', sm: 'none' }} fontSize="sm" color="gray.600" fontWeight={500}>
					Trang {currentPage} / {totalPages}
				</Text>

				<IconButton
					aria-label="Trang sau"
					icon={<ChevronRightIcon />}
					size="sm"
					variant="outline"
					onClick={() => onPageChange(currentPage + 1)}
					isDisabled={isDisabled || currentPage >= totalPages}
				/>
			</HStack>
		</Flex>
	);
};

export default Pagination;
