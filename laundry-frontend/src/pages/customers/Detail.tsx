import React, { useEffect, useState } from 'react';
import {
	Box,
	Button,
	Card,
	CardBody,
	Flex,
	Spinner,
	Text,
	Badge,
	VStack,
	HStack,
	Avatar,
	SimpleGrid,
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
import { FiAlertCircle, FiEdit2, FiMapPin, FiPlus, FiSearch, FiShoppingBag, FiTrendingUp } from 'react-icons/fi';
import { getOrderStatusLabel, getOrderStatusColor } from '../../constants/orderStatus';
import { DebtTab, LoyaltyTab } from './CustomerFinanceTabs';

const CustomerDetail: React.FC = () => {
	const params = useParams<{ id: string }>();
	const id = params.id!;
	const [customer, setCustomer] = useState<CustomerDto | null>(null);
	const [orders, setOrders] = useState<OrderDto[]>([]);
	const [loading, setLoading] = useState(true);
	const [loadingOrders, setLoadingOrders] = useState(false);
	const navigate = useNavigate();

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

	const formatCurrency = (amount: number) => {
		return new Intl.NumberFormat('vi-VN', {
			style: 'currency',
			currency: 'VND',
		}).format(amount);
	};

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
