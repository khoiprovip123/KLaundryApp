import React from 'react';
import { Box, Flex, Skeleton, Table, TableContainer, Tbody, Td, Text, Th, Thead, Tr } from '@chakra-ui/react';

export type DataTableColumn<T> = {
	key: string;
	header: React.ReactNode;
	/** Right-align header + cell (số tiền, hành động). */
	isNumeric?: boolean;
	/** Chặn row-click khi bấm vào cell này (cột thao tác). */
	isActions?: boolean;
	/** Optional fixed/min width for the column. */
	width?: string;
	render: (item: T, index: number) => React.ReactNode;
};

type DataTableProps<T> = {
	items: T[];
	rowKey: (item: T) => string;
	columns: Array<DataTableColumn<T>>;
	loading?: boolean;
	/** Nội dung card mobile cho mỗi item; mặc định xếp các cột thành danh sách nhãn/giá trị. */
	renderMobileCard?: (item: T, index: number) => React.ReactNode;
	onRowClick?: (item: T) => void;
	/** Hiện khi không loading và không có dữ liệu. */
	empty?: React.ReactNode;
	/** Số dòng skeleton khi tải trang đầu (mặc định 5). */
	skeletonRows?: number;
};

/**
 * Chrome chung cho mọi danh sách: table sticky-header từ md trở lên, card mobile bên dưới,
 * skeleton khi tải trang đầu (giữ nguyên dữ liệu cũ + mờ khi refresh), và empty state.
 * Nội dung cell/card do từng trang quyết định qua `columns` / `renderMobileCard`.
 */
function DataTable<T>({
	items,
	rowKey,
	columns,
	loading = false,
	renderMobileCard,
	onRowClick,
	empty,
	skeletonRows = 5,
}: DataTableProps<T>) {
	const showSkeleton = loading && items.length === 0;
	const dim = loading && items.length > 0;

	const mobileCard = (item: T, index: number) =>
		renderMobileCard ? (
			renderMobileCard(item, index)
		) : (
			<Box>
				{columns.map((col) => (
					<Flex key={col.key} justify="space-between" align="baseline" gap={3} py={0.5}>
						<Text fontSize="xs" color="gray.400" whiteSpace="nowrap" flexShrink={0}>
							{col.header}
						</Text>
						<Text fontSize="sm" color="gray.700" textAlign="right" minW={0}>
							{col.render(item, index)}
						</Text>
					</Flex>
				))}
			</Box>
		);

	return (
		<>
			{/* Table — tablet/desktop */}
			<Box flex="1" minH="0" overflowY="auto" display={{ base: 'none', md: 'block' }}>
				<TableContainer>
					<Table size="sm" minW="max-content">
						<Thead position="sticky" top={0} zIndex={10}>
							<Tr>
								{columns.map((col) => (
									<Th key={col.key} isNumeric={col.isNumeric} width={col.width}>
										{col.header}
									</Th>
								))}
							</Tr>
						</Thead>
						<Tbody>
							{showSkeleton
								? Array.from({ length: skeletonRows }).map((_, i) => (
										<Tr key={`sk-${i}`}>
											{columns.map((col) => (
												<Td key={col.key} py={4}>
													<Skeleton h="14px" w={col.isNumeric ? '72px' : '80%'} />
												</Td>
											))}
										</Tr>
									))
								: items.map((item, index) => (
										<Tr
											key={rowKey(item)}
											cursor={onRowClick ? 'pointer' : undefined}
											opacity={dim ? 0.6 : 1}
											transition="opacity 0.15s"
											onClick={onRowClick ? () => onRowClick(item) : undefined}
										>
											{columns.map((col) => (
												<Td
													key={col.key}
													isNumeric={col.isNumeric}
													onClick={col.isActions && onRowClick ? (e) => e.stopPropagation() : undefined}
												>
													{col.render(item, index)}
												</Td>
											))}
										</Tr>
									))}
						</Tbody>
					</Table>
				</TableContainer>
			</Box>

			{/* Cards — phone */}
			<Box display={{ base: 'block', md: 'none' }} flex="1" overflowY="auto" opacity={dim ? 0.6 : 1} transition="opacity 0.15s">
				{showSkeleton
					? Array.from({ length: skeletonRows }).map((_, i) => (
							<Box key={`sk-${i}`} px={4} py={3} borderBottom="1px solid" borderColor="gray.100">
								<Skeleton h="16px" w="60%" mb={2} />
								<Skeleton h="12px" w="40%" />
							</Box>
						))
					: items.map((item, index) => (
							<Box
								key={rowKey(item)}
								px={4}
								py={3}
								borderBottom="1px solid"
								borderColor="gray.100"
								cursor={onRowClick ? 'pointer' : undefined}
								_active={{ bg: onRowClick ? 'gray.50' : undefined }}
								onClick={onRowClick ? () => onRowClick(item) : undefined}
							>
								{mobileCard(item, index)}
							</Box>
						))}
			</Box>

			{!loading && items.length === 0 && empty}
		</>
	);
}

export default DataTable;
