import React, { useCallback, useEffect, useMemo, useState } from 'react';
import {
	Alert,
	AlertDescription,
	AlertIcon,
	Box,
	Button,
	Flex,
	Grid,
	HStack,
	IconButton,
	Icon,
	Input,
	InputGroup,
	InputLeftElement,
	Text,
	VStack,
} from '@chakra-ui/react';
import {
	FiAlertCircle,
	FiCalendar,
	FiDollarSign,
	FiInbox,
	FiMapPin,
	FiPlus,
	FiRefreshCw,
	FiSearch,
	FiZap,
} from 'react-icons/fi';
import { GiWashingMachine } from 'react-icons/gi';
import { FiBarChart2, FiHome, FiShoppingBag, FiUser } from 'react-icons/fi';
import { useLocation, useNavigate } from 'react-router-dom';
import { getCountOrdersTodayByStatus } from '../../api/dashboard';
import { getOrders, type OrderDto } from '../../api/orders';
import EmptyState from '../../components/ui/EmptyState';
import OrderStatusBadge from '../../components/ui/OrderStatusBadge';
import PageLoader from '../../components/ui/PageLoader';
import { OrderStatus } from '../../constants/orderStatus';
import { formatCurrencyDisplay } from '../../utils/currencyFormat';
import { useAuthStore } from '../../store/auth';
import ProfileModal from '../../components/ProfileModal';
import { Permissions } from '../../constants/permissions';

// ==== Định dạng ====
const formatTime = (value: string) =>
	new Date(value).toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' });

/** Nhãn + màu badge trạng thái thanh toán — tách biệt với trạng thái đơn. */
const paymentStatusBadge = (order: OrderDto): { label: string; scheme: string } => {
	const s = (order.paymentStatus ?? '').toLowerCase();
	if (s === 'paid' || order.paymentStatus === 'Đã thanh toán') return { label: 'Đã thanh toán', scheme: 'green' };
	if (s === 'partially_paid' || order.paymentStatus === 'Thanh toán một phần')
		return { label: 'Trả một phần', scheme: 'orange' };
	return { label: 'Chưa trả tiền', scheme: 'gray' };
};

// Màu thanh trạng thái bên trái card + chip (đồng bộ bảng màu trang Tổng quan)
const STATUS_BAR: Record<string, string> = {
	[OrderStatus.Received]: 'blue.500',
	[OrderStatus.Processing]: 'orange.400',
	[OrderStatus.Completed]: 'green.500',
	[OrderStatus.Delivered]: 'purple.500',
};

// Nhãn ngắn cho chip lọc (trạng thái thật của hệ thống — không thêm trạng thái mới)
const STATUS_CHIPS: { key: string; label: string }[] = [
	{ key: '', label: 'Tất cả' },
	{ key: OrderStatus.Received, label: 'Đã nhận đồ' },
	{ key: OrderStatus.Processing, label: 'Đang giặt' },
	{ key: OrderStatus.Completed, label: 'Đã giặt xong' },
	{ key: OrderStatus.Delivered, label: 'Đã giao' },
];

const ROLE_LABELS: Record<string, string> = {
	SuperAdmin: 'Quản trị hệ thống',
	UserRoot: 'Chủ cửa hàng',
	Manager: 'Quản lý',
	Employee: 'Nhân viên',
};

const OrderCard: React.FC<{ order: OrderDto }> = ({ order }) => {
	const navigate = useNavigate();
	const totalWeight = order.orderItems.reduce((sum, i) => (i.isWeightBased ? sum + (i.weightInKg || 0) : sum), 0);
	const itemCount = order.orderItemCount ?? order.orderItems.length;
	const pay = paymentStatusBadge(order);

	return (
		<Box
			as="button"
			textAlign="left"
			w="full"
			bg="white"
			borderRadius="lg"
			border="1px solid"
			borderColor="gray.200"
			borderLeft="4px solid"
			borderLeftColor={STATUS_BAR[order.status] ?? 'gray.300'}
			py={3}
			px={4}
			boxShadow="sm"
			onClick={() => navigate(`/app/orders/${order.id}`)}
			_hover={{ borderColor: 'gray.300', boxShadow: 'md' }}
			_focus={{ boxShadow: 'outline' }}
		>
			<Flex justify="space-between" align="center" mb={1.5} gap={2}>
				<HStack spacing={2} minW={0}>
					<OrderStatusBadge status={order.status} />
					<Text fontSize="xs" color="gray.400" flexShrink={0}>
						{formatTime(order.dateCreated)}
					</Text>
				</HStack>
				<Text fontSize="xs" fontWeight={600} color="blue.600" flexShrink={0}>
					{order.code}
				</Text>
			</Flex>
			<Text fontWeight={600} fontSize="sm" color="gray.800" noOfLines={1}>
				{order.partnerDisplayName || order.partnerName}
				{order.partnerPhone && (
					<Text as="span" fontWeight={400} fontSize="xs" color="gray.400" ml={2}>
						{order.partnerPhone}
					</Text>
				)}
			</Text>
			<Flex justify="space-between" align="center" mt={1.5} gap={2}>
				<HStack spacing={1.5} minW={0} fontSize="xs" color="gray.500">
					<Text flexShrink={0}>
						{itemCount} món{totalWeight > 0 ? ` · ${totalWeight} kg` : ''}
					</Text>
					{(order.unweighedItemCount ?? 0) > 0 && (
						<Text color="orange.600" fontWeight={600} flexShrink={0}>
							· {order.unweighedItemCount} món chưa cân
						</Text>
					)}
				</HStack>
				<HStack spacing={2} flexShrink={0}>
					<Text fontSize="sm" fontWeight={700} color="gray.800" className="tabular-nums">
						{formatCurrencyDisplay(order.totalAmount)}
					</Text>
					<Text
						as="span"
						fontSize="xs"
						fontWeight={600}
						color={pay.scheme === 'green' ? 'green.600' : pay.scheme === 'orange' ? 'orange.600' : 'gray.400'}
					>
						{pay.label}
					</Text>
				</HStack>
			</Flex>
		</Box>
	);
};

const HomeMobile: React.FC = () => {
	const navigate = useNavigate();
	const user = useAuthStore((s) => s.user);
	const role = useAuthStore((s) => s.role);
	const hasPermission = useAuthStore((s) => s.hasPermission);

	const [statusFilter, setStatusFilter] = useState<string>('');
	const [orders, setOrders] = useState<OrderDto[]>([]);
	const [counts, setCounts] = useState<Record<string, number>>({});
	const [loading, setLoading] = useState(true);
	const [error, setError] = useState(false);
	const [search, setSearch] = useState('');
	const [profileOpen, setProfileOpen] = useState(false);

	const today = useMemo(() => new Date().toISOString().split('T')[0], []);

	const load = useCallback(async () => {
		setLoading(true);
		setError(false);
		try {
			const [res, statusCounts] = await Promise.all([
				getOrders({ dateFrom: today, dateTo: today, status: statusFilter || undefined, limit: 30 }),
				statusFilter ? Promise.resolve([]) : getCountOrdersTodayByStatus({ dateFrom: today, dateTo: today }),
			]);
			setOrders(res.items ?? []);
			if (!statusFilter && statusCounts.length) {
				setCounts(Object.fromEntries(statusCounts.map((c) => [c.status, c.count])));
			}
		} catch {
			setError(true);
		} finally {
			setLoading(false);
		}
	}, [statusFilter, today]);

	useEffect(() => {
		void load();
	}, [load]);

	const totalCount = useMemo(
		() => Object.values(counts).reduce((sum, n) => sum + n, 0),
		[counts]
	);

	const quickActions = useMemo(
		() =>
			[
				{ label: 'Tiếp nhận', icon: FiZap, color: 'blue', path: '/app/sales', permission: Permissions.Orders_Create },
				{ label: 'Đơn hôm nay', icon: FiCalendar, color: 'orange', path: '/app/orders', permission: Permissions.Orders_View },
				{ label: 'Khách hàng', icon: FiUser, color: 'green', path: '/app/customers', permission: Permissions.Partners_View },
				{ label: 'Sổ quỹ', icon: FiDollarSign, color: 'purple', path: '/app/finance', permission: Permissions.Finance_View },
			].filter((a) => !a.permission || role === 'SuperAdmin' || role === 'UserRoot' || hasPermission(a.permission)),
		[role, hasPermission]
	);

	const { pathname } = useLocation();
	const bottomNav = [
		{ label: 'Trang chủ', icon: FiHome, path: '/app/home' },
		{ label: 'Đơn hàng', icon: FiShoppingBag, path: '/app/orders' },
		{ label: 'Báo cáo', icon: FiBarChart2, path: '/app/reports' },
	];

	const handleSearch = () => {
		if (search.trim()) navigate(`/app/orders?search=${encodeURIComponent(search.trim())}`);
	};

	return (
		<Box w="100%" pb={{ base: 'calc(76px + env(safe-area-inset-bottom))', md: 8 }}>
			<Flex maxW={{ base: '100%', md: '760px' }} mx="auto" direction="column" gap={4}>
				{/* Cửa hàng */}
				<HStack spacing={1.5} px={1} color="gray.600">
					<Icon as={FiMapPin} boxSize={4} color="gray.400" />
					<Text fontSize="sm" fontWeight={600} noOfLines={1}>
						{user?.companyName || 'Cửa hàng'}
					</Text>
				</HStack>

				{/* Hero chào mừng */}
				<Box
					position="relative"
					overflow="hidden"
					bgGradient="linear(120deg, blue.50, blue.100)"
					borderRadius="2xl"
					px={{ base: 5, md: 8 }}
					py={{ base: 5, md: 7 }}
				>
					<Icon
						as={GiWashingMachine}
						position="absolute"
						right={4}
						top="50%"
						transform="translateY(-50%)"
						boxSize={{ base: 64, md: 88 }}
						color="blue.200"
						opacity={0.55}
						aria-hidden
					/>
					<Text fontSize="sm" color="blue.700">
						Xin chào,
					</Text>
					<Text fontSize={{ base: 'xl', md: '2xl' }} fontWeight={700} color="blue.900" noOfLines={1}>
						{user?.userName || 'bạn'} 👋
					</Text>
				</Box>

				{/* Tìm kiếm — đè lên mép dưới hero */}
				<Box px={{ base: 4, md: 8 }} mt={-7} position="relative" zIndex={1}>
					<InputGroup
						bg="white"
						borderRadius="full"
						boxShadow="md"
						border="1px solid"
						borderColor="gray.200"
						as="form"
						onSubmit={(e: React.FormEvent) => {
							e.preventDefault();
							handleSearch();
						}}
					>
						<InputLeftElement pointerEvents="none" h="full">
							<Icon as={FiSearch} color="gray.400" />
						</InputLeftElement>
						<Input
							h={12}
							borderRadius="full"
							placeholder="Tìm kiếm đơn hàng, khách hàng..."
							fontSize="sm"
							value={search}
							onChange={(e) => setSearch(e.target.value)}
							_focus={{ boxShadow: 'none', borderColor: 'blue.400' }}
						/>
					</InputGroup>
				</Box>

				{/* Lối tắt */}
				<Grid templateColumns={`repeat(${quickActions.length}, 1fr)`} gap={2} px={1}>
					{quickActions.map((a) => (
						<Box
							key={a.label}
							as="button"
							bg="white"
							borderRadius="xl"
							border="1px solid"
							borderColor="gray.100"
							py={3}
							boxShadow="sm"
							onClick={() => navigate(a.path)}
							_hover={{ borderColor: 'gray.300', boxShadow: 'md' }}
							_focus={{ boxShadow: 'outline' }}
						>
							<VStack spacing={1.5}>
								<Flex
									align="center"
									justify="center"
									w={10}
									h={10}
									borderRadius="full"
									bg={`${a.color}.50`}
									color={`${a.color}.600`}
								>
									<Icon as={a.icon} boxSize={5} />
								</Flex>
								<Text fontSize="xs" fontWeight={600} color="gray.700" whiteSpace="nowrap">
									{a.label}
								</Text>
							</VStack>
						</Box>
					))}
				</Grid>

				{/* Đơn hôm nay */}
				<Flex justify="space-between" align="center" px={1} mt={2}>
					<HStack spacing={2}>
						<Text fontSize="md" fontWeight={700} color="gray.800">
							Đơn hôm nay
						</Text>
						<Text fontSize="sm" color="gray.400" className="tabular-nums">
							{totalCount > 0 ? `(${totalCount})` : ''}
						</Text>
					</HStack>
					<IconButton
						aria-label="Tạo đơn hàng"
						icon={<FiPlus />}
						size="sm"
						borderRadius="full"
						colorScheme="blue"
						onClick={() => navigate('/app/sales')}
					/>
				</Flex>

				{/* Chip lọc theo trạng thái */}
				<Flex
					px={1}
					gap={2}
					overflowX="auto"
					css={{
						scrollbarWidth: 'none',
						'&::-webkit-scrollbar': { display: 'none' },
					}}
					sx={{ '& > *': { flexShrink: 0 } }}
				>
					{STATUS_CHIPS.map((chip) => {
						const selected = statusFilter === chip.key;
						const count = chip.key ? (counts[chip.key] ?? 0) : totalCount;
						return (
							<Box
								key={chip.key || 'all'}
								as="button"
								px={3}
								py={1.5}
								borderRadius="full"
								fontSize="xs"
								fontWeight={selected ? 600 : 500}
								bg={selected ? 'blue.600' : 'gray.100'}
								color={selected ? 'white' : 'gray.600'}
								onClick={() => setStatusFilter(chip.key)}
								_focus={{ boxShadow: 'outline' }}
								whiteSpace="nowrap"
							>
								{chip.label}
								{count > 0 && (chip.key || selected) ? ` (${count})` : ''}
							</Box>
						);
					})}
				</Flex>

				{/* Danh sách đơn */}
				{error ? (
					<Alert status="error" borderRadius="lg">
						<AlertIcon as={FiAlertCircle} />
						<AlertDescription flex="1" fontSize="sm">
							Không tải được danh sách đơn.
						</AlertDescription>
						<Button size="xs" variant="ghost" colorScheme="blue" leftIcon={<FiRefreshCw />} onClick={() => void load()}>
							Thử lại
						</Button>
					</Alert>
				) : loading && orders.length === 0 ? (
					<PageLoader label="Đang tải đơn hôm nay…" minH="40vh" />
				) : orders.length === 0 ? (
					<EmptyState
						icon={<FiInbox />}
						title="Chưa có đơn nào"
						description={statusFilter ? 'Không có đơn ở trạng thái này hôm nay.' : 'Hôm nay chưa nhận đơn nào. Bấm “+” để tiếp nhận đồ của khách.'}
						action={
							<Button colorScheme="blue" leftIcon={<FiPlus />} size="sm" onClick={() => navigate('/app/sales')}>
								Tiếp nhận
							</Button>
						}
					/>
				) : (
					<VStack align="stretch" spacing={2.5} px={1}>
						{orders.map((o) => (
							<OrderCard key={o.id} order={o} />
						))}
					</VStack>
				)}
			</Flex>

			{/* Thanh điều hướng dưới — chỉ mobile/tablet (desktop có sidebar) */}
			<Flex
				display={{ base: 'flex', md: 'none' }}
				position="fixed"
				bottom={0}
				left={0}
				right={0}
				zIndex={30}
				bg="white"
				borderTop="1px solid"
				borderColor="gray.200"
				px={2}
				pt={1.5}
				pb="calc(6px + env(safe-area-inset-bottom))"
				justify="space-around"
			>
				{bottomNav.map((item) => {
					const active = pathname === item.path || pathname.startsWith(`${item.path}/`);
					return (
						<Box
							key={item.path}
							as="button"
							display="flex"
							flexDirection="column"
							alignItems="center"
							gap={0.5}
							py={1}
							px={4}
							color={active ? 'blue.600' : 'gray.500'}
							onClick={() => navigate(item.path)}
						>
							<Icon as={item.icon} boxSize={5} />
							<Text fontSize="xs" fontWeight={active ? 600 : 400}>
								{item.label}
							</Text>
						</Box>
					);
				})}
				<Box
					as="button"
					display="flex"
					flexDirection="column"
					alignItems="center"
					gap={0.5}
					py={1}
					px={4}
					color="gray.500"
					onClick={() => setProfileOpen(true)}
				>
					<Icon as={FiUser} boxSize={5} />
					<Text fontSize="xs" fontWeight={400}>
						Cá nhân
					</Text>
				</Box>
			</Flex>

			<ProfileModal isOpen={profileOpen} onClose={() => setProfileOpen(false)} userRoleLabel={(role && ROLE_LABELS[role]) || role || 'Người dùng'} />
		</Box>
	);
};

export default HomeMobile;
