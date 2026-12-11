import {
	Alert,
	AlertDescription,
	AlertIcon,
	Badge,
	Box,
	Button,
	Checkbox,
	Divider,
	Drawer,
	DrawerBody,
	DrawerCloseButton,
	DrawerContent,
	DrawerFooter,
	DrawerHeader,
	DrawerOverlay,
	Flex,
	FormControl,
	FormLabel,
	HStack,
	IconButton,
	Input,
	Modal,
	ModalBody,
	ModalContent,
	ModalHeader,
	ModalOverlay,
	SimpleGrid,
	Spinner,
	Stack,
	Text,
	Textarea,
	VStack,
	useBreakpointValue,
	useDisclosure,
} from '@chakra-ui/react';
import React, { useEffect, useMemo, useState } from 'react';
import {
	FiCheckCircle,
	FiEdit3,
	FiGrid,
	FiMoreHorizontal,
	FiPackage,
	FiPlus,
	FiShoppingCart,
	FiStar,
	FiTag,
	FiTrash2,
	FiUser,
	FiX,
	FiZap,
} from 'react-icons/fi';
import { useNavigate } from 'react-router-dom';
import { getCustomers } from '../../api/customers';
import {
	createOrder,
	getApplicableOffers,
	getOrderById,
	getOrders,
	type ApplicableOfferDto,
	type OrderDto,
} from '../../api/orders';
import { createPayment } from '../../api/payments';
import { getServiceCategories, type ServiceCategoryDto } from '../../api/serviceCategories';
import { getServices, setServicePinned, type ServiceDto } from '../../api/services';
import CustomerCreateModal from '../../components/CustomerCreateModal';
import OrderPrint from '../../components/OrderPrint';
import { ProtectedButton } from '../../components/ProtectedButton';
import SearchInput from '../../components/SearchInput';
import { palette } from '../../constants/colors';
import { Permissions } from '../../constants/permissions';
import { paymentMethodOptions } from '../../constants/paymentMethod';
import { useToast } from '../../hooks/useToast';
import { formatCurrencyDisplay, formatPriceInput, parsePriceInput } from '../../utils/currencyFormat';
import { computePayable, offerKey } from '../../utils/paymentOffers';

/**
 * Bán hàng (POS) — workspace bán nhanh: chọn khách → chọn dịch vụ → tạo đơn → thu tiền.
 * Tái sử dụng 100% API/DTO/logic hiện có (orders, payments, promotions, customers, services).
 * Không đụng vào các trang cũ; logic giá/tối thiểu giữ đúng rule hiện tại:
 * tạo đơn tự do, chặn tiền tối thiểu ở bước thanh toán.
 */

type CartItem = {
	key: string;
	service: ServiceDto;
	quantity: number;
	weightInKg?: number;
	customPrice?: number;
	customTotalPrice?: number;
};

type PickCustomer = {
	id: string;
	name: string;
	displayName?: string;
	phone: string;
	ref: string;
};

type PayResult = {
	orderId: string;
	orderCode: string;
	totalAmount: number;
	paid: number;
	remaining: number;
	method?: string;
	offers: string[];
	delivered: boolean;
};

// ==== Logic giá — giữ đúng rule của trang Tạo đơn hiện tại ====
const getServicePrice = (item: CartItem): number =>
	item.customPrice !== undefined ? item.customPrice : item.service.unitPrice;

const isUnweighed = (item: CartItem): boolean => item.service.isWeightBased && !item.weightInKg;

const getServiceTotal = (item: CartItem): number => {
	if (item.customTotalPrice !== undefined) return item.customTotalPrice;
	const price = getServicePrice(item);
	if (item.service.isWeightBased && item.weightInKg !== undefined && item.weightInKg > 0) {
		return price * item.weightInKg;
	}
	return item.service.isWeightBased ? 0 : price * item.quantity;
};

// Tiền tối thiểu của dòng theo kg (FE check trước khi thu tiền — BE cũng chặn)
const getMinimumCharge = (item: CartItem): number => {
	if (!item.service.isWeightBased) return 0;
	if (item.service.minimumPrice != null) return item.service.minimumPrice;
	return item.service.minimumWeight && item.service.minimumWeight > 0
		? item.service.minimumWeight * getServicePrice(item)
		: 0;
};

const serviceMatchesCategory = (s: ServiceDto, cat: string): boolean => {
	if (cat === 'all') return true;
	if (cat === 'none') return !s.categoryId;
	return s.categoryId === cat;
};

// Tách token 3 chữ số đứng riêng làm 3 số cuối, phần còn lại làm tên (match BE ParseSearchTerm)
const parseQuickCreate = (kw: string): { name: string; phoneLastThreeDigits: string } => {
	const m = kw.match(/(?:^|\s)(\d{3})(?=\s|$)/);
	return {
		name: m ? kw.replace(/\s*\d{3}(?=\s|$)/g, ' ').trim() : kw,
		phoneLastThreeDigits: m?.[1] ?? '',
	};
};

// Gửi thời gian hiện tại theo giờ Việt Nam (UTC+7) — same format Detail.tsx dùng
const paymentDateNow = (): string => {
	const now = new Date();
	const p = (n: number, w = 2) => String(n).padStart(w, '0');
	return `${now.getFullYear()}-${p(now.getMonth() + 1)}-${p(now.getDate())}T${p(now.getHours())}:${p(
		now.getMinutes()
	)}:${p(now.getSeconds())}.${p(now.getMilliseconds(), 3)}+07:00`;
};

const PosPage: React.FC = () => {
	const navigate = useNavigate();
	const toast = useToast();

	// === Services ===
	const [services, setServices] = useState<ServiceDto[]>([]);
	const [categories, setCategories] = useState<ServiceCategoryDto[]>([]);
	const [svcSearch, setSvcSearch] = useState('');
	const [svcCat, setSvcCat] = useState('all');
	const [loadingSvc, setLoadingSvc] = useState(false);

	// === Customer ===
	const [custSearch, setCustSearch] = useState('');
	const [custResults, setCustResults] = useState<PickCustomer[]>([]);
	const [custLoading, setCustLoading] = useState(false);
	const [customer, setCustomer] = useState<PickCustomer | null>(null);
	const [recentCustomers, setRecentCustomers] = useState<PickCustomer[]>([]);
	const [quickCreatePrefill, setQuickCreatePrefill] = useState<{ name?: string; phoneLastThreeDigits?: string }>();
	const [createCustomerOpen, setCreateCustomerOpen] = useState(false);

	// === Cart ===
	const [cart, setCart] = useState<CartItem[]>([]);
	const [notes, setNotes] = useState('');

	// === Checkout flow ===
	const [created, setCreated] = useState<OrderDto | null>(null);
	const [offers, setOffers] = useState<ApplicableOfferDto[]>([]);
	const [offerKeys, setOfferKeys] = useState<string[]>([]);
	const [loadingOffers, setLoadingOffers] = useState(false);
	const [payAmount, setPayAmount] = useState(0);
	const [payMethod, setPayMethod] = useState('Cash');
	const [payNote, setPayNote] = useState('');
	const [markDelivered, setMarkDelivered] = useState(false);
	const [creating, setCreating] = useState(false);
	const [paying, setPaying] = useState(false);
	const [checkoutStage, setCheckoutStage] = useState<'review' | 'pay'>('review');
	const [result, setResult] = useState<PayResult | null>(null);
	const [printType, setPrintType] = useState<'Receive' | 'Delivery'>('Receive');

	// === Drawers ===
	const custDrawer = useDisclosure();
	const cartSheet = useDisclosure();
	const checkout = useDisclosure();
	const printModal = useDisclosure();
	const drawerPlacement = useBreakpointValue({ base: 'bottom' as const, md: 'right' as const }) ?? 'bottom';

	const totalAmount = useMemo(() => cart.reduce((sum, item) => sum + getServiceTotal(item), 0), [cart]);
	const hasUnweighed = useMemo(() => cart.some(isUnweighed), [cart]);

	// Dòng vượt/below tiền tối thiểu (đã cân mới check) — cảnh báo trên dòng, chặn cứng khi thu tiền
	const belowMin = useMemo(
		() =>
			new Set(
				cart
					.filter((i) => !isUnweighed(i) && getMinimumCharge(i) > 0 && getServiceTotal(i) < getMinimumCharge(i))
					.map((i) => i.key)
			),
		[cart]
	);

	const selectedOfferKeys = offerKeys;
	const selectedOffers = offers.filter((o) => selectedOfferKeys.includes(offerKey(o)));
	const payableAfterOffers = created ? computePayable(created.remainingAmount, selectedOffers) : 0;
	const discountAmount = created ? created.remainingAmount - payableAfterOffers : 0;

	// ==== Loaders ====
	useEffect(() => {
		void (async () => {
			try {
				const res = await getServiceCategories();
				setCategories((res.items ?? []).filter((c) => c.active));
			} catch {
				// Toast error đã xử lý tự động bởi http wrapper
			}
		})();
	}, []);

	useEffect(() => {
		void (async () => {
			setLoadingSvc(true);
			try {
				const res = await getServices({ limit: 1000, offset: 0, search: svcSearch || undefined });
				setServices((res.items ?? []).filter((s) => s.active));
			} catch {
				// Toast error đã xử lý tự động
			} finally {
				setLoadingSvc(false);
			}
		})();
	}, [svcSearch]);

	// Khách gần đây: đơn mới nhất của cửa hàng + khách mới, không API mới
	const loadRecentCustomers = async () => {
		setCustLoading(true);
		try {
			const [ordersRes, custRes] = await Promise.all([
				getOrders({ limit: 30 }).catch(() => null),
				getCustomers({ limit: 10, offset: 0 }).catch(() => null),
			]);
			const map = new Map<string, PickCustomer>();
			for (const o of ordersRes?.items ?? []) {
				if (o.partnerId && !map.has(o.partnerId)) {
					map.set(o.partnerId, {
						id: o.partnerId,
						name: o.partnerName,
						displayName: o.partnerDisplayName ?? undefined,
						phone: o.partnerPhone ?? '',
						ref: o.partnerRef,
					});
				}
			}
			for (const c of custRes?.items ?? []) {
				if (!map.has(c.id) && map.size < 15) {
					map.set(c.id, { id: c.id, name: c.name, displayName: c.displayName ?? undefined, phone: c.phone, ref: c.ref });
				}
			}
			setRecentCustomers([...map.values()].slice(0, 15));
		} finally {
			setCustLoading(false);
		}
	};

	const searchCustomers = async (term: string) => {
		if (!term.trim()) {
			setCustResults([]);
			return;
		}
		setCustLoading(true);
		try {
			const res = await getCustomers({ limit: 10, offset: 0, search: term.trim() });
			setCustResults(
				res.items
					.filter((c) => c.active)
					.map((c) => ({ id: c.id, name: c.name, displayName: c.displayName ?? undefined, phone: c.phone, ref: c.ref }))
			);
		} catch {
			// Toast error đã xử lý tự động
		} finally {
			setCustLoading(false);
		}
	};

	useEffect(() => {
		if (!custDrawer.isOpen) return;
		if (custSearch.trim()) void searchCustomers(custSearch);
		else {
			setCustResults([]);
			void loadRecentCustomers();
		}
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [custDrawer.isOpen, custSearch]);

	// ==== Cart actions ====
	const handleAddService = (service: ServiceDto) => {
		setCart((prev) => {
			// Dịch vụ đếm số lượng: tap lại = +1 trên dòng có sẵn (bán nhanh)
			const existing = prev.find((i) => i.service.id === service.id && !service.isWeightBased);
			if (existing) {
				return prev.map((i) => (i.key === existing.key ? { ...i, quantity: i.quantity + 1 } : i));
			}
			return [
				...prev,
				{
					key: `${service.id}-${Date.now()}-${Math.random()}`,
					service,
					quantity: 1,
				},
			];
		});
	};

	const handleRemoveItem = (key: string) => setCart((prev) => prev.filter((i) => i.key !== key));

	const patchItem = (key: string, patch: Partial<CartItem>) =>
		setCart((prev) => prev.map((i) => (i.key === key ? { ...i, ...patch } : i)));

	const handleUpdateQuantity = (key: string, quantity: number) => {
		if (quantity < 1) {
			handleRemoveItem(key);
			return;
		}
		patchItem(key, { quantity });
	};

	const handleUpdatePrice = (key: string, price: number) => {
		if (price < 0) return;
		setCart((prev) =>
			prev.map((i) => {
				if (i.key !== key) return i;
				if (price === i.service.unitPrice) {
					const { customPrice, ...rest } = i;
					return rest;
				}
				return { ...i, customPrice: price };
			})
		);
	};

	const handleUpdateTotalPrice = (key: string, totalPrice: number) => {
		if (totalPrice < 0) return;
		setCart((prev) =>
			prev.map((i) => {
				if (i.key !== key) return i;
				const calculated = getServiceTotal({ ...i, customTotalPrice: undefined });
				if (Math.abs(totalPrice - calculated) < 0.01) {
					const { customTotalPrice, ...rest } = i;
					return rest;
				}
				return { ...i, customTotalPrice: totalPrice };
			})
		);
	};

	const handleTogglePin = async (service: ServiceDto) => {
		const next = !service.isPinned;
		try {
			await setServicePinned(service.id, next);
			setServices((prev) => prev.map((s) => (s.id === service.id ? { ...s, isPinned: next } : s)));
			toast({ status: 'success', title: next ? 'Đã ghim dịch vụ' : 'Đã bỏ ghim dịch vụ' });
		} catch {
			// Toast error đã xử lý tự động
		}
	};

	// ==== Customer actions ====
	const selectCustomer = (c: PickCustomer) => {
		setCustomer(c);
		custDrawer.onClose();
	};

	const openQuickCreate = () => {
		const p = parseQuickCreate(custSearch.trim());
		setQuickCreatePrefill(p.name || p.phoneLastThreeDigits ? p : undefined);
		setCreateCustomerOpen(true);
		custDrawer.onClose();
	};

	const handleCustomerCreated = async () => {
		// Tìm lại khách vừa tạo theo prefill đã dùng (match cách trang Tạo đơn đang làm)
		const p = quickCreatePrefill ?? { name: '', phoneLastThreeDigits: '' };
		const term = `${p.name ?? ''} ${p.phoneLastThreeDigits ?? ''}`.trim();
		if (!term) {
			toast({ status: 'info', title: 'Đã tạo khách hàng — hãy tìm lại để chọn' });
			return;
		}
		try {
			const res = await getCustomers({ limit: 10, offset: 0, search: term });
			const found =
				res.items.find(
					(c) => c.name.toLowerCase() === (p.name ?? '').toLowerCase() && (c.phoneLastThreeDigits ?? '') === (p.phoneLastThreeDigits ?? '')
				) ?? res.items.find((c) => p.name && c.name.toLowerCase() === p.name.toLowerCase());
			if (found) {
				setCustomer({ id: found.id, name: found.name, displayName: found.displayName ?? undefined, phone: found.phone, ref: found.ref });
				toast({ status: 'success', title: 'Đã chọn khách hàng mới' });
			}
		} catch {
			// Toast error đã xử lý tự động
		}
	};

	// ==== Checkout ====
	const openCheckout = () => {
		if (cart.length === 0 || !customer) return;
		setCheckoutStage('review');
		checkout.onOpen();
	};

	// Trả về đơn vừa tạo (null nếu lỗi) để caller quyết định thu tiền ngay hay để sau
	const handleConfirmOrder = async (): Promise<OrderDto | null> => {
		if (!customer) return null;
		setCreating(true);
		try {
			const orderItems = cart.map((item) => ({
				serviceId: item.service.id,
				quantity: item.quantity,
				unitPrice: getServicePrice(item),
				isWeightBased: item.service.isWeightBased,
				weightInKg: item.weightInKg,
				totalPrice: item.customTotalPrice ?? getServiceTotal(item),
			}));
			const res = await createOrder({
				partnerId: customer.id,
				orderItems,
				notes: notes || null,
			});
			const full = await getOrderById(res.id);
			setCreated(full ?? null);
			setPayAmount(full ? Math.max(0, full.remainingAmount) : 0);
			setOfferKeys([]);
			setMarkDelivered(false);
			setPayNote('');
			// Nạp ưu đãi áp dụng được lên đơn vừa tạo
			setLoadingOffers(true);
			try {
				const loaded = await getApplicableOffers(res.id);
				setOffers(loaded);
			} catch {
				// Toast error đã xử lý tự động
			} finally {
				setLoadingOffers(false);
			}
			toast({ status: 'success', title: 'Đã tạo đơn, chọn phương thức thanh toán' });
			return full ?? null;
		} catch {
			// Toast error đã xử lý tự động
			return null;
		} finally {
			setCreating(false);
		}
	};

	const finishWithoutPayment = (order: OrderDto) => {
		checkout.onClose();
		clearWorkingState();
		setResult({
			orderId: order.id,
			orderCode: order.code,
			totalAmount: order.totalAmount,
			paid: 0,
			remaining: order.remainingAmount,
			offers: [],
			delivered: false,
		});
	};

	// Đóng drawer checkout khi đang ở bước thu tiền → đơn đã tạo, trả về màn kết quả
	// (chặn lỡ tay tạo đơn trùng cho cùng giỏ hàng)
	const closeCheckout = () => {
		if (checkoutStage === 'pay' && created && !paying) {
			finishWithoutPayment(created);
			return;
		}
		checkout.onClose();
	};

	const toggleOffer = (offer: ApplicableOfferDto) => {
		if (!created) return;
		const key = offerKey(offer);
		const nextKeys = selectedOfferKeys.includes(key)
			? selectedOfferKeys.filter((k) => k !== key)
			: [...selectedOfferKeys, key];
		setOfferKeys(nextKeys);
		// Đồng bộ ô số tiền theo số còn lại sau ưu đãi (vẫn sửa được)
		setPayAmount(computePayable(created.remainingAmount, offers.filter((o) => nextKeys.includes(offerKey(o)))));
	};

	const handlePay = async () => {
		if (!created) return;

		// Rule hiện tại: chặn tiền tối thiểu ở bước thanh toán (FE check — BE cũng chặn)
		for (const item of cart) {
			const minCharge = getMinimumCharge(item);
			if (minCharge > 0 && !isUnweighed(item) && getServiceTotal(item) < minCharge) {
				toast({
					status: 'error',
					title: `Dịch vụ "${item.service.name}": thành tiền ${formatCurrencyDisplay(
						getServiceTotal(item)
					)} nhỏ hơn tiền tối thiểu ${formatCurrencyDisplay(minCharge)}.`,
					duration: 5000,
					isClosable: true,
				});
				return;
			}
		}

		if (hasUnweighed) {
			toast({
				status: 'error',
				title: 'Còn dịch vụ chưa nhập số kg',
				description: 'Hãy nhập kg trước khi thu tiền, hoặc để lại và cân ở trang chi tiết đơn.',
				duration: 4000,
				isClosable: true,
			});
			return;
		}

		if (payableAfterOffers <= 0 && selectedOffers.length === 0) {
			toast({ status: 'error', title: 'Đơn hàng đã được thanh toán đủ', duration: 2500, isClosable: true });
			return;
		}

		const amountValue = payableAfterOffers <= 0 ? 0 : payAmount;
		if (payableAfterOffers > 0 && amountValue <= 0) {
			toast({ status: 'error', title: 'Vui lòng nhập số tiền hợp lệ', duration: 2000, isClosable: true });
			return;
		}
		if (payableAfterOffers > 0 && amountValue > payableAfterOffers) {
			toast({
				status: 'error',
				title: `Số tiền không được vượt quá số còn lại (${formatCurrencyDisplay(payableAfterOffers)})`,
				duration: 3000,
				isClosable: true,
			});
			return;
		}

		setPaying(true);
		try {
			const res = await createPayment({
				orderId: created.id,
				amount: amountValue,
				paymentMethod: payMethod,
				paymentDate: paymentDateNow(),
				note: payNote || null,
				partnerId: created.partnerId ?? null,
				customerRewardIds: selectedOffers.filter((o) => o.kind === 'reward').map((o) => o.id),
				promotionIds: selectedOffers.filter((o) => o.kind === 'promotion').map((o) => o.id),
				markDelivered,
			});
			checkout.onClose();
			clearWorkingState();
			setResult({
				orderId: created.id,
				orderCode: created.code,
				totalAmount: created.totalAmount,
				paid: res?.id ? amountValue : 0,
				remaining: created.remainingAmount - amountValue,
				method: payMethod,
				offers: selectedOffers.map((o) => o.name),
				delivered: markDelivered,
			});
			toast({
				status: 'success',
				title: res?.id ? 'Thanh toán thành công' : 'Đã áp dụng ưu đãi',
				description: markDelivered ? 'Đã thanh toán và giao hàng cho khách' : res?.id ? undefined : 'Khách không cần trả thêm tiền',
				duration: 2500,
				isClosable: true,
			});
		} catch {
			// Toast error đã xử lý tự động
		} finally {
			setPaying(false);
		}
	};

	// Dọn state phiếu đang soạn — gọi khi đơn đã xử lý xong (đã thu tiền hoặc để lại) hoặc reset
	const clearWorkingState = () => {
		setCart([]);
		setNotes('');
		setCustomer(null);
		setCreated(null);
		setOffers([]);
		setOfferKeys([]);
		setPayAmount(0);
		setPayMethod('Cash');
		setPayNote('');
		setMarkDelivered(false);
		setCheckoutStage('review');
	};

	const resetPos = () => {
		clearWorkingState();
		setResult(null);
		setCustSearch('');
	};

	// Ctrl+Enter: mở checkout → tạo đơn → thu tiền theo stage
	useEffect(() => {
		const handler = (e: KeyboardEvent) => {
			if ((e.ctrlKey || e.metaKey) && e.key === 'Enter') {
				e.preventDefault();
				if (checkoutStage === 'review' && checkout.isOpen && !creating) {
					void handleConfirmOrder().then((order) => {
						if (order) setCheckoutStage('pay');
					});
				} else if (checkoutStage === 'pay' && checkout.isOpen && !paying) {
					void handlePay();
				} else if (!checkout.isOpen && !custDrawer.isOpen && !cartSheet.isOpen) {
					openCheckout();
				}
			}
		};
		window.addEventListener('keydown', handler);
		return () => window.removeEventListener('keydown', handler);
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [checkoutStage, checkout.isOpen, creating, paying, cart, customer]);

	const filteredServices = useMemo(
		() => services.filter((s) => serviceMatchesCategory(s, svcCat)).sort((a, b) => Number(b.isPinned) - Number(a.isPinned)),
		[services, svcCat]
	);

	// ==== Success screen ====
	if (result) {
		return (
			<Box className="pos-page" maxW="640px" mx="auto" pt={{ base: 4, md: 12 }} pb={{ base: 8, md: 12 }}>
				<VStack spacing={6} bg="white" borderRadius="xl" boxShadow="sm" border="1px solid" borderColor="gray.200" p={{ base: 5, md: 8 }}>
					<FiCheckCircle size={64} color="#16A34A" />
					<VStack spacing={1}>
						<Text fontSize="2xl" fontWeight="bold" color="gray.900">
							{result.paid > 0 || result.remaining <= 0 ? 'Giao dịch thành công' : 'Đã tạo đơn hàng'}
						</Text>
						<Text fontSize="md" color="gray.500">
							Mã đơn: <Text as="span" fontWeight="bold" color="blue.600">{result.orderCode}</Text>
						</Text>
					</VStack>
					<Stack w="full" spacing={2} fontSize="sm">
						<HStack justify="space-between">
							<Text color="gray.500">Tổng tiền</Text>
							<Text fontWeight="bold">{formatCurrencyDisplay(result.totalAmount)}</Text>
						</HStack>
						{result.paid > 0 && (
							<HStack justify="space-between">
								<Text color="gray.500">Đã thu</Text>
								<Text fontWeight="bold" color="green.600">
									{formatCurrencyDisplay(result.paid)}
									{result.method && (
										<Text as="span" fontWeight="normal" color="gray.400" fontSize="xs" ml={1}>
											({paymentMethodOptions.find((m) => m.value === result.method)?.label ?? result.method})
										</Text>
									)}
								</Text>
							</HStack>
						)}
						{result.offers.length > 0 && (
							<HStack justify="space-between" align="flex-start">
								<Text color="gray.500">Ưu đãi</Text>
								<VStack align="flex-end" spacing={0}>
									{result.offers.map((name) => (
										<Text key={name} fontSize="sm" color="purple.600">
											{name}
										</Text>
									))}
								</VStack>
							</HStack>
						)}
						{result.remaining > 0 && (
							<HStack justify="space-between">
								<Text color="gray.500">Còn lại</Text>
								<Text fontWeight="bold" color="red.600">
									{formatCurrencyDisplay(result.remaining)}
								</Text>
							</HStack>
						)}
						{result.delivered && (
							<HStack justify="space-between">
								<Text color="gray.500">Trạng thái</Text>
								<Badge colorScheme="green">Đã thanh toán và giao hàng</Badge>
							</HStack>
						)}
					</Stack>
					<SimpleGrid columns={{ base: 1, sm: 2 }} spacing={3} w="full">
						<Button
							leftIcon={<FiShoppingCart />}
							colorScheme="blue"
							size="lg"
							iconSpacing={{ base: 0, sm: 2 }}
							onClick={resetPos}
						>
							Đơn mới
						</Button>
						<Button
							variant="outline"
							size="lg"
							onClick={() => {
								setPrintType(result.delivered ? 'Delivery' : 'Receive');
								printModal.onOpen();
							}}
						>
							In phiếu {result.delivered ? 'giao' : 'nhận'}
						</Button>
					</SimpleGrid>
					<Button variant="ghost" size="sm" onClick={() => navigate(`/app/orders/${result.orderId}`)}>
						Xem chi tiết đơn hàng
					</Button>
				</VStack>

				<Modal isOpen={printModal.isOpen} onClose={printModal.onClose} size="full">
					<ModalOverlay />
					<ModalContent>
						<ModalHeader>Phiếu in</ModalHeader>
						<ModalBody pb={6}>
							{printModal.isOpen && <OrderPrint orderId={result.orderId} printType={printType} onClose={printModal.onClose} />}
						</ModalBody>
					</ModalContent>
				</Modal>
			</Box>
		);
	}

	// ==== Build screen ====
	const cartList = (compact: boolean) => (
		<VStack align="stretch" spacing={compact ? 2 : 3}>
			{cart.map((item) => (
				<Box key={item.key} border="1px solid" borderColor="gray.200" borderRadius="md" p={compact ? 2 : 3} bg="white">
					<Flex justify="space-between" align="flex-start" gap={2}>
						<VStack align="start" spacing={0} minW={0} flex="1">
							<Text fontSize="sm" fontWeight="bold" noOfLines={1}>
								{item.service.name}
							</Text>
							<Text fontSize="xs" color="gray.500">
								{item.service.isWeightBased ? 'Theo cân' : 'Theo sản phẩm'} • {formatCurrencyDisplay(item.service.unitPrice)}/
								{item.service.unitOfMeasure}
							</Text>
						</VStack>
						<IconButton
							aria-label="Xóa dòng"
							icon={<FiTrash2 />}
							size="xs"
							colorScheme="red"
							variant="ghost"
							onClick={() => handleRemoveItem(item.key)}
							_focus={{ boxShadow: 'none', outline: 'none' }}
						/>
					</Flex>
					<Flex mt={2} gap={{ base: 2, sm: 3 }} align="flex-end" wrap="wrap">
						{item.service.isWeightBased ? (
							<FormControl w="110px" flexShrink={0}>
								<FormLabel fontSize="xs" color="gray.500" mb={1}>
									Số kg
								</FormLabel>
								<Input
									type="number"
									size="sm"
									min={0}
									step={0.1}
									placeholder="Cân sau"
									value={item.weightInKg !== undefined && item.weightInKg > 0 ? item.weightInKg : ''}
									onChange={(e) => {
										const v = parseFloat(e.target.value);
										patchItem(item.key, { weightInKg: isNaN(v) || v < 0 ? 0 : v });
									}}
									_focus={{ boxShadow: 'none', outline: 'none', borderColor: 'blue.500' }}
								/>
							</FormControl>
						) : (
							<HStack spacing={1} align="center">
								<IconButton
									aria-label="Giảm"
									size="sm"
									variant="outline"
									borderRadius="full"
									w="28px"
									h="28px"
									minW="28px"
									onClick={() => handleUpdateQuantity(item.key, item.quantity - 1)}
									_focus={{ boxShadow: 'none', outline: 'none' }}
								>
									-
								</IconButton>
								<Text minW="28px" textAlign="center" fontWeight="bold" fontSize="sm">
									{item.quantity}
								</Text>
								<IconButton
									aria-label="Tăng"
									size="sm"
									variant="outline"
									borderRadius="full"
									w="28px"
									h="28px"
									minW="28px"
									onClick={() => handleUpdateQuantity(item.key, item.quantity + 1)}
									_focus={{ boxShadow: 'none', outline: 'none' }}
								>
									+
								</IconButton>
							</HStack>
						)}
						<FormControl flex="1" minW="120px">
							<FormLabel fontSize="xs" color="gray.500" mb={1}>
								Đơn giá
							</FormLabel>
							<Input
								size="sm"
								textAlign="right"
								value={formatPriceInput(getServicePrice(item))}
								onChange={(e) => {
									const v = parsePriceInput(e.target.value);
									if (!isNaN(v) && v >= 0) handleUpdatePrice(item.key, v);
								}}
								_focus={{ boxShadow: 'none', outline: 'none', borderColor: 'blue.500' }}
							/>
						</FormControl>
						<FormControl flex="1" minW="120px">
							<FormLabel fontSize="xs" color="gray.500" mb={1}>
								Thành tiền
							</FormLabel>
							<Input
								size="sm"
								textAlign="right"
								fontWeight="bold"
								color="blue.600"
								placeholder="Chưa cân"
								value={isUnweighed(item) ? '' : formatPriceInput(getServiceTotal(item))}
								onChange={(e) => {
									const v = parsePriceInput(e.target.value);
									if (!isNaN(v) && v >= 0) handleUpdateTotalPrice(item.key, v);
								}}
								_focus={{ boxShadow: 'none', outline: 'none', borderColor: 'blue.500' }}
							/>
						</FormControl>
					</Flex>
					{belowMin.has(item.key) && (
						<Text fontSize="xs" color="orange.500" mt={1}>
							Thấp hơn tiền tối thiểu ({formatCurrencyDisplay(getMinimumCharge(item))}) — không thu tiền được
						</Text>
					)}
				</Box>
			))}
		</VStack>
	);

	return (
		<Box className="pos-page" pb={{ base: '96px', lg: 0 }}>
			<Flex
				direction={{ base: 'column', lg: 'row' }}
				gap={{ base: 3, lg: 4 }}
				h={{ base: 'auto', lg: 'calc(100vh - 20px)' }}
				overflow={{ base: 'visible', lg: 'hidden' }}
			>
				{/* ==== Cột trái: dịch vụ ==== */}
				<Flex flex="1" minW={0} direction="column" bg="white" borderRadius="lg" border="1px solid" borderColor="gray.200" overflow="hidden">
					{/* Thanh khách hàng */}
					<Flex align="center" gap={{ base: 2, md: 3 }} px={{ base: 3, md: 4 }} py={3} borderBottom="1px solid" borderColor="gray.200" bg="gray.50" wrap="wrap">
						<FiUser color={palette.blue[500]} />
						{customer ? (
							<HStack flex="1" minW={0} bg="blue.50" border="1px solid" borderColor="blue.200" borderRadius="md" px={3} py={1.5} spacing={2}>
								<VStack align="start" spacing={0} flex="1" minW={0}>
									<Text fontSize="sm" fontWeight="semibold" noOfLines={1}>
										{customer.displayName || customer.name}
									</Text>
									{customer.phone && (
										<Text fontSize="xs" color="gray.600">
											{customer.phone}
										</Text>
									)}
								</VStack>
								<IconButton
									aria-label="Bỏ chọn khách"
									icon={<FiX />}
									size="xs"
									variant="ghost"
									onClick={() => setCustomer(null)}
									_focus={{ boxShadow: 'none', outline: 'none' }}
								/>
							</HStack>
						) : (
							<Text flex="1" fontSize="sm" color="gray.500" noOfLines={1}>
								Chưa chọn khách hàng
							</Text>
						)}
						<Button
							leftIcon={<FiUser />}
							colorScheme="blue"
							variant={customer ? 'outline' : 'solid'}
							size="sm"
							iconSpacing={{ base: 0, md: 2 }}
							onClick={() => {
								setCustSearch('');
								custDrawer.onOpen();
							}}
							_focus={{ boxShadow: 'none', outline: 'none' }}
							flexShrink={0}
						>
							<Text as="span" display={{ base: 'none', md: 'inline' }}>{customer ? 'Đổi khách hàng' : 'Chọn khách hàng'}</Text>
						</Button>
					</Flex>

					{/* Tìm kiếm + chip phân loại */}
					<Box px={{ base: 3, md: 4 }} pt={3}>
						<SearchInput value={svcSearch} onChange={setSvcSearch} placeholder="Tìm dịch vụ..." debounceMs={300} />
						<Flex gap={2} mt={3} wrap="wrap">
							{[
								{ key: 'all', label: 'Tất cả', icon: <FiGrid size={13} /> },
								...categories.map((c) => ({ key: c.id, label: c.name, icon: <FiTag size={13} /> })),
								{ key: 'none', label: 'Chưa phân loại', icon: <FiMoreHorizontal size={13} /> },
							].map((c) => (
								<Button
									key={c.key}
									size="xs"
									borderRadius="full"
									leftIcon={c.icon}
									variant={svcCat === c.key ? 'solid' : 'outline'}
									colorScheme={svcCat === c.key ? 'blue' : 'gray'}
									onClick={() => setSvcCat(c.key)}
									_focus={{ boxShadow: 'none', outline: 'none' }}
								>
									{c.label}
								</Button>
							))}
						</Flex>
					</Box>

					{/* Lưới dịch vụ */}
					<Box flex="1" overflowY="auto" p={{ base: 3, md: 4 }} minH={{ base: '300px', lg: 'auto' }}>
						{loadingSvc ? (
							<Flex justify="center" align="center" h="200px">
								<Spinner />
							</Flex>
						) : filteredServices.length === 0 ? (
							<Flex justify="center" align="center" h="200px">
								<Text color="gray.400">Không tìm thấy dịch vụ nào</Text>
							</Flex>
						) : (
							<SimpleGrid columns={{ base: 1, sm: 2, xl: 3 }} spacing={3}>
								{filteredServices.map((service) => {
									const minParts: string[] = [];
									if (service.isWeightBased) {
										if (service.minimumWeight && service.minimumWeight > 0) minParts.push(`tối thiểu ${service.minimumWeight}kg`);
										if (service.minimumPrice != null) minParts.push(formatCurrencyDisplay(service.minimumPrice));
									}
									const minNote = minParts.join(' / ');
									return (
										<Box
											key={service.id}
											as="button"
											textAlign="left"
											border="1px solid"
											borderColor="gray.200"
											borderRadius="md"
											p={3}
											bg="white"
											transition="all 0.15s"
											_hover={{ borderColor: 'blue.500', bg: 'blue.50' }}
											_focus={{ outline: 'none', borderColor: 'blue.500' }}
											onClick={() => handleAddService(service)}
											cursor="pointer"
										>
											<Flex align="center" gap={3}>
												<Flex w="40px" h="40px" borderRadius="full" bg="blue.50" align="center" justify="center" flexShrink={0}>
													<FiPackage size={20} color={palette.blue[500]} />
												</Flex>
												<VStack align="start" spacing={0} flex="1" minW={0}>
													<Text fontSize="sm" fontWeight="bold" noOfLines={1} w="full">
														{service.name}
													</Text>
													<Text fontSize="sm" fontWeight="bold" color="blue.600" noOfLines={1}>
														{formatCurrencyDisplay(service.unitPrice)}
														<Text as="span" fontSize="xs" fontWeight="normal" color="gray.400">
															{' '}
															/ {service.unitOfMeasure}
														</Text>
													</Text>
													{minNote && (
														<Text fontSize="xs" color="orange.500" noOfLines={1} w="full" title={minNote}>
															{minNote}
														</Text>
													)}
												</VStack>
												<IconButton
													aria-label={service.isPinned ? 'Bỏ ghim dịch vụ' : 'Ghim dịch vụ'}
													icon={<FiStar fill={service.isPinned ? 'currentColor' : 'none'} />}
													size="sm"
													variant="ghost"
													colorScheme={service.isPinned ? 'yellow' : 'gray'}
													onClick={(e) => {
														e.stopPropagation();
														void handleTogglePin(service);
													}}
													_focus={{ boxShadow: 'none', outline: 'none' }}
													flexShrink={0}
												/>
											</Flex>
										</Box>
									);
								})}
							</SimpleGrid>
						)}
					</Box>
				</Flex>

				{/* ==== Cột phải: đơn hiện tại (desktop) ==== */}
				<Flex
					display={{ base: 'none', lg: 'flex' }}
					w={{ lg: '340px', xl: '400px' }}
					flexShrink={0}
					direction="column"
					bg="white"
					borderRadius="lg"
					border="1px solid"
					borderColor="gray.200"
					overflow="hidden"
				>
					<HStack px={4} py={3} borderBottom="1px solid" borderColor="gray.200" spacing={2}>
						<FiShoppingCart color={palette.blue[500]} />
						<Text fontWeight="semibold" flex="1">
							Đơn hiện tại
						</Text>
						<Badge colorScheme="blue" borderRadius="full" px={2}>
							{cart.length} dịch vụ
						</Badge>
					</HStack>
					{cart.length === 0 ? (
						<Flex flex="1" justify="center" align="center" p={8}>
							<VStack spacing={2}>
								<Text color="gray.400">Chưa có dịch vụ nào</Text>
								<Text fontSize="sm" color="gray.400">
									Chọn dịch vụ từ danh sách bên trái
								</Text>
							</VStack>
						</Flex>
					) : (
						<>
							<Box flex="1" overflowY="auto" p={3}>
								{cartList(false)}
							</Box>
							<Box p={3} borderTop="1px solid" borderColor="gray.200" bg="gray.50">
								<HStack spacing={1} mb={1}>
									<FiEdit3 size={13} color={palette.slate[500]} />
									<Text fontSize="xs" color="gray.600">
										Ghi chú đơn ({notes.length}/200)
									</Text>
								</HStack>
								<Textarea
									value={notes}
									onChange={(e) => setNotes(e.target.value)}
									placeholder="Nhập ghi chú"
									size="sm"
									rows={2}
									maxLength={200}
									_focus={{ boxShadow: 'none', outline: 'none', borderColor: 'blue.500' }}
								/>
								{hasUnweighed && (
									<Text fontSize="xs" color="orange.500" mt={2}>
										Còn dòng chưa cân — cần nhập kg trước khi thu tiền
									</Text>
								)}
								<Flex justify="space-between" align="center" mt={3}>
									<Text fontSize="sm" color="gray.600">
										Tổng tiền
									</Text>
									<Text fontSize="xl" fontWeight="bold" color="green.600">
										{formatCurrencyDisplay(totalAmount)}
									</Text>
								</Flex>
								<Button
									mt={3}
									w="full"
									colorScheme="blue"
									size="lg"
									leftIcon={<FiZap />}
									isDisabled={cart.length === 0 || !customer}
									onClick={openCheckout}
									_focus={{ boxShadow: 'none', outline: 'none' }}
								>
									Thanh toán (Ctrl+Enter)
								</Button>
							</Box>
						</>
					)}
				</Flex>
			</Flex>

			{/* ==== Bottom bar (mobile/tablet) ==== */}
			<Box
				display={{ base: 'block', lg: 'none' }}
				position="fixed"
				bottom={0}
				left={0}
				right={0}
				zIndex={10}
				bg="white"
				borderTop="1px solid"
				borderColor="gray.200"
				px={4}
				pt={3}
				pb={{ base: 'calc(12px + env(safe-area-inset-bottom))', md: 3 }}
				boxShadow="0 -2px 10px rgba(0,0,0,0.05)"
			>
				<Flex align="center" gap={3}>
					<Box
						as="button"
						position="relative"
						onClick={cartSheet.onOpen}
						aria-label="Xem giỏ hàng"
						p={2}
						borderRadius="md"
						border="1px solid"
						borderColor="gray.200"
						_hover={{ bg: 'gray.50' }}
					>
						<FiShoppingCart size={22} color={palette.blue[500]} />
						{cart.length > 0 && (
							<Badge
								position="absolute"
								top={-1}
								right={-1}
								borderRadius="full"
								colorScheme="blue"
								fontSize="xs"
								px={1.5}
							>
								{cart.length}
							</Badge>
						)}
					</Box>
					<VStack align="start" spacing={0} flex="1" minW={0}>
						<Text fontSize="xs" color="gray.500">
							{cart.length} dịch vụ
						</Text>
						<Text fontSize="lg" fontWeight="bold" color="green.600" noOfLines={1}>
							{formatCurrencyDisplay(totalAmount)}
						</Text>
					</VStack>
					<Button
						colorScheme="blue"
						size="lg"
						leftIcon={<FiZap />}
						iconSpacing={{ base: 0, sm: 2 }}
						isDisabled={cart.length === 0 || !customer}
						onClick={openCheckout}
						_focus={{ boxShadow: 'none', outline: 'none' }}
						flexShrink={0}
						px={{ base: 4, sm: 6 }}
					>
						<Text as="span" display={{ base: 'none', sm: 'inline' }}>Thanh toán</Text>
						<Text as="span" display={{ base: 'inline', sm: 'none' }}>Tiếp tục</Text>
					</Button>
				</Flex>
			</Box>

			{/* ==== Drawer chọn khách hàng ==== */}
			<Drawer isOpen={custDrawer.isOpen} placement={drawerPlacement} onClose={custDrawer.onClose} size="md">
				<DrawerOverlay bg="blackAlpha.400" />
				<DrawerContent borderTopRadius={{ base: 'xl', md: 'none' }} maxH={{ base: '92vh' }}>
					<DrawerCloseButton />
					<DrawerHeader>Chọn khách hàng</DrawerHeader>
					<DrawerBody display="flex" flexDirection="column" gap={3} pb={{ base: 'calc(16px + env(safe-area-inset-bottom))', md: 6 }}>
						<SearchInput value={custSearch} onChange={setCustSearch} placeholder="Tên hoặc 3 số cuối SĐT..." debounceMs={300} />
						{custLoading ? (
							<Flex justify="center" py={8}>
								<Spinner />
							</Flex>
						) : custSearch.trim() ? (
							custResults.length > 0 ? (
								<VStack align="stretch" spacing={2} overflowY="auto">
									{custResults.map((c) => (
										<Box
											key={c.id}
											as="button"
											textAlign="left"
											p={3}
											border="1px solid"
											borderColor="gray.200"
											borderRadius="md"
											_hover={{ bg: 'blue.50', borderColor: 'blue.300' }}
											_focus={{ outline: 'none', borderColor: 'blue.500' }}
											onClick={() => selectCustomer(c)}
										>
											<Text fontWeight="semibold" fontSize="sm" noOfLines={1}>
												{c.displayName || (c.ref ? `[${c.ref}] ${c.name}` : c.name)}
											</Text>
											{c.phone && (
												<Text fontSize="xs" color="gray.600">
													{c.phone}
												</Text>
											)}
										</Box>
									))}
								</VStack>
							) : (
								<VStack py={4} spacing={3}>
									<Text fontSize="sm" color="gray.500">
										Không tìm thấy khách phù hợp
									</Text>
									<Button
										leftIcon={<FiPlus />}
										colorScheme="blue"
										onClick={openQuickCreate}
										_focus={{ boxShadow: 'none', outline: 'none' }}
										w="full"
									>
										Tạo mới: "{custSearch.trim()}"
									</Button>
								</VStack>
							)
						) : (
							<VStack align="stretch" spacing={2} overflowY="auto" flex="1">
								<Text fontSize="xs" fontWeight="semibold" color="gray.400" textTransform="uppercase">
									Khách gần đây
								</Text>
								{recentCustomers.map((c) => (
									<Box
										key={c.id}
										as="button"
										textAlign="left"
										p={3}
										border="1px solid"
										borderColor="gray.200"
										borderRadius="md"
										_hover={{ bg: 'blue.50', borderColor: 'blue.300' }}
										_focus={{ outline: 'none', borderColor: 'blue.500' }}
										onClick={() => selectCustomer(c)}
									>
										<Text fontWeight="semibold" fontSize="sm" noOfLines={1}>
											{c.displayName || (c.ref ? `[${c.ref}] ${c.name}` : c.name)}
										</Text>
										{c.phone && (
											<Text fontSize="xs" color="gray.600">
												{c.phone}
											</Text>
										)}
									</Box>
								))}
							</VStack>
						)}
					</DrawerBody>
					<DrawerFooter borderTop="1px solid" borderColor="gray.100">
						<Button
							leftIcon={<FiPlus />}
							variant="outline"
							w="full"
							onClick={openQuickCreate}
							_focus={{ boxShadow: 'none', outline: 'none' }}
						>
							Thêm khách hàng mới
						</Button>
					</DrawerFooter>
				</DrawerContent>
			</Drawer>

			{/* ==== Sheet giỏ hàng (mobile) ==== */}
			<Drawer isOpen={cartSheet.isOpen} placement="bottom" onClose={cartSheet.onClose} size="lg">
				<DrawerOverlay bg="blackAlpha.400" />
				<DrawerContent borderTopRadius="xl" maxH="85vh">
					<DrawerCloseButton />
					<DrawerHeader>
						Giỏ hàng ({cart.length}) — {formatCurrencyDisplay(totalAmount)}
					</DrawerHeader>
					<DrawerBody overflowY="auto" pb={{ base: 'calc(120px + env(safe-area-inset-bottom))', md: 120 }}>
						{cart.length === 0 ? (
							<Text color="gray.400" textAlign="center" py={8}>
								Chưa có dịch vụ nào
							</Text>
						) : (
							cartList(true)
						)}
						<Box mt={4}>
							<HStack spacing={1} mb={1}>
								<FiEdit3 size={13} color={palette.slate[500]} />
								<Text fontSize="xs" color="gray.600">
									Ghi chú đơn ({notes.length}/200)
								</Text>
							</HStack>
							<Textarea
								value={notes}
								onChange={(e) => setNotes(e.target.value)}
								placeholder="Nhập ghi chú"
								size="sm"
								rows={2}
								maxLength={200}
								_focus={{ boxShadow: 'none', outline: 'none', borderColor: 'blue.500' }}
							/>
						</Box>
					</DrawerBody>
					<DrawerFooter
						position="absolute"
						bottom={0}
						left={0}
						right={0}
						borderTop="1px solid"
						borderColor="gray.200"
						bg="white"
						pb={{ base: 'calc(12px + env(safe-area-inset-bottom))', md: 3 }}
					>
						<Button
							w="full"
							colorScheme="blue"
							size="lg"
							leftIcon={<FiZap />}
							isDisabled={cart.length === 0 || !customer}
							onClick={() => {
								cartSheet.onClose();
								openCheckout();
							}}
							_focus={{ boxShadow: 'none', outline: 'none' }}
						>
							Tiến hành thanh toán
						</Button>
					</DrawerFooter>
				</DrawerContent>
			</Drawer>

			{/* ==== Drawer xác nhận + thanh toán ==== */}
			<Drawer isOpen={checkout.isOpen} placement={drawerPlacement} onClose={closeCheckout} size="md">
				<DrawerOverlay bg="blackAlpha.400" />
				<DrawerContent borderTopRadius={{ base: 'xl', md: 'none' }} maxH={{ base: '92vh' }}>
					<DrawerCloseButton />
					<DrawerHeader>
						{checkoutStage === 'review' ? 'Xác nhận đơn hàng' : 'Thanh toán'}
						{created && checkoutStage === 'pay' && (
							<Text as="span" fontSize="sm" color="gray.500" ml={2}>
								{created.code}
							</Text>
						)}
					</DrawerHeader>
					<DrawerBody overflowY="auto" pb={{ base: 'calc(140px + env(safe-area-inset-bottom))', md: 20 }}>
						{checkoutStage === 'review' ? (
							<Stack spacing={4}>
								<HStack bg="gray.50" borderRadius="md" p={3} spacing={2}>
									<FiUser color={palette.blue[500]} />
									<VStack align="start" spacing={0} flex="1" minW={0}>
										<Text fontSize="sm" fontWeight="semibold" noOfLines={1}>
											{customer?.displayName || customer?.name}
										</Text>
										{customer?.phone && (
											<Text fontSize="xs" color="gray.600">
												{customer.phone}
											</Text>
										)}
									</VStack>
								</HStack>
								{cartList(true)}
								{notes && (
									<Box bg="gray.50" borderRadius="md" p={3}>
										<Text fontSize="xs" color="gray.500" mb={1}>
											Ghi chú
										</Text>
										<Text fontSize="sm">{notes}</Text>
									</Box>
								)}
								<Divider />
								<HStack justify="space-between">
									<Text fontWeight="semibold">Tổng tiền</Text>
									<Text fontSize="xl" fontWeight="bold" color="green.600">
										{formatCurrencyDisplay(totalAmount)}
									</Text>
								</HStack>
							</Stack>
						) : (
							<Stack spacing={4}>
								{loadingOffers ? (
									<Flex justify="center" py={6}>
										<Spinner />
									</Flex>
								) : (
									offers.length > 0 && (
										<Box>
											<Text fontSize="sm" fontWeight="semibold" mb={2}>
												Ưu đãi áp dụng được
											</Text>
											<VStack align="stretch" spacing={2}>
												{offers.map((offer) => {
													const selected = selectedOfferKeys.includes(offerKey(offer));
													const disabled = offer.applicable === false;
													return (
														<Box
															key={offerKey(offer)}
															p={3}
															border="1px solid"
															borderColor={selected ? 'purple.400' : 'gray.200'}
															borderRadius="md"
															bg={selected ? 'purple.50' : 'white'}
															opacity={disabled ? 0.6 : 1}
															onClick={() => !disabled && toggleOffer(offer)}
															cursor={disabled ? 'not-allowed' : 'pointer'}
														>
															<Flex justify="space-between" align="flex-start" gap={2}>
																<VStack align="start" spacing={0} minW={0}>
																	<HStack spacing={2}>
																		<Checkbox isChecked={selected} isDisabled={disabled} pointerEvents="none" size="sm" />
																		<Text fontSize="sm" fontWeight="semibold" noOfLines={1}>
																			{offer.name}
																		</Text>
																	</HStack>
																	{disabled && offer.notApplicableReason && (
																		<Text fontSize="xs" color="gray.500" mt={1} pl={6}>
																			{offer.notApplicableReason}
																		</Text>
																	)}
																</VStack>
																<Text fontSize="sm" fontWeight="bold" color="purple.600" whiteSpace="nowrap">
																	-{formatCurrencyDisplay(offer.discountAmount)}
																</Text>
															</Flex>
														</Box>
													);
												})}
											</VStack>
										</Box>
									)
								)}
								{discountAmount > 0 && (
									<HStack justify="space-between" bg="purple.50" borderRadius="md" px={3} py={2}>
										<Text fontSize="sm" color="purple.700">
											Giảm giá
										</Text>
										<Text fontSize="sm" fontWeight="bold" color="purple.700">
											-{formatCurrencyDisplay(discountAmount)}
										</Text>
									</HStack>
								)}
								<Box>
									<Text fontSize="sm" fontWeight="semibold" mb={2}>
										Phương thức thanh toán
									</Text>
									<SimpleGrid columns={{ base: 2, md: 4 }} spacing={2}>
										{paymentMethodOptions.map((m) => (
											<Button
												key={m.value}
												size="sm"
												variant={payMethod === m.value ? 'solid' : 'outline'}
												colorScheme={payMethod === m.value ? 'blue' : 'gray'}
												onClick={() => setPayMethod(m.value)}
												_focus={{ boxShadow: 'none', outline: 'none' }}
											>
												{m.label}
											</Button>
										))}
									</SimpleGrid>
								</Box>
								<FormControl>
									<FormLabel fontSize="sm">Số tiền thu</FormLabel>
									<Input
										size="lg"
										textAlign="right"
										fontWeight="bold"
										fontSize="lg"
										value={payableAfterOffers <= 0 ? '0' : formatPriceInput(payAmount)}
										onChange={(e) => {
											const v = parsePriceInput(e.target.value);
											if (!isNaN(v) && v >= 0) setPayAmount(v);
										}}
										_focus={{ boxShadow: 'none', outline: 'none', borderColor: 'blue.500' }}
									/>
									<Text fontSize="xs" color="gray.500" mt={1} textAlign="right">
										Còn phải thu: {formatCurrencyDisplay(payableAfterOffers)}
									</Text>
								</FormControl>
								<FormControl>
									<FormLabel fontSize="sm">Ghi chú thanh toán</FormLabel>
									<Input
										value={payNote}
										onChange={(e) => setPayNote(e.target.value)}
										placeholder="Tùy chọn"
										_focus={{ boxShadow: 'none', outline: 'none', borderColor: 'blue.500' }}
									/>
								</FormControl>
								<Checkbox
									isChecked={markDelivered}
									onChange={(e) => setMarkDelivered(e.target.checked)}
									colorScheme="green"
								>
									Đã giao hàng cho khách (chuyển đơn sang Đã giao)
								</Checkbox>
								{payableAfterOffers > 0 && (
									<Alert status="info" borderRadius="md" fontSize="sm">
										<AlertIcon />
										<AlertDescription>
											Thu thiếu cũng được, phần còn lại khách trả sau.
										</AlertDescription>
									</Alert>
								)}
							</Stack>
						)}
					</DrawerBody>
					<DrawerFooter
						position="absolute"
						bottom={0}
						left={0}
						right={0}
						borderTop="1px solid"
						borderColor="gray.200"
						bg="white"
						gap={2}
						pb={{ base: 'calc(12px + env(safe-area-inset-bottom))', md: 3 }}
					>
						{checkoutStage === 'review' ? (
							<>
								<Button
									variant="ghost"
									isLoading={creating}
									loadingText="Đang tạo đơn..."
									onClick={async () => {
										const order = await handleConfirmOrder();
										if (order) finishWithoutPayment(order);
									}}
									_focus={{ boxShadow: 'none', outline: 'none' }}
									flexShrink={0}
								>
									Chỉ tạo đơn
								</Button>
								<Button
									colorScheme="blue"
									size="lg"
									flex="1"
									leftIcon={<FiZap />}
									isLoading={creating}
									loadingText="Đang tạo đơn..."
									onClick={async () => {
										const order = await handleConfirmOrder();
										if (order) setCheckoutStage('pay');
									}}
									_focus={{ boxShadow: 'none', outline: 'none' }}
								>
									Tạo đơn & thu tiền
								</Button>
							</>
						) : (
							<>
								<Button variant="ghost" onClick={() => created && finishWithoutPayment(created)} isDisabled={paying} flexShrink={0}>
									Để sau
								</Button>
								<ProtectedButton
									permission={Permissions.Payments_Create}
									hideIfNoPermission={false}
									disabledIfNoPermission
									colorScheme="green"
									size="lg"
									flex="1"
									leftIcon={<FiCheckCircle />}
									isLoading={paying}
									loadingText="Đang thu tiền..."
									onClick={handlePay}
									_focus={{ boxShadow: 'none', outline: 'none' }}
								>
									Thu tiền
								</ProtectedButton>
							</>
						)}
					</DrawerFooter>
				</DrawerContent>
			</Drawer>

			{/* Modal tạo khách nhanh */}
			<CustomerCreateModal
				isOpen={createCustomerOpen}
				onClose={() => setCreateCustomerOpen(false)}
				onSuccess={handleCustomerCreated}
				prefill={quickCreatePrefill}
			/>
		</Box>
	);
};

export default PosPage;
