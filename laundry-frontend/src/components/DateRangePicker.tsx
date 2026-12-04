
import type { InputProps } from '@chakra-ui/react';
import {
	Box,
	Button,
	Flex,
	FormLabel,
	HStack,
	IconButton,
	Input,
	InputGroup,
	InputRightElement,
	Popover,
	PopoverBody,
	PopoverContent,
	PopoverTrigger,
	Portal,
	Select,
	useBreakpointValue,
	VStack,
} from '@chakra-ui/react';
import React, { useEffect, useState } from 'react';
import {
	FiCalendar,
	FiChevronLeft,
	FiChevronRight,
	FiX,
} from 'react-icons/fi';

interface DateRangePickerProps {
	dateFrom: string;
	dateTo: string;
	onDateFromChange: (date: string) => void;
	onDateToChange: (date: string) => void;
	labelFrom?: string;
	labelTo?: string;
	size?: InputProps['size'];
	w?: string;
}

const DateRangePicker: React.FC<DateRangePickerProps> = ({
	dateFrom,
	dateTo,
	onDateFromChange,
	onDateToChange,
	labelFrom = 'Ngày bắt đầu',
	labelTo = 'Ngày kết thúc',
	size = 'md',
	w = '280px',
}) => {
	const [isOpen, setIsOpen] = useState(false);
	const [leftMonth, setLeftMonth] = useState(new Date());
	const [rightMonth, setRightMonth] = useState(() => {
		const nextMonth = new Date();
		nextMonth.setMonth(nextMonth.getMonth() + 1);
		return nextMonth;
	});
	const [selectedOption, setSelectedOption] = useState<string>('custom');

	const showTwoCalendars = useBreakpointValue(
		{ base: false, lg: true },
		{ ssr: false }
	);

	const showSidebar = useBreakpointValue(
		{ base: false, md: true },
		{ ssr: false }
	);

	useEffect(() => {
		if (dateFrom) {
			const [year, month, day] = dateFrom.split('-').map(Number);
			const date = new Date(year, month - 1, day);

			setLeftMonth(
				new Date(date.getFullYear(), date.getMonth(), 1)
			);

			setRightMonth(
				new Date(date.getFullYear(), date.getMonth() + 1, 1)
			);
		}
	}, [dateFrom]);

	const formatDisplayDate = (dateString: string): string => {
		if (!dateString) return '';

		const [year, month, day] = dateString.split('-');
		return `${day}/${month}/${year}`;
	};

	const formatDateToYYYYMMDD = (date: Date): string => {
		const year = date.getFullYear();
		const month = String(date.getMonth() + 1).padStart(2, '0');
		const day = String(date.getDate()).padStart(2, '0');

		return `${year}-${month}-${day}`;
	};

	const getDaysInMonth = (date: Date): number => {
		return new Date(
			date.getFullYear(),
			date.getMonth() + 1,
			0
		).getDate();
	};

	const getFirstDayOfWeek = (date: Date): number => {
		return new Date(
			date.getFullYear(),
			date.getMonth(),
			1
		).getDay();
	};

	const isDateInRange = (day: number, month: Date): boolean => {
		const date = new Date(
			month.getFullYear(),
			month.getMonth(),
			day
		);

		const dateStr = formatDateToYYYYMMDD(date);

		if (!dateFrom || !dateTo) return false;

		return dateStr >= dateFrom && dateStr <= dateTo;
	};

	const isStartDate = (day: number, month: Date): boolean => {
		const date = new Date(
			month.getFullYear(),
			month.getMonth(),
			day
		);

		return formatDateToYYYYMMDD(date) === dateFrom;
	};

	const isEndDate = (day: number, month: Date): boolean => {
		const date = new Date(
			month.getFullYear(),
			month.getMonth(),
			day
		);

		return formatDateToYYYYMMDD(date) === dateTo;
	};

	const handleDateClick = (actualDate: Date) => {
		const dateStr = formatDateToYYYYMMDD(actualDate);

		if (!dateFrom || (dateFrom && dateTo)) {
			onDateFromChange(dateStr);
			onDateToChange('');
			setSelectedOption('custom');
		} else if (dateFrom && !dateTo) {
			if (dateStr >= dateFrom) {
				onDateToChange(dateStr);
				setIsOpen(false);
			} else {
				onDateToChange(dateFrom);
				onDateFromChange(dateStr);
			}

			setSelectedOption('custom');
		}
	};

	const handleQuickOption = (option: string) => {
		const today = new Date();
		today.setHours(0, 0, 0, 0);

		let fromDate: Date;
		let toDate: Date = new Date(today);

		switch (option) {
			case 'today':
				fromDate = new Date(today);
				break;

			case 'yesterday':
				fromDate = new Date(today);
				fromDate.setDate(fromDate.getDate() - 1);
				toDate = new Date(fromDate);
				break;

			case 'last7days':
				fromDate = new Date(today);
				fromDate.setDate(fromDate.getDate() - 6);
				break;

			case 'last30days':
				fromDate = new Date(today);
				fromDate.setDate(fromDate.getDate() - 29);
				break;

			case 'thisMonth':
				fromDate = new Date(
					today.getFullYear(),
					today.getMonth(),
					1
				);
				break;

			case 'lastMonth':
				fromDate = new Date(
					today.getFullYear(),
					today.getMonth() - 1,
					1
				);

				toDate = new Date(
					today.getFullYear(),
					today.getMonth(),
					0
				);
				break;

			default:
				return;
		}

		onDateFromChange(formatDateToYYYYMMDD(fromDate));
		onDateToChange(formatDateToYYYYMMDD(toDate));
		setSelectedOption(option);
		setIsOpen(false);
	};

	const quickOptions = [
		{ value: 'today', label: 'Hôm nay' },
		{ value: 'yesterday', label: 'Hôm qua' },
		{ value: 'last7days', label: '7 ngày qua' },
		{ value: 'last30days', label: '30 ngày qua' },
		{ value: 'thisMonth', label: 'Tháng này' },
		{ value: 'lastMonth', label: 'Tháng trước' },
		{ value: 'custom', label: 'Tùy chọn' },
	];

	const monthNames = [
		'Tháng 1',
		'Tháng 2',
		'Tháng 3',
		'Tháng 4',
		'Tháng 5',
		'Tháng 6',
		'Tháng 7',
		'Tháng 8',
		'Tháng 9',
		'Tháng 10',
		'Tháng 11',
		'Tháng 12',
	];

	const renderCalendar = (month: Date, isLeft: boolean) => {
		const daysInMonth = getDaysInMonth(month);
		const firstDayOfWeek = getFirstDayOfWeek(month);

		const days: Array<{
			day: number;
			isCurrentMonth: boolean;
			isPrevMonth?: boolean;
			isNextMonth?: boolean;
		}> = [];

		const prevMonth = new Date(
			month.getFullYear(),
			month.getMonth() - 1,
			1
		);

		const prevMonthDays = getDaysInMonth(prevMonth);

		for (let i = firstDayOfWeek - 1; i >= 0; i--) {
			days.push({
				day: prevMonthDays - i,
				isCurrentMonth: false,
				isPrevMonth: true,
			});
		}

		for (let day = 1; day <= daysInMonth; day++) {
			days.push({
				day,
				isCurrentMonth: true,
			});
		}

		const remainingDays = 42 - days.length;

		for (let day = 1; day <= remainingDays; day++) {
			days.push({
				day,
				isCurrentMonth: false,
				isNextMonth: true,
			});
		}

		const currentYear = new Date().getFullYear();

		const years = Array.from(
			{ length: 5 },
			(_, index) => currentYear - 2 + index
		);

		const weeks = Array.from(
			{ length: 6 },
			(_, index) => days.slice(index * 7, index * 7 + 7)
		);

		return (
			<VStack
				spacing={2}
				p={{ base: 2, md: 3 }}
				flex="1"
				minW={0}
				w="full"
			>
				<HStack
					justify="space-between"
					w="full"
					minW={0}
					spacing={1}
				>
					{isLeft ? (
						<IconButton
							aria-label="Tháng trước"
							icon={<FiChevronLeft />}
							size="sm"
							variant="ghost"
							flexShrink={0}
							onClick={() => {
								const newMonth = new Date(
									month.getFullYear(),
									month.getMonth() - 1,
									1
								);

								setLeftMonth(newMonth);
								setRightMonth(
									new Date(
										newMonth.getFullYear(),
										newMonth.getMonth() + 1,
										1
									)
								);
							}}
						/>
					) : (
						<Box w="32px" flexShrink={0} />
					)}

					<HStack spacing={1} minW={0} flex="1" justify="center">
						<Select
							size="sm"
							value={month.getMonth()}
							minW={0}
							w="100px"
							flex="1"
							onChange={(e) => {
								const newMonth = new Date(
									month.getFullYear(),
									parseInt(e.target.value),
									1
								);

								if (isLeft) {
									setLeftMonth(newMonth);
									setRightMonth(
										new Date(
											newMonth.getFullYear(),
											newMonth.getMonth() + 1,
											1
										)
									);
								} else {
									setRightMonth(newMonth);
									setLeftMonth(
										new Date(
											newMonth.getFullYear(),
											newMonth.getMonth() - 1,
											1
										)
									);
								}
							}}
						>
							{monthNames.map((name, index) => (
								<option key={index} value={index}>
									{name}
								</option>
							))}
						</Select>

						<Select
							size="sm"
							value={month.getFullYear()}
							minW={0}
							w="80px"
							flex="1"
							onChange={(e) => {
								const newMonth = new Date(
									parseInt(e.target.value),
									month.getMonth(),
									1
								);

								if (isLeft) {
									setLeftMonth(newMonth);
									setRightMonth(
										new Date(
											newMonth.getFullYear(),
											newMonth.getMonth() + 1,
											1
										)
									);
								} else {
									setRightMonth(newMonth);
									setLeftMonth(
										new Date(
											newMonth.getFullYear(),
											newMonth.getMonth() - 1,
											1
										)
									);
								}
							}}
						>
							{years.map((year) => (
								<option key={year} value={year}>
									{year}
								</option>
							))}
						</Select>
					</HStack>

					{!isLeft ? (
						<IconButton
							aria-label="Tháng sau"
							icon={<FiChevronRight />}
							size="sm"
							variant="ghost"
							flexShrink={0}
							onClick={() => {
								const newMonth = new Date(
									month.getFullYear(),
									month.getMonth() + 1,
									1
								);

								setRightMonth(newMonth);
								setLeftMonth(
									new Date(
										newMonth.getFullYear(),
										newMonth.getMonth() - 1,
										1
									)
								);
							}}
						/>
					) : (
						<Box w="32px" flexShrink={0} />
					)}
				</HStack>

				<HStack spacing={1} w="full" minW={0}>
					{['CN', 'T2', 'T3', 'T4', 'T5', 'T6', 'T7'].map(
						(day) => (
							<Box
								key={day}
								flex="1"
								minW={0}
								textAlign="center"
								fontSize="xs"
								fontWeight="semibold"
								color="gray.600"
								py={1}
							>
								{day}
							</Box>
						)
					)}
				</HStack>

				<VStack spacing={1} w="full" minW={0}>
					{weeks.map((week, weekIndex) => (
						<HStack
							key={weekIndex}
							spacing={1}
							w="full"
							minW={0}
						>
							{week.map((dayItem, dayIndex) => {
								const {
									day,
									isCurrentMonth,
									isPrevMonth,
									isNextMonth,
								} = dayItem;

								let actualDate: Date;

								if (isPrevMonth) {
									actualDate = new Date(
										month.getFullYear(),
										month.getMonth() - 1,
										day
									);
								} else if (isNextMonth) {
									actualDate = new Date(
										month.getFullYear(),
										month.getMonth() + 1,
										day
									);
								} else {
									actualDate = new Date(
										month.getFullYear(),
										month.getMonth(),
										day
									);
								}

								const isInRange =
									isCurrentMonth && isDateInRange(day, month);

								const isStart =
									isCurrentMonth && isStartDate(day, month);

								const isEnd =
									isCurrentMonth && isEndDate(day, month);

								const today = new Date();

								const isToday =
									isCurrentMonth &&
									day === today.getDate() &&
									month.getMonth() === today.getMonth() &&
									month.getFullYear() === today.getFullYear();

								return (
									<Button
										key={dayIndex}
										flex="1"
										minW={0}
										px={0}
										size="sm"
										h="32px"
										variant="ghost"
										borderRadius="md"
										bg={
											isStart || isEnd
												? 'blue.500'
												: isInRange
													? 'blue.100'
													: 'transparent'
										}
										color={
											isStart || isEnd
												? 'white'
												: !isCurrentMonth
													? 'gray.300'
													: isToday
														? 'blue.600'
														: 'gray.700'
										}
										fontWeight={
											isStart || isEnd || isToday
												? 'bold'
												: 'normal'
										}
										onClick={() => handleDateClick(actualDate)}
										disabled={!isCurrentMonth}
										opacity={!isCurrentMonth ? 0.4 : 1}
										_focus={{
											boxShadow: 'none',
											outline: 'none',
										}}
									>
										{day}
									</Button>
								);
							})}
						</HStack>
					))}
				</VStack>
			</VStack>
		);
	};

	const formatRangeDisplay = (): string => {
		if (!dateFrom && !dateTo) return '';

		if (dateFrom && !dateTo) {
			return formatDisplayDate(dateFrom);
		}

		if (!dateFrom && dateTo) {
			return formatDisplayDate(dateTo);
		}

		return `${formatDisplayDate(dateFrom)} - ${formatDisplayDate(dateTo)}`;
	};

	return (
		<Popover
			isOpen={isOpen}
			onOpen={() => setIsOpen(true)}
			onClose={() => setIsOpen(false)}
			placement="bottom-start"
			strategy="fixed"
			flip
			preventOverflow
			gutter={8}
			modifiers={[
				{
					name: 'preventOverflow',
					options: {
						boundary: 'viewport',
						padding: 12,
					},
				},
			]}
		>
			<Box w={w} maxW="100%" minW={0}>
				<FormLabel fontSize="sm" color="gray.600" mb={1}>
					{labelFrom && labelTo
						? `${labelFrom} - ${labelTo}`
						: labelFrom || labelTo}
				</FormLabel>

				<PopoverTrigger>
					<Box>
						<InputGroup size={size} w="full">
							<Input
								type="text"
								value={formatRangeDisplay()}
								placeholder="dd/mm/yyyy - dd/mm/yyyy"
								readOnly
								onClick={() => setIsOpen(true)}
								cursor="pointer"
								pr={dateFrom || dateTo ? '60px' : '40px'}
								_focus={{
									boxShadow: 'none',
									outline: 'none',
									borderColor: 'blue.500',
								}}
							/>

							<InputRightElement width="auto" pr={2}>
								<HStack spacing={1}>
									{(dateFrom || dateTo) && (
										<IconButton
											aria-label="Xóa lọc"
											icon={<FiX />}
											size="xs"
											variant="ghost"
											colorScheme="gray"
											onClick={(e) => {
												e.stopPropagation();
												onDateFromChange('');
												onDateToChange('');
												setSelectedOption('custom');
											}}
											_focus={{
												boxShadow: 'none',
												outline: 'none',
											}}
											_hover={{ bg: 'gray.100' }}
										/>
									)}

									<FiCalendar color="gray.400" />
								</HStack>
							</InputRightElement>
						</InputGroup>
					</Box>
				</PopoverTrigger>
			</Box>

			<Portal appendToParentPortal={false}>
				<PopoverContent
					w={
						showTwoCalendars
							? '680px'
							: 'calc(100vw - 24px)'
					}
					maxW="calc(100vw - 24px)"
					minW={0}
					maxH="calc(100dvh - 24px)"
					overflowX="hidden"
					overflowY="auto"
					boxSizing="border-box"
					borderRadius="lg"
					zIndex="popover"
					_focus={{
						outline: 'none',
						boxShadow: 'lg',
					}}
				>
					<PopoverBody p={0}>
						<Flex
							direction={showSidebar ? 'row' : 'column'}
							w="full"
							minW={0}
							align="stretch"
						>
							{/* Quick Options */}
							<Flex
								direction={
									showSidebar ? 'column' : 'row'
								}
								flexWrap={showSidebar ? 'nowrap' : 'wrap'}
								flexShrink={0}
								w={
									showSidebar
										? '150px'
										: 'full'
								}
								maxW="full"
								borderRight={
									showSidebar
										? '1px solid'
										: 'none'
								}
								borderBottom={
									showSidebar
										? 'none'
										: '1px solid'
								}
								borderColor="gray.200"
								p={1}
								gap={1}
							>
								{quickOptions.map((option) => (
									<Button
										key={option.value}
										variant="ghost"
										size="sm"
										justifyContent="flex-start"
										flexShrink={0}
										px={3}
										py={2}
										h="auto"
										minH="34px"
										borderRadius="md"
										bg={
											selectedOption === option.value
												? 'blue.500'
												: 'transparent'
										}
										color={
											selectedOption === option.value
												? 'white'
												: 'gray.700'
										}
										_hover={{
											bg:
												selectedOption === option.value
													? 'blue.600'
													: 'gray.100',
										}}
										onClick={() => {
											if (option.value === 'custom') {
												setSelectedOption('custom');
											} else {
												handleQuickOption(option.value);
											}
										}}
										_focus={{
											boxShadow: 'none',
											outline: 'none',
										}}
									>
										{option.label}
									</Button>
								))}
							</Flex>

							{/* Calendar Section */}
							<Flex
								flex="1"
								minW={0}
								w="full"
								overflow="hidden"
								align="stretch"
							>
								<Box flex="1" minW={0}>
									{renderCalendar(leftMonth, true)}
								</Box>

								{showTwoCalendars && (
									<>
										<Box
											w="1px"
											flexShrink={0}
											bg="gray.200"
										/>

										<Box flex="1" minW={0}>
											{renderCalendar(rightMonth, false)}
										</Box>
									</>
								)}
							</Flex>
						</Flex>
					</PopoverBody>
				</PopoverContent>
			</Portal>
		</Popover>
	);
};

export default DateRangePicker;
