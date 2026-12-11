import React, { useEffect, useState } from 'react';
import {
	Box,
	Button,
	Card,
	CardBody,
	Flex,
	Icon,
	Spinner,
	Text,
	Badge,
	VStack,
	HStack,
	Avatar,
	SimpleGrid,
	StackDivider,
	Table,
	TableContainer,
	Tbody,
	Td,
	Th,
	Thead,
	Tr,
	Tabs,
	TabList,
	TabPanels,
	Tab,
	TabPanel,
	IconButton,
} from '@chakra-ui/react';
import { useNavigate, useParams } from 'react-router-dom';
import { getCustomerById } from '../../api/customers';
import type { CustomerDto } from '../../api/customers';
import { getOrders } from '../../api/orders';
import type { OrderDto } from '../../api/orders';
import Breadcrumb from '../../components/Breadcrumb';
import PageHeader from '../../components/ui/PageHeader';
import StatCard from '../../components/ui/StatCard';
import EmptyState from '../../components/ui/EmptyState';
import { FiAlertCircle, FiArrowLeft, FiCalendar, FiChevronRight, FiEdit2, FiGift, FiMapPin, FiPhone, FiPlus, FiSearch, FiShoppingBag, FiTrendingUp, FiUser } from 'react-icons/fi';
import { getOrderStatusLabel, getOrderStatusColor } from '../../constants/orderStatus';
import { DebtTab, LoyaltyTab } from './CustomerFinanceTabs';
import useIsMobile from '../../hooks/useIsMobile';

const formatCurrency = (amount: number) =>
	new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(amount);

const fullAddressOf = (customer: CustomerDto) =>
	[customer.address, customer.wardName, customer.districtName, customer.cityName].filter(Boolean).join(', ');

/** Tuổi từ dateOfBirth, null nếu chưa có ngày sinh. */
const ageOf = (customer: CustomerDto) => {
	if (!customer.dateOfBirth) return null;
	const dob = new Date(customer.dateOfBirth);
	if (isNaN(dob.getTime())) return null;
	return Math.floor((Date.now() - dob.getTime()) / 31_557_600_000);
};

// ==== Layout mobile (tham khảo UI CRM: header dính + tabs + card hồ sơ + thống kê + chips + info) ====
const MobileInfoRow: React.FC<{ label: string; value?: React.ReactNode }> = ({ label, value }) => (
	<Flex justify="space-between" align="flex-start" gap={3} py={2} borderBottom="1px solid" borderColor="gray.100" _last={{ borderBottom: 'none' }}>
		<Text fontSize="sm" color="gray.500" flexShrink={0}>
			{label}
		</Text>
		<Text fontSize="sm" color="gray.800" fontWeight={500} textAlign="right">
			{value ?? '—'}
		</Text>
	</Flex>
);

const MobileLinkRow: React.FC<{ icon: React.ReactNode; label: string; onClick: () => void }> = ({ icon, label, onClick }) => (
	<Box
		as="button"
		w="full"
		display="flex"
		alignItems="center"
		gap={3}
		py={3}
		textAlign="left"
		onClick={onClick}
		_focus={{ boxShadow: 'none', outline: 'none' }}
	>
		<Flex align="center" justify="center" w={8} h={8} borderRadius="md" bg="blue.50" color="blue.600" flexShrink={0}>
			{icon}
		</Flex>
		<Text fontSize="sm" fontWeight={500} color="gray.800" flex="1">
			{label}
		</Text>
		<Icon as={FiChevronRight} color="gray.300" />
	</Box>
);

const CustomerDetailMobile: React.FC<{
	customer: CustomerDto;
	orders: OrderDto[];
	loadingOrders: boolean;
}> = ({ customer, orders, loadingOrders }) => {
	const navigate = useNavigate();
	const [tab, setTab] = useState(0);

	const totalRevenue = orders.reduce((sum, o) => sum + (o.totalAmount ?? 0), 0);
	const totalDebt = orders.reduce((sum, o) => sum + (o.remainingAmount ?? 0), 0);
	const age = ageOf(customer);
	const shortAddress = customer.wardName || customer.districtName || customer.cityName || '';

	return (
		<Box minH="100vh" bg="gray.50">
			<Tabs index={tab} onChange={setTab} colorScheme="blue" isLazy lazyBehavior="keepMounted">
				{/* Header dính: quay lại + tên + sửa, kèm tab — TabList phải nằm trong <Tabs> (context) */}
				<Box position="sticky" top={0} zIndex={20} bg="white" borderBottom="1px solid" borderColor="gray.200">
					<Flex align="center" gap={1} px={2} py={2}>
						<IconButton
							aria-label="Quay lại danh sách khách hàng"
							icon={<FiArrowLeft />}
							size="sm"
							variant="ghost"
							onClick={() => navigate('/app/customers')}
							_focus={{ boxShadow: 'none', outline: 'none' }}
						/>
						<Text flex="1" minW={0} fontWeight={600} fontSize="sm" color="gray.900" noOfLines={1}>
							[{customer.ref}] {customer.displayName || customer.name}
						</Text>
						<IconButton
							aria-label="Chỉnh sửa khách hàng"
							icon={<FiEdit2 />}
							size="sm"
							variant="ghost"
							color="blue.600"
							onClick={() => navigate(`/app/customers/${customer.id}/edit`)}
							_focus={{ boxShadow: 'none', outline: 'none' }}
						/>
					</Flex>
					<TabList borderBottom="0" px={1} mb={0} overflowX="auto">
						<Tab fontSize="sm">Hồ sơ</Tab>
						<Tab fontSize="sm">Đơn hàng</Tab>
						<Tab fontSize="sm">Công nợ</Tab>
						<Tab fontSize="sm">Ưu đãi</Tab>
					</TabList>
				</Box>

				<TabPanels>
					{/* ===== Tab Hồ sơ ===== */}
					<TabPanel px={3} py={4}>
						{/* Card hồ sơ */}
						<Box bg="white" borderRadius="lg" border="1px solid" borderColor="gray.100" p={4} boxShadow="sm">
							<Flex gap={3} align="flex-start">
								<Avatar size="lg" name={customer.name} bg="blue.500" flexShrink={0} />
								<Box minW={0} flex="1">
									<Text fontWeight={700} fontSize="md" color="gray.900" noOfLines={2}>
										{customer.displayName || customer.name}
									</Text>
									<Badge
										ml={0}
										mt={1}
										px={2}
										py={0.5}
										borderRadius="full"
										bg={customer.active ? 'green.50' : 'red.50'}
										color={customer.active ? 'green.600' : 'red.600'}
										fontSize="xs"
									>
										{customer.ref}
									</Badge>
									<Flex wrap="wrap" columnGap={3} rowGap={1} mt={2} align="center" fontSize="xs" color="gray.500">
										{shortAddress && (
											<HStack spacing={1}>
												<FiMapPin size={12} />
												<Text noOfLines={1}>{shortAddress}</Text>
											</HStack>
										)}
										<Box as="a" href={`tel:${customer.phone}`} color="blue.600" fontWeight={600}>
											<HStack spacing={1}>
												<FiPhone size={12} />
												<Text>{customer.phone}</Text>
											</HStack>
										</Box>
										{age !== null && (
											<HStack spacing={1}>
												<FiCalendar size={12} />
												<Text>{age} tuổi</Text>
											</HStack>
										)}
									</Flex>
								</Box>
							</Flex>
						</Box>

						{/* Thống kê */}
						<SimpleGrid columns={3} spacing={2} mt={3}>
							{[
								{ label: 'Đơn hàng', value: String(orders.length), color: 'gray.800' },
								{ label: 'Chi tiêu', value: formatCurrency(totalRevenue), color: 'gray.800' },
								{ label: 'Công nợ', value: formatCurrency(totalDebt), color: totalDebt > 0 ? 'red.600' : 'gray.800' },
							].map((s) => (
								<Box key={s.label} bg="white" border="1px solid" borderColor="gray.100" borderRadius="md" py={2.5} px={1} textAlign="center">
									<Text fontSize="xs" color="gray.400" noOfLines={1}>
										{s.label}
									</Text>
									<Text fontSize="sm" fontWeight={700} color={s.color} className="tabular-nums" noOfLines={1}>
										{s.value}
									</Text>
								</Box>
							))}
						</SimpleGrid>

						{/* Chips thao tác nhanh */}
						<Flex gap={2} mt={3}>
							<Box
								as="button"
								flex="1"
								display="flex"
								alignItems="center"
								justifyContent="center"
								gap={1.5}
								py={2}
								bg="white"
								border="1px solid"
								borderColor="gray.200"
								borderRadius="full"
								fontSize="xs"
								fontWeight={500}
								color="gray.700"
								onClick={() => navigate(`/app/orders/new?customerId=${customer.id}`)}
								_focus={{ boxShadow: 'none', outline: 'none' }}
							>
								<FiPlus size={14} color="blue.600" />
								Tạo đơn
							</Box>
							<Box
								flex="1"
								display="flex"
								alignItems="center"
								justifyContent="center"
								gap={1.5}
								py={2}
								bg="white"
								border="1px solid"
								borderColor="gray.200"
								borderRadius="full"
								fontSize="xs"
								fontWeight={500}
								color="gray.700"
								as="a"
								href={`tel:${customer.phone}`}
								_focus={{ boxShadow: 'none', outline: 'none' }}
							>
								<FiPhone size={14} color="green.600" />
								Gọi điện
							</Box>
							<Box
								as="button"
								flex="1"
								display="flex"
								alignItems="center"
								justifyContent="center"
								gap={1.5}
								py={2}
								bg="white"
								border="1px solid"
								borderColor="gray.200"
								borderRadius="full"
								fontSize="xs"
								fontWeight={500}
								color="gray.700"
								onClick={() => setTab(1)}
								_focus={{ boxShadow: 'none', outline: 'none' }}
							>
								<FiShoppingBag size={14} color="orange.500" />
								Đơn hàng
							</Box>
						</Flex>

						{/* Thông tin liên lạc */}
						<Box bg="white" borderRadius="lg" border="1px solid" borderColor="gray.100" p={4} mt={3} boxShadow="sm">
							<HStack spacing={2} mb={1}>
								<FiUser size={16} color="blue.600" />
								<Text fontWeight={600} fontSize="sm" color="gray.800">
									Thông tin liên lạc
								</Text>
							</HStack>
							<MobileInfoRow
								label="Điện thoại"
								value={
									<Box as="a" href={`tel:${customer.phone}`} color="blue.600" fontWeight={600}>
										{customer.phone}
									</Box>
								}
							/>
							<MobileInfoRow
								label="Địa chỉ"
								value={
									fullAddressOf(customer) ? (
										<Box
											as="a"
											href={customer.address ? `https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(fullAddressOf(customer))}` : undefined}
											target="_blank"
											rel="noopener noreferrer"
											color={customer.address ? 'blue.600' : undefined}
										>
											{fullAddressOf(customer) || '—'}
										</Box>
									) : (
										'—'
									)
								}
							/>
							{customer.dateOfBirth && (
								<MobileInfoRow label="Ngày sinh" value={new Date(customer.dateOfBirth).toLocaleDateString('vi-VN')} />
							)}
							<MobileInfoRow
								label="Trạng thái"
								value={
									<Text as="span" color={customer.active ? 'green.600' : 'red.600'} fontWeight={600}>
										{customer.active ? 'Hoạt động' : 'Không hoạt động'}
									</Text>
								}
							/>
						</Box>

						{/* Link nhanh các mục khác */}
						<Box bg="white" borderRadius="lg" border="1px solid" borderColor="gray.100" p={4} mt={3} boxShadow="sm">
							<VStack align="stretch" spacing={0} divider={<StackDivider borderColor="gray.100" />}>
								<MobileLinkRow icon={<FiShoppingBag size={16} />} label="Lịch sử đơn hàng" onClick={() => setTab(1)} />
								<MobileLinkRow icon={<FiAlertCircle size={16} />} label="Công nợ" onClick={() => setTab(2)} />
								<MobileLinkRow icon={<FiGift size={16} />} label="Ưu đãi & tích lũy" onClick={() => setTab(3)} />
							</VStack>
						</Box>
					</TabPanel>

					{/* ===== Tab Đơn hàng — card gọn thay table ===== */}
					<TabPanel px={3} py={4}>
						<Button
							leftIcon={<FiPlus />}
							colorScheme="blue"
							size="sm"
							w="full"
							mb={3}
							onClick={() => navigate(`/app/orders/new?customerId=${customer.id}`)}
						>
							Tạo đơn hàng
						</Button>
						{loadingOrders ? (
							<Flex justify="center" py={10}>
								<Spinner />
							</Flex>
						) : orders.length === 0 ? (
							<EmptyState icon={<FiShoppingBag />} title="Chưa có đơn hàng nào" description="Đơn hàng của khách sẽ hiện tại đây." />
						) : (
							<VStack align="stretch" spacing={2}>
								{orders.map((o) => (
									<Box
										key={o.id}
										as="button"
										textAlign="left"
										bg="white"
										borderRadius="lg"
										border="1px solid"
										borderColor="gray.100"
										p={3}
										boxShadow="sm"
										onClick={() => navigate(`/app/orders/${o.id}`)}
										_focus={{ boxShadow: 'outline' }}
									>
										<Flex justify="space-between" align="center" mb={1}>
											<Text fontWeight={600} fontSize="sm" color="blue.600">
												{o.code}
											</Text>
											<Text fontSize="xs" color="gray.400">
												{new Date(o.dateCreated).toLocaleDateString('vi-VN')}
											</Text>
										</Flex>
										<Flex justify="space-between" align="center">
											<HStack spacing={2}>
												<Badge colorScheme={getOrderStatusColor(o.status)} fontSize="xs">
													{getOrderStatusLabel(o.status)}
												</Badge>
												{o.remainingAmount > 0 && (
													<Text fontSize="xs" color="red.500" fontWeight={600}>
														Còn nợ {formatCurrency(o.remainingAmount)}
													</Text>
												)}
											</HStack>
											<Text fontSize="sm" fontWeight={700} className="tabular-nums">
												{formatCurrency(o.totalAmount)}
											</Text>
										</Flex>
									</Box>
								))}
							</VStack>
						)}
					</TabPanel>

					{/* ===== Tab Công nợ / Ưu đãi — tái sử dụng component desktop ===== */}
					<TabPanel px={3} py={4}>
						<DebtTab partnerId={customer.id} />
					</TabPanel>
					<TabPanel px={3} py={4}>
						<LoyaltyTab partnerId={customer.id} />
					</TabPanel>
				</TabPanels>
			</Tabs>
		</Box>
	);
};

const CustomerDetail: React.FC = () => {
	const params = useParams<{ id: string }>();
	const id = params.id!;
	const [customer, setCustomer] = useState<CustomerDto | null>(null);
	const [orders, setOrders] = useState<OrderDto[]>([]);
	const [loading, setLoading] = useState(true);
	const [loadingOrders, setLoadingOrders] = useState(false);
	const navigate = useNavigate();
	// Layout mobile render độc lập theo UI tham khảo; desktop giữ nguyên.
	const isMobile = useIsMobile();

	useEffect(() => {
		const loadCustomer = async () => {
			setLoading(true);
			try {
				const data = await getCustomerById(id);
				setCustomer(data);
			} catch (err: any) {
				// Toast error đã được xử lý tự động bởi http wrapper
				navigate('/customers');
			} finally {
				setLoading(false);
			}
		};

		void loadCustomer();
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [id]);

	useEffect(() => {
		const loadOrders = async () => {
			if (!id) return;
			
			setLoadingOrders(true);
			try {
				const result = await getOrders({
					partnerId: id,
					limit: 1000, // Lấy tất cả đơn hàng của khách hàng
					offset: 0,
				});
				setOrders(result.items ?? []);
			} catch (err: any) {
				// Toast error đã được xử lý tự động bởi http wrapper
			} finally {
				setLoadingOrders(false);
			}
		};

		void loadOrders();
	}, [id]);

	if (loading) {
		return (
			<Box className="flex flex-col h-full w-full">
				<Flex justify="center" align="center" className="h-full">
					<Spinner size="xl" />
				</Flex>
			</Box>
		);
	}

	if (!customer) {
		// Response rỗng/không tải được: giữ khung trang thay vì màn hình trắng.
		return (
			<Box w="100%">
				<PageHeader title="Khách hàng" />
				<Card>
					<CardBody>
						<EmptyState
							icon={<FiAlertCircle />}
							title="Không tìm thấy khách hàng"
							description="Khách hàng không tồn tại hoặc chưa tải được dữ liệu."
							action={<Button onClick={() => navigate('/app/customers')}>Về danh sách</Button>}
						/>
					</CardBody>
				</Card>
			</Box>
		);
	}

	const breadcrumbItems = [
		{ label: 'Khách hàng', to: '/customers' },
		{ label: customer.displayName || `[${customer.ref}] ${customer.name}`, to: undefined },
	];

	// Tính toán thống kê từ dữ liệu đơn hàng thực tế
	const totalOrders = orders.length;
	// Guard null: response thiếu field không được tạo ra NaN trên UI.
	const totalRevenue = orders.reduce((sum, order) => sum + (order.totalAmount ?? 0), 0);
	const totalDebt = orders.reduce((sum, order) => sum + (order.remainingAmount ?? 0), 0);

	// ==== Mobile: layout riêng theo UI tham khảo (CRM) — render độc lập với desktop ====
	if (isMobile) {
		return <CustomerDetailMobile customer={customer} orders={orders} loadingOrders={loadingOrders} />;
	}

	return (
		<Box className="flex flex-col h-full w-full bg-gray-50">
			{/* Header với Breadcrumb */}
			<PageHeader
				breadcrumb={<Breadcrumb items={breadcrumbItems} />}
				title={customer.displayName || `[${customer.ref}] ${customer.name}`}
				description={`Khách hàng · ${customer.phone}`}
				actions={
					<Button
						leftIcon={<FiEdit2 />}
						colorScheme="blue"
						variant="outline"
						onClick={() => navigate(`/app/customers/${id}/edit`)}
					>
						Chỉnh sửa
					</Button>
				}
			/>

			{/* Main Content - 2 Columns */}
			<Flex flex="1" direction={{ base: 'column', xl: 'row' }} gap={4} overflow={{ base: 'visible', xl: 'hidden' }}>
				{/* Left Column - Main Info */}
				<Box flex="1" minW={0} overflowY="auto" className="space-y-4">
					{/* Customer Profile Card */}
					<Card>
						<CardBody>
							<Flex gap={4}>
								<Avatar size="xl" name={customer.name} bg="blue.500" />
								<VStack align="start" spacing={2} flex="1">
									<HStack>
										<Text fontWeight="bold" fontSize="lg">
											{customer.displayName || `[${customer.ref}] ${customer.name}`}
										</Text>
										<Badge colorScheme={customer.active ? 'green' : 'red'} fontSize="xs">
											{customer.active ? 'Hoạt động' : 'Không hoạt động'}
										</Badge>
									</HStack>
									<Text color="gray.600" fontSize="sm">
										📞 {customer.phone}
									</Text>
									{(() => {
										const fullAddress = [customer.address, customer.wardName, customer.districtName, customer.cityName]
											.filter(Boolean)
											.join(', ');
										return (
											<HStack spacing={2} align="center">
												<Text color="gray.600" fontSize="sm">
													📍 {fullAddress}
												</Text>
												{/* Chỉ khách có địa chỉ lưu mới có nút — mở Google Maps với địa chỉ dán sẵn vào ô search */}
												{customer.address && (
													<IconButton
														as="a"
														href={`https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(fullAddress)}`}
														target="_blank"
														rel="noopener noreferrer"
														aria-label="Mở địa chỉ trong Google Maps"
														title="Mở trong Google Maps"
														icon={<FiMapPin />}
														size="xs"
														variant="ghost"
														color="blue.600"
														_hover={{ bg: 'blue.50' }}
														flexShrink={0}
														_focus={{ boxShadow: 'none', outline: 'none' }}
													/>
												)}
											</HStack>
										);
									})()}
								</VStack>
							</Flex>
						</CardBody>
					</Card>

					{/* Financial Summary Cards */}
					<SimpleGrid columns={{ base: 2, md: 4 }} spacing={4}>
						<StatCard label="Tổng đơn hàng" value={totalOrders} icon={FiShoppingBag} color="blue.600" bg="blue.50" />
						<StatCard
							label="Doanh thu"
							value={formatCurrency(totalRevenue)}
							icon={FiTrendingUp}
							color="green.600"
							bg="green.50"
						/>
						<StatCard
							label="Công nợ"
							value={formatCurrency(totalDebt)}
							icon={FiAlertCircle}
							color={totalDebt > 0 ? 'red.600' : 'gray.500'}
							bg={totalDebt > 0 ? 'red.50' : 'gray.50'}
						/>
					</SimpleGrid>

					{/* Order History Table */}
					<Card>
						<CardBody>
							<Tabs isLazy lazyBehavior="keepMounted">
								<Flex justify="space-between" align="center" mb={4} gap={2} flexWrap="wrap">
									<TabList>
										<Tab>Lịch sử đơn hàng</Tab>
										<Tab>Công nợ</Tab>
										<Tab>Ưu đãi &amp; tích lũy</Tab>
									</TabList>
									<Button
										leftIcon={<FiPlus />}
										colorScheme="blue"
										size="sm"
										onClick={() => navigate(`/orders/new?customerId=${id}`)}
										_focus={{ boxShadow: 'none', outline: 'none' }}
									>
										Thêm đơn hàng
									</Button>
								</Flex>
								<TabPanels>
									<TabPanel px={0}>
										{loadingOrders ? (
											<Flex justify="center" align="center" py={8}>
												<Spinner />
											</Flex>
										) : orders.length === 0 ? (
											<Box textAlign="center" py={8} color="gray.500">
												<Text>Chưa có đơn hàng nào</Text>
											</Box>
										) : (
											<TableContainer>
												<Table size="sm" minW="max-content">
													<Thead>
														<Tr>
															<Th>Ngày</Th>
															<Th>Mã đơn</Th>
															<Th>Số dịch vụ</Th>
															<Th>Tổng tiền</Th>
															<Th>Đã thanh toán</Th>
															<Th>Còn lại</Th>
															<Th>Trạng thái</Th>
															<Th>Hành động</Th>
														</Tr>
													</Thead>
													<Tbody>
														{orders.map((order) => (
															<Tr key={order.id}>
																<Td>{new Date(order.dateCreated).toLocaleDateString('vi-VN', {
																	year: 'numeric',
																	month: '2-digit',
																	day: '2-digit',
																})}</Td>
																<Td>
																	<Button
																		variant="link"
																		colorScheme="blue"
																		onClick={() => navigate(`/orders/${order.id}`)}
																		_focus={{ boxShadow: 'none', outline: 'none' }}
																		fontWeight="semibold"
																	>
																		{order.code}
																	</Button>
																</Td>
																<Td>{order.orderItemCount ?? order.orderItems?.length ?? 0}</Td>
																<Td fontWeight="semibold">{formatCurrency(order.totalAmount)}</Td>
																<Td color="green.600">{formatCurrency(order.paidAmount)}</Td>
																<Td color={order.remainingAmount > 0 ? 'red.500' : 'green.500'} fontWeight="semibold">
																	{formatCurrency(order.remainingAmount)}
																</Td>
																<Td>
																	<Badge colorScheme={getOrderStatusColor(order.status)}>
																		{getOrderStatusLabel(order.status)}
																	</Badge>
																</Td>
																<Td>
																	<Button
																		size="sm"
																		variant="ghost"
																		colorScheme="blue"
																		onClick={() => navigate(`/orders/${order.id}`)}
																		_focus={{ boxShadow: 'none', outline: 'none' }}
																	>
																		Xem
																	</Button>
																</Td>
															</Tr>
														))}
													</Tbody>
												</Table>
											</TableContainer>
										)}
									</TabPanel>
										<TabPanel px={0}>
											<DebtTab partnerId={id} />
										</TabPanel>
										<TabPanel px={0}>
											<LoyaltyTab partnerId={id} />
										</TabPanel>
								</TabPanels>
							</Tabs>
						</CardBody>
					</Card>
				</Box>

				{/* Right Column - Activity Timeline */}
				<Box w={{ base: '100%', xl: '350px' }} flexShrink={0} overflowY={{ base: 'visible', xl: 'auto' }}>
					<Card>
						<CardBody>
							<Tabs>
								<Flex justify="space-between" align="center" mb={4} gap={2} flexWrap="wrap">
									<TabList>
										<Tab>Lịch sử</Tab>
										<Tab>Ghi chú</Tab>
									</TabList>
									<IconButton
										aria-label="Lọc"
										icon={<FiSearch />}
										size="sm"
										variant="ghost"
										_focus={{ boxShadow: 'none', outline: 'none' }}
									/>
								</Flex>
								<TabPanels>
									<TabPanel px={0}>
										<VStack align="stretch" spacing={4}>
											{/* Timeline items sẽ được thêm vào đây */}
											<Box textAlign="center" py={8} color="gray.500">
												<Text fontSize="sm">Chưa có hoạt động nào</Text>
											</Box>
										</VStack>
									</TabPanel>
									<TabPanel px={0}>
										{customer.notes ? (
											<Box>
												<Text color="gray.700" whiteSpace="pre-wrap" fontSize="sm">
													{customer.notes}
												</Text>
											</Box>
										) : (
											<Box textAlign="center" py={8} color="gray.500">
												<Text fontSize="sm">Chưa có ghi chú</Text>
											</Box>
										)}
									</TabPanel>
								</TabPanels>
							</Tabs>
						</CardBody>
					</Card>
				</Box>
			</Flex>
		</Box>
	);
};

export default CustomerDetail;
