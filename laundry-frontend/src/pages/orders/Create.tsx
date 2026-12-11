import {
	Avatar,
	Badge,
	Box,
	Button,
	Card,
	CardBody,
	Flex,
	FormControl,
	FormLabel,
	Heading,
	HStack,
	IconButton,
	Input,
	Modal,
	ModalBody,
	ModalCloseButton,
	ModalContent,
	ModalFooter,
	ModalHeader,
	ModalOverlay,
	SimpleGrid,
	Spinner,
	Stack,
	Text,
	Textarea,
	useDisclosure,
	useToast,
	VStack,
} from '@chakra-ui/react';
import React, { useEffect, useMemo, useState } from 'react';
import { FiCheck, FiEdit3, FiGrid, FiMoreHorizontal, FiPlus, FiShoppingCart, FiStar, FiTag, FiTrash2, FiX } from 'react-icons/fi';
// @ts-ignore
import { FaChevronDown, FaExchangeAlt, FaPlus, FaUser } from 'react-icons/fa';
import { FiArrowLeft, FiPackage } from 'react-icons/fi';
import { useNavigate, useSearchParams } from 'react-router-dom';
import type { CreateCustomerRequest, CustomerDto } from '../../api/customers';
import { createCustomer, getCustomerById, getCustomers } from '../../api/customers';
import { createOrder } from '../../api/orders';
import type { ServiceCategoryDto } from '../../api/serviceCategories';
import { getServiceCategories } from '../../api/serviceCategories';
import type { ServiceDto } from '../../api/services';
import { getServices, setServicePinned } from '../../api/services';
import Breadcrumb from '../../components/Breadcrumb';
import SearchInput from '../../components/SearchInput';
import PageHeader from '../../components/ui/PageHeader';
import { palette } from '../../constants/colors';
import { formatPriceInput, parsePriceInput } from '../../utils/currencyFormat';

type SelectedService = {
	id: string; // ID duy nhất cho mỗi dòng dịch vụ
	service: ServiceDto;
	quantity: number;
	weightInKg?: number; // Số kg của khách, chỉ dùng khi UnitOfMeasure === "kg"
	customPrice?: number; // Giá tùy chỉnh, nếu không có thì dùng service.unitPrice
	customTotalPrice?: number; // Tổng tiền tùy chỉnh, nếu có thì dùng giá này thay vì tính toán
};

type OrderTab = {
	id: string;
	name: string;
	selectedServices: SelectedService[];
	selectedCustomer: CustomerDto | null;
	orderNotes: string;
	customerSearch: string;
};

// Lấy giá của dịch vụ (ưu tiên customPrice nếu có)
const getServicePrice = (item: SelectedService): number => {
	return item.customPrice !== undefined ? item.customPrice : item.service.unitPrice;
};

// Dòng dịch vụ theo kg chưa nhập cân → tiền chưa xác định (0), cân sau ở trang chi tiết đơn
const isUnweighed = (item: SelectedService): boolean =>
	item.service.isWeightBased && !item.weightInKg;

// Tính tổng tiền cho một dịch vụ
const getServiceTotal = (item: SelectedService): number => {
	// Nếu có tổng tiền tùy chỉnh, dùng giá đó
	if (item.customTotalPrice !== undefined) {
		return item.customTotalPrice;
	}

	const price = getServicePrice(item);
	// Nếu dịch vụ có tính theo kg và có weightInKg, tính theo số kg
	if (item.service.isWeightBased && item.weightInKg !== undefined && item.weightInKg > 0) {
		return price * item.weightInKg;
	}
	// Chưa cân → 0 (tạo đơn nhanh, cân sau); còn lại tính theo số lượng bình thường
	return item.service.isWeightBased ? 0 : price * item.quantity;
};

// Phân loại theo Loại dịch vụ (CRUD bởi người dùng); cat = category id hoặc 'none' (chưa phân loại)
const serviceMatchesCategory = (s: ServiceDto, cat: string): boolean => {
	if (cat === 'all') return true;
	if (cat === 'none') return !s.categoryId;
	return s.categoryId === cat;
};

const OrderCreate: React.FC = () => {
	const [searchParams] = useSearchParams();
	const navigate = useNavigate();
	const customerIdFromUrl = searchParams.get('customerId');
	
	const [services, setServices] = useState<ServiceDto[]>([]);
	const [tabs, setTabs] = useState<OrderTab[]>([
		{
			id: '1',
			name: 'Đặt hàng 1',
			selectedServices: [],
			selectedCustomer: null,
			orderNotes: '',
			customerSearch: '',
		},
	]);
	const [activeTabId, setActiveTabId] = useState<string>('1');
	const [customers, setCustomers] = useState<CustomerDto[]>([]);
	const [serviceSearch, setServiceSearch] = useState('');
	const [loadingServices, setLoadingServices] = useState(false);
	const [loadingCustomers, setLoadingCustomers] = useState(false);
	const [isCreating, setIsCreating] = useState(false);
	const [currentPage, setCurrentPage] = useState(1);
	const [servicesPerPage] = useState(12);
	const [showCustomerDropdown, setShowCustomerDropdown] = useState(false);
	const customerDropdownRef = React.useRef<HTMLDivElement>(null);
	const [serviceCategory, setServiceCategory] = useState('all'); // Chip phân loại dịch vụ (UI filter)
	const [serviceCategories, setServiceCategories] = useState<ServiceCategoryDto[]>([]);
	const [leftColumnWidth, setLeftColumnWidth] = useState(400); // Width mặc định cho cột trái
	const [isResizing, setIsResizing] = useState(false);
	const containerRef = React.useRef<HTMLDivElement>(null);
	const toast = useToast();
	
	// Modal tạo khách hàng mới
	const { isOpen: isCreateCustomerOpen, onOpen: onCreateCustomerOpen, onClose: onCreateCustomerClose } = useDisclosure();
	const [newCustomerForm, setNewCustomerForm] = useState<CreateCustomerRequest>({
		name: '',
		phone: '',
		phoneLastThreeDigits: '',
		address: '',
		isCompany: false,
	});
	const [creatingCustomer, setCreatingCustomer] = useState(false);

	// Lấy tab hiện tại
	const activeTab = useMemo(() => {
		return tabs.find(tab => tab.id === activeTabId) || tabs[0];
	}, [tabs, activeTabId]);

	// Nạp Loại dịch vụ (người dùng CRUD) cho chip phân loại
	useEffect(() => {
		void (async () => {
			try {
				const res = await getServiceCategories();
				setServiceCategories((res.items ?? []).filter((c) => c.active));
			} catch {
				// Toast error đã được xử lý tự động bởi http wrapper
			}
		})();
	}, []);

	// Load services
	const loadServices = async () => {
		setLoadingServices(true);
		try {
			const res = await getServices({
				limit: 1000,
				offset: 0,
				search: serviceSearch || undefined,
			});
			setServices((res.items ?? []).filter(s => s.active));
			setCurrentPage(1);
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			setLoadingServices(false);
		}
	};

	// Load customers
	const loadCustomers = async (searchTerm?: string) => {
		setLoadingCustomers(true);
		try {
			const res = await getCustomers({
				limit: 10,
				offset: 0,
				search: searchTerm && searchTerm.length >= 1 ? searchTerm : undefined,
			});
			setCustomers((res.items ?? []).filter(c => c.active));
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			setLoadingCustomers(false);
		}
	};

	// Load initial customers list khi focus vào search
	const handleCustomerSearchFocus = () => {
		setShowCustomerDropdown(true);
		// Luôn load danh sách ban đầu khi focus vào ô search
		if (!loadingCustomers) {
			void loadCustomers();
		}
	};

	// Đóng dropdown khi blur (sẽ được xử lý bởi click outside)
	const handleCustomerSearchBlur = () => {
		// Không làm gì ở đây, để click outside handler xử lý
	};

	// Xử lý click outside để đóng dropdown
	React.useEffect(() => {
		const handleClickOutside = (event: MouseEvent) => {
			if (
				customerDropdownRef.current &&
				!customerDropdownRef.current.contains(event.target as Node)
			) {
				setShowCustomerDropdown(false);
			}
		};

		if (showCustomerDropdown) {
			document.addEventListener('mousedown', handleClickOutside);
		}

		return () => {
			document.removeEventListener('mousedown', handleClickOutside);
		};
	}, [showCustomerDropdown]);

	// Load customer từ URL nếu có customerId
	useEffect(() => {
		const loadCustomerFromUrl = async () => {
			if (customerIdFromUrl) {
				try {
					const customer = await getCustomerById(customerIdFromUrl);
					if (customer) {
						// Tự động điền khách hàng vào tab đầu tiên
						updateTab(activeTabId, {
							selectedCustomer: customer,
							customerSearch: customer.displayName || customer.name,
						});
					}
				} catch {
					// Toast lỗi đã được xử lý tự động bởi http wrapper; form vẫn dùng được.
				}
			}
		};

		void loadCustomerFromUrl();
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [customerIdFromUrl]);

	useEffect(() => {
		void loadServices();
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [serviceSearch]);

	// Chỉ search khi có từ khóa >= 1 ký tự để phản hồi nhanh hơn
	useEffect(() => {
		const timer = setTimeout(() => {
			if (activeTab.customerSearch && activeTab.customerSearch.length >= 1) {
				void loadCustomers(activeTab.customerSearch);
			} else if (activeTab.customerSearch.length === 0) {
				// Nếu xóa hết text, load lại danh sách ban đầu (limit 10)
				void loadCustomers();
			}
		}, 300);
		return () => clearTimeout(timer);
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [activeTab.customerSearch]);

	// Cập nhật tab
	const updateTab = (tabId: string, updates: Partial<OrderTab>) => {
		setTabs(prevTabs =>
			prevTabs.map(tab =>
				tab.id === tabId ? { ...tab, ...updates } : tab
			)
		);
	};

	// Thêm tab mới
	const addNewTab = () => {
		const newTabNumber = tabs.length + 1;
		const newTab: OrderTab = {
			id: Date.now().toString(),
			name: `Đặt hàng ${newTabNumber}`,
			selectedServices: [],
			selectedCustomer: null,
			orderNotes: '',
			customerSearch: '',
		};
		setTabs([...tabs, newTab]);
		setActiveTabId(newTab.id);
	};

	// Đóng tab
	const closeTab = (tabId: string) => {
		if (tabs.length === 1) {
			toast({
				status: 'warning',
				title: 'Không thể đóng tab cuối cùng',
				duration: 2000,
				isClosable: true,
			});
			return;
		}

		const tabIndex = tabs.findIndex(tab => tab.id === tabId);
		const newTabs = tabs.filter(tab => tab.id !== tabId);

		// Nếu đóng tab đang active, chuyển sang tab khác
		if (tabId === activeTabId) {
			if (tabIndex > 0) {
				setActiveTabId(newTabs[tabIndex - 1].id);
			} else {
				setActiveTabId(newTabs[0].id);
			}
		}

		setTabs(newTabs);
	};

	// Ghim/bỏ ghim ngay trên card dịch vụ — update local state, không cần load lại
	const handleTogglePin = async (service: ServiceDto) => {
		const next = !service.isPinned;
		try {
			await setServicePinned(service.id, next);
			setServices((prev) => prev.map((s) => (s.id === service.id ? { ...s, isPinned: next } : s)));
			toast({ status: 'success', title: next ? 'Đã ghim dịch vụ' : 'Đã bỏ ghim dịch vụ' });
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		}
	};

	// Thêm dịch vụ vào tab hiện tại - luôn thêm dòng mới
	const handleAddService = (service: ServiceDto) => {
		const newService: SelectedService = {
			id: `${service.id}-${Date.now()}-${Math.random()}`, // ID duy nhất cho mỗi dòng
			service,
			quantity: 1,
		};
		const newServices = [...activeTab.selectedServices, newService];
		updateTab(activeTabId, { selectedServices: newServices });
	};

	// Cập nhật giá dịch vụ
	const handleUpdatePrice = (serviceEntryId: string, price: number) => {
		if (price < 0) return; // Không cho phép giá âm
		const service = activeTab.selectedServices.find(s => s.id === serviceEntryId);
		if (!service) return;
		
		// Nếu giá mới bằng giá gốc, xóa customPrice để dùng giá gốc
		const newServices = activeTab.selectedServices.map(s => {
			if (s.id === serviceEntryId) {
				if (price === s.service.unitPrice) {
					const { customPrice, ...rest } = s;
					return rest;
				}
				return { ...s, customPrice: price };
			}
			return s;
		});
		updateTab(activeTabId, { selectedServices: newServices });
	};

	// Xóa dịch vụ khỏi tab hiện tại
	const handleRemoveService = (serviceEntryId: string) => {
		const newServices = activeTab.selectedServices.filter(s => s.id !== serviceEntryId);
		updateTab(activeTabId, { selectedServices: newServices });
	};

	// Cập nhật số lượng dịch vụ
	const handleUpdateQuantity = (serviceEntryId: string, quantity: number) => {
		if (quantity < 1) {
			handleRemoveService(serviceEntryId);
			return;
		}
		const newServices = activeTab.selectedServices.map(s =>
			s.id === serviceEntryId ? { ...s, quantity } : s
		);
		updateTab(activeTabId, { selectedServices: newServices });
	};

	// Cập nhật số kg cho dịch vụ tính theo kg
	const handleUpdateWeightInKg = (serviceEntryId: string, weightInKg: number) => {
		if (weightInKg < 0) return; // Không cho phép số kg âm
		const newServices = activeTab.selectedServices.map(s =>
			s.id === serviceEntryId ? { ...s, weightInKg } : s
		);
		updateTab(activeTabId, { selectedServices: newServices });
	};

	// Cập nhật giá tổng cho dịch vụ (không tự động điều chỉnh giá đơn vị)
	const handleUpdateTotalPrice = (serviceEntryId: string, totalPrice: number) => {
		if (totalPrice < 0) return; // Không cho phép giá tổng âm
		const newServices = activeTab.selectedServices.map(s => {
			if (s.id === serviceEntryId) {
				// Nếu tổng tiền bằng giá tính toán tự động, xóa customTotalPrice để dùng giá tính toán
				const calculatedTotal = getServiceTotal({ ...s, customTotalPrice: undefined });
				if (Math.abs(totalPrice - calculatedTotal) < 0.01) {
					const { customTotalPrice, ...rest } = s;
					return rest;
				}
				// Ngược lại, set customTotalPrice mà không thay đổi customPrice
				return { ...s, customTotalPrice: totalPrice };
			}
			return s;
		});
		updateTab(activeTabId, { selectedServices: newServices });
	};

	// Chọn khách hàng
	const handleSelectCustomer = (customer: CustomerDto) => {
		updateTab(activeTabId, {
			selectedCustomer: customer,
			customerSearch: customer.displayName || customer.name,
		});
		setCustomers([]);
		setShowCustomerDropdown(false);
	};

	// Hàm tự động lấy 3 số cuối từ số điện thoại
	const extractLastThreeDigits = (phone: string): string => {
		if (!phone) return '';
		const digitsOnly = phone.match(/\d+/g);
		if (digitsOnly && digitsOnly.length > 0) {
			const lastMatch = digitsOnly[digitsOnly.length - 1];
			if (lastMatch.length >= 3) {
				return lastMatch.substring(lastMatch.length - 3);
			} else if (lastMatch.length > 0) {
				return lastMatch;
			}
		}
		return '';
	};

	// Xử lý khi thay đổi số điện thoại trong form tạo khách hàng
	const handleNewCustomerPhoneChange = (value: string) => {
		setNewCustomerForm(prev => {
			const updated = { ...prev, phone: value };
			// Tự động điền 3 số cuối nếu chưa có
			if (!updated.phoneLastThreeDigits || updated.phoneLastThreeDigits === '') {
				const lastThree = extractLastThreeDigits(value);
				if (lastThree) {
					updated.phoneLastThreeDigits = lastThree;
				}
			}
			return updated;
		});
	};

	// Tạo nhanh từ từ khóa đang tìm: tách token 3 chữ số đứng riêng làm 3 số cuối,
	// phần còn lại làm tên (match cách BE ParseSearchTerm).
	const openQuickCreateFromSearch = () => {
		const kw = activeTab.customerSearch.trim();
		const m = kw.match(/(?:^|\s)(\d{3})(?=\s|$)/);
		setNewCustomerForm({
			name: m ? kw.replace(/\s*\d{3}(?=\s|$)/g, ' ').trim() : kw,
			phone: '',
			phoneLastThreeDigits: m?.[1] ?? '',
			address: '',
			isCompany: false,
		});
		setShowCustomerDropdown(false);
		onCreateCustomerOpen();
	};

	// Tạo khách hàng mới
	const handleCreateCustomer = async () => {
		if (!newCustomerForm.name || !newCustomerForm.phoneLastThreeDigits) {
			toast({
				status: 'error',
				title: 'Vui lòng nhập đầy đủ thông tin',
				description: 'Tên khách hàng và 3 số cuối SĐT là bắt buộc',
				duration: 3000,
				isClosable: true,
			});
			return;
		}

		setCreatingCustomer(true);
		try {
			await createCustomer({
				...newCustomerForm,
				isCompany: false,
			});

			// Tìm lại khách vừa tạo bằng search kết hợp tên + 3 số cuối (match BE GetPartnersAsync)
			const refreshedCustomers = await getCustomers({
				limit: 10,
				offset: 0,
				search: `${newCustomerForm.name} ${newCustomerForm.phoneLastThreeDigits}`,
			});

			// Tìm khách hàng vừa tạo trong danh sách
			let foundCustomer = refreshedCustomers.items.find(
				(c) =>
					c.name.toLowerCase() === newCustomerForm.name.toLowerCase() &&
					(c.phoneLastThreeDigits ?? '') === newCustomerForm.phoneLastThreeDigits
			);
			
			if (foundCustomer) {
				// Tự động chọn khách hàng vừa tạo
				handleSelectCustomer(foundCustomer);
			} else {
				// Nếu không tìm thấy bằng số điện thoại, thử tìm bằng tên
				foundCustomer = refreshedCustomers.items.find(c => 
					c.name.toLowerCase() === newCustomerForm.name.toLowerCase()
				);
				if (foundCustomer) {
					handleSelectCustomer(foundCustomer);
				} else {
					// Load lại danh sách ban đầu và chọn khách hàng đầu tiên nếu có
					await loadCustomers();
					if (customers.length > 0) {
						foundCustomer = customers[0];
						handleSelectCustomer(foundCustomer);
					}
				}
			}

			toast({
				status: 'success',
				title: 'Tạo khách hàng thành công',
				description: foundCustomer ? 'Khách hàng đã được chọn tự động' : 'Vui lòng chọn khách hàng từ danh sách',
				duration: 3000,
				isClosable: true,
			});

			// Reset form và đóng modal
			setNewCustomerForm({
				name: '',
				phone: '',
				phoneLastThreeDigits: '',
				address: '',
				isCompany: false,
			});
			onCreateCustomerClose();
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			setCreatingCustomer(false);
		}
	};

	// Tính tổng tiền cho tab hiện tại
	const totalAmount = useMemo(() => {
		return activeTab.selectedServices.reduce((sum, item) => {
			return sum + getServiceTotal(item);
		}, 0);
	}, [activeTab.selectedServices]);

	// Phân trang cho services (sau khi lọc theo chip phân loại); sort ổn định nên dịch vụ ghim lên đầu, phần còn giữ thứ tự cũ
	const filteredServices = useMemo(
		() =>
			services
				.filter((s) => serviceMatchesCategory(s, serviceCategory))
				.sort((a, b) => Number(b.isPinned) - Number(a.isPinned)),
		[services, serviceCategory]
	);
	const totalPages = Math.ceil(filteredServices.length / servicesPerPage);
	const paginatedServices = useMemo(() => {
		const startIndex = (currentPage - 1) * servicesPerPage;
		return filteredServices.slice(startIndex, startIndex + servicesPerPage);
	}, [filteredServices, currentPage, servicesPerPage]);

	// Dịch vụ đã có trong đơn (để hiển thị dấu check trên card)
	const selectedServiceIds = useMemo(
		() => new Set(activeTab.selectedServices.map((s) => s.service.id)),
		[activeTab.selectedServices]
	);

	const handleSelectCategory = (key: string) => {
		setServiceCategory(key);
		setCurrentPage(1);
	};

	// Tạo đơn hàng (tách từ onClick của nút để dùng chung với Ctrl+Enter)
	const handleCreateOrder = async () => {
		if (!activeTab.selectedCustomer) return;

		setIsCreating(true);
		try {
			const orderItems = activeTab.selectedServices.map(item => {
				return {
					serviceId: item.service.id,
					quantity: item.quantity,
					unitPrice: getServicePrice(item),
					isWeightBased: item.service.isWeightBased,
					weightInKg: item.weightInKg,
					totalPrice: item.customTotalPrice ?? getServiceTotal(item),
				};
			});

			// Tạo đơn tự do (không chặn tiền tối thiểu) — rule chặn ở bước thanh toán.

			await createOrder({
				partnerId: activeTab.selectedCustomer.id,
				orderItems,
				notes: activeTab.orderNotes || null,
			});

			toast({
				status: 'success',
				title: 'Tạo đơn hàng thành công',
				duration: 2000,
				isClosable: true,
			});

			// Xóa tab sau khi tạo thành công
			if (tabs.length > 1) {
				closeTab(activeTabId);
			} else {
				// Reset tab nếu chỉ còn 1 tab
				updateTab(activeTabId, {
					selectedServices: [],
					selectedCustomer: null,
					orderNotes: '',
					customerSearch: '',
				});
			}
		} catch (err: any) {
			// Toast error đã được xử lý tự động bởi http wrapper
		} finally {
			setIsCreating(false);
		}
	};

	// Ctrl + Enter tạo đơn hàng
	useEffect(() => {
		const handler = (e: KeyboardEvent) => {
			if ((e.ctrlKey || e.metaKey) && e.key === 'Enter') {
				e.preventDefault();
				if (!isCreateCustomerOpen && !isCreating && activeTab.selectedServices.length > 0 && activeTab.selectedCustomer) {
					void handleCreateOrder();
				}
			}
		};
		window.addEventListener('keydown', handler);
		return () => window.removeEventListener('keydown', handler);
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [activeTab, tabs, isCreating, isCreateCustomerOpen]);

	const formatCurrency = (amount: number) => {
		return new Intl.NumberFormat('vi-VN', {
			style: 'currency',
			currency: 'VND',
		}).format(amount);
	};

	// Handle resize logic
	const handleMouseDown = (e: React.MouseEvent) => {
		e.preventDefault();
		setIsResizing(true);
	};

	useEffect(() => {
		const handleMouseMove = (e: MouseEvent) => {
			if (!isResizing || !containerRef.current) return;

			const containerRect = containerRef.current.getBoundingClientRect();
			const containerWidth = containerRect.width;
			// Tính toán vị trí chuột so với container (trừ padding 16px mỗi bên = 32px)
			const padding = 32; // 16px mỗi bên (p={4} = 16px)
			const availableWidth = containerWidth - padding;
			const newLeftWidth = e.clientX - containerRect.left - 16; // Trừ padding trái

			// Giới hạn mỗi bên tối đa 50%
			const minWidth = availableWidth * 0.1; // Tối thiểu 10%
			const maxWidth = availableWidth * 0.5; // Tối đa 50%

			if (newLeftWidth >= minWidth && newLeftWidth <= maxWidth) {
				setLeftColumnWidth(newLeftWidth);
			}
		};

		const handleMouseUp = () => {
			setIsResizing(false);
		};

		if (isResizing) {
			document.addEventListener('mousemove', handleMouseMove);
			document.addEventListener('mouseup', handleMouseUp);
			document.body.style.cursor = 'col-resize';
			document.body.style.userSelect = 'none';
		}

		return () => {
			document.removeEventListener('mousemove', handleMouseMove);
			document.removeEventListener('mouseup', handleMouseUp);
			document.body.style.cursor = '';
			document.body.style.userSelect = '';
		};
	}, [isResizing]);

	return (
		// Height cụ thể (không dùng h-full/% — parent chỉ có min-height nên % không resolve).
		// Trừ padding của <main> trong AppShell (8*2) + topbar ~64 (chỉ có ở md→lg).
		<Box
			className="flex flex-col w-full bg-gray-50"
			h={{ base: 'auto', md: 'calc(100vh - 80px)', lg: 'calc(100vh - 16px)' }}
		>
			<PageHeader
				title="Tạo đơn hàng"
				breadcrumb={<Breadcrumb items={[{ label: 'Đơn hàng', to: '/app/orders' }, { label: 'Tạo đơn' }]} />}
				actions={
					<Button variant="ghost" leftIcon={<FiArrowLeft />} onClick={() => navigate('/app/orders')}>
						Quay lại
					</Button>
				}
			/>

			{/* Tabs Bar */}
			<Box bg="white" borderBottom="1px solid" borderColor="gray.200" px={{ base: 2, md: 4, xl: 6 }} py={{ base: 2, md: 3 }}>
				<Flex 
					align="center" 
					gap={{ base: 1, md: 2 }} 
					overflowX="auto" 
					sx={{ '&::-webkit-scrollbar': { display: 'none' }, msOverflowStyle: 'none', scrollbarWidth: 'none' }}
				>
					{tabs.map((tab) => (
						<Box
							key={tab.id}
							position="relative"
							minW="150px"
							bg={tab.id === activeTabId ? 'white' : 'gray.50'}
							borderLeft={tab.id === activeTabId ? '3px solid' : '1px solid'}
							borderLeftColor={tab.id === activeTabId ? 'blue.500' : 'gray.200'}
							borderTop="1px solid"
							borderRight="1px solid"
							borderTopColor="gray.200"
							borderRightColor="gray.200"
							borderTopRadius="md"
							cursor="pointer"
							onClick={() => setActiveTabId(tab.id)}
							_hover={{ bg: tab.id === activeTabId ? 'white' : 'gray.100' }}
						>
							<HStack spacing={2} px={3} py={2} justify="space-between">
								<HStack spacing={2} flex="1" minW={0}>
									<Box color="blue.500" flexShrink={0}>
										<FaExchangeAlt size={14} />
									</Box>
									<Text
										fontSize="sm"
										fontWeight={tab.id === activeTabId ? 'semibold' : 'normal'}
										color={tab.id === activeTabId ? 'blue.700' : 'gray.700'}
										noOfLines={1}
									>
										{tab.name}
									</Text>
								</HStack>
								<IconButton
									aria-label="Đóng tab"
									icon={<FiX />}
									size="xs"
									variant="ghost"
									onClick={(e) => {
										e.stopPropagation();
										closeTab(tab.id);
									}}
									_focus={{ boxShadow: 'none', outline: 'none' }}
									_hover={{ bg: 'red.100', color: 'red.600' }}
								/>
							</HStack>
						</Box>
					))}
					{/* Blue Action Bar */}
					<Box flex="1" h="40px" ml={{ base: 1, md: 2 }} borderRadius="md" display="flex" alignItems="center" px={{ base: 2, md: 4 }}>
						<HStack spacing={3}>
							<IconButton
								aria-label="Thêm tab mới"
								icon={<FaPlus />}
								size="sm"
								colorScheme="blue"
								variant="ghost"
								color="blue.500"
								onClick={addNewTab}
								_focus={{ boxShadow: 'none', outline: 'none' }}
								_hover={{ bg: 'blue.100' }}
							/>
							<IconButton
								aria-label="Menu"
								icon={<FaChevronDown />}
								size="sm"
								colorScheme="blue"
								variant="ghost"
								color="blue.500"
								_focus={{ boxShadow: 'none', outline: 'none' }}
								_hover={{ bg: 'blue.100' }}
							/>
						</HStack>
					</Box>
				</Flex>
			</Box>

			{/* Main Content - Two Column Layout */}
			<Flex
				flex="1"
				minH={0}
				direction={{ base: 'column-reverse', xl: 'row' }}
				gap={{ base: 4, xl: 0 }}
				overflow={{ base: 'auto', xl: 'hidden' }}
				p={{ base: 2, md: 4, xl: 6 }}
				ref={containerRef}
				position="relative"
			>
				{/* Left Column - Selected Services — không set h: align-stretch của Flex row sẽ căng full chiều cao */}
				<Box
					w={{ base: '100%', xl: `${leftColumnWidth}px` }}
					minW={{ base: '100%', xl: "300px" }}
					maxW={{ base: '100%', xl: "50%" }}
					className="bg-white rounded-lg flex flex-col shadow-sm"
					flexShrink={0}
					overflow={{ base: 'visible', xl: 'hidden' }}
					border={{ base: '1px solid', xl: 'none' }}
					borderColor="gray.200"
				>
					<HStack px={{ base: 3, md: 4 }} py={{ base: 3, md: 4 }} borderBottom="1px solid" borderColor="gray.200" spacing={3}>
						<Flex w="36px" h="36px" borderRadius="lg" bg="blue.50" align="center" justify="center" flexShrink={0}>
							<FiShoppingCart size={18} color={palette.blue[500]} />
						</Flex>
						<Heading size={{ base: "sm", md: "sm" }} color="gray.800" flex="1">
							Đơn hàng hiện tại
						</Heading>
						<Badge colorScheme="blue" borderRadius="full" px={2.5} py={1} fontSize="xs">
							{activeTab.selectedServices.length} dịch vụ
						</Badge>
					</HStack>
					
					{activeTab.selectedServices.length === 0 ? (
						<Flex flex={{ base: "none", xl: "1" }} justify="center" align="center" p={{ base: 6, md: 8 }} minH={{ base: "200px", xl: "auto" }}>
							<VStack spacing={2}>
								<Text color="gray.400" fontSize="md">
									Chưa có dịch vụ nào
								</Text>
								<Text color="gray.400" fontSize="sm">
									Chọn dịch vụ từ danh sách bên phải
								</Text>
							</VStack>
						</Flex>
					) : (
						<>
							<Box flex={{ base: "none", xl: "1" }} overflowY={{ base: 'visible', xl: 'auto' }} p={{ base: 2, md: 4 }}>
								<VStack align="stretch" spacing={{ base: 2, md: 3 }}>
									{activeTab.selectedServices.map((item) => (
										<Card key={item.id} size="sm" border="1px solid" borderColor="gray.200">
											<CardBody p={3}>
												<Flex gap={3} align="flex-start">
													<Flex w="44px" h="44px" borderRadius="full" bg="blue.50" align="center" justify="center" flexShrink={0}>
														<FiPackage size={22} color={palette.blue[500]} />
													</Flex>
													<VStack align="stretch" spacing={2} flex="1" minW={0}>
														<HStack justify="space-between" align="flex-start" spacing={2}>
															<VStack align="start" spacing={0} minW={0}>
																<Text fontSize="sm" fontWeight="bold" color="gray.800" noOfLines={1}>
																	{item.service.name}
																</Text>
																<Text fontSize="xs" color="gray.500" noOfLines={1}>
																	Mã: {item.service.defaultCode || '—'} • {item.service.isWeightBased ? 'Theo cân' : 'Theo sản phẩm'}
																</Text>
															</VStack>
															<IconButton
																aria-label="Xóa"
																icon={<FiTrash2 />}
																size="xs"
																colorScheme="red"
																variant="ghost"
																onClick={() => handleRemoveService(item.id)}
																_focus={{ boxShadow: 'none', outline: 'none' }}
															/>
														</HStack>
														<Flex direction={{ base: 'column', sm: 'row' }} gap={{ base: 2, sm: 4 }} align="flex-start" w="full" mt={2}>
															{/* Hiển thị số lượng hoặc số kg tùy theo dịch vụ có tính theo kg không */}
															{item.service.isWeightBased ? (
																<VStack spacing={1} align="start" w={{ base: 'full', sm: 'auto' }}>
																	<Text fontSize="xs" color="gray.500">
																		Số kg:
																	</Text>																	<Input
																		type="number"
																		size="md"
																		value={item.weightInKg !== undefined ? item.weightInKg : ''}
																		onChange={(e) => {
																			const value = parseFloat(e.target.value);
																			if (!isNaN(value)) {
																				handleUpdateWeightInKg(item.id, value);
																			} else if (e.target.value === '') {
																				handleUpdateWeightInKg(item.id, 0);
																			}
																		}}
																		onBlur={(e) => {
																			const value = parseFloat(e.target.value);
																			if (isNaN(value) || value < 0) {
																				handleUpdateWeightInKg(item.id, 0);
																			}
																		}}
																		placeholder="Nhập kg"
																		min={0}
																		step={0.1}
																		w="100px"
																		fontSize="sm"
																		_focus={{ boxShadow: 'none', outline: 'none', borderColor: 'blue.500' }}
																	/>
																	<Text fontSize="xs" color="orange.400">
																		Để trống nếu cân sau
																	</Text>
																</VStack>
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
																		onClick={() => handleUpdateQuantity(item.id, item.quantity - 1)}
																		_focus={{ boxShadow: 'none', outline: 'none' }}
																	>
																		<Text fontSize="md">-</Text>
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
																		onClick={() => handleUpdateQuantity(item.id, item.quantity + 1)}
																		_focus={{ boxShadow: 'none', outline: 'none' }}
																	>
																		<Text fontSize="md">+</Text>
																	</IconButton>
																</HStack>
															)}
															<VStack spacing={1} align="start" flex="1" w="full">
																<Box w="full">
																<Text fontSize="xs" color="gray.500" minW="50px" mb={1}>
																		Giá:
																	</Text>
																<Flex gap={1} align="center" w="full">
																<Input
																		type="text"
																		size="md"
																		value={formatPriceInput(item.customPrice !== undefined ? item.customPrice : item.service.unitPrice)}
																		onChange={(e) => {
																			const newPrice = parsePriceInput(e.target.value);
																			if (!isNaN(newPrice) && newPrice >= 0) {
																				handleUpdatePrice(item.id, newPrice);
																			}
																		}}
																		onBlur={(e) => {
																			const newPrice = parsePriceInput(e.target.value);
																			if (isNaN(newPrice) || newPrice < 0) {
																				// Reset về giá gốc nếu giá không hợp lệ
																				handleUpdatePrice(item.id, item.service.unitPrice);
																			}
																		}}
																		className="min-h-[30px]"
																		fontSize="md"
																		textAlign="right"
																		_focus={{ boxShadow: 'none', outline: 'none', borderColor: 'blue.500' }}
																	/>
																	<Text fontSize="md" color="gray.500">
																		đ
																	</Text>
																</Flex>
																</Box>	
																{item.customPrice !== undefined && item.customPrice !== item.service.unitPrice && (
																	<Text fontSize="xs" color="gray.400" fontStyle="italic" mt={1}>
																		Giá gốc: {item.service.unitPrice.toLocaleString('vi-VN')} đ
																	</Text>
																)}										
															</VStack>
														</Flex>
														<VStack spacing={1} align="start" w="100%">
															<Text fontSize="xs" color="gray.500">
																Tổng tiền:
															</Text>
															<HStack spacing={1} align="center" w="100%">
																<Input
																	type="text"
																	size="md"
																	value={isUnweighed(item) ? '' : formatPriceInput(getServiceTotal(item))}
																	placeholder="Chưa cân"
																	onChange={(e) => {
																		const newTotal = parsePriceInput(e.target.value);
																		if (!isNaN(newTotal) && newTotal >= 0) {
																			handleUpdateTotalPrice(item.id, newTotal);
																		}
																	}}
																	onBlur={(e) => {
																		const newTotal = parsePriceInput(e.target.value);
																		if (isNaN(newTotal) || newTotal < 0) {
																			// Không làm gì, để giá hiện tại
																		}
																	}}
																	fontSize="sm"
																	fontWeight="bold"
																	color="blue.600"
																	textAlign="right"
																	_focus={{ boxShadow: 'none', outline: 'none', borderColor: 'blue.500' }}
																/>
																<Text fontSize="sm" fontWeight="bold" color="blue.600">
																	đ
																</Text>
															</HStack>
														</VStack>
													</VStack>
												</Flex>
											</CardBody>
										</Card>
									))}
								</VStack>
							</Box>

							<Box p={{ base: 3, md: 4 }} borderTop="1px solid" borderColor="gray.200" bg="gray.50">
								<VStack align="stretch" spacing={3}>
									<Box>
										<HStack spacing={1} mb={1}>
											<FiEdit3 size={13} color={palette.slate[500]} />
											<Text fontSize="sm" color="gray.600">
												Ghi chú đơn hàng
											</Text>
										</HStack>
										<Textarea
											value={activeTab.orderNotes}
											onChange={(e) => updateTab(activeTabId, { orderNotes: e.target.value })}
											placeholder="Nhập ghi chú"
											size="sm"
											rows={2}
											maxLength={200}
											_focus={{ boxShadow: 'none', outline: 'none', borderColor: 'blue.500' }}
										/>
										<Text fontSize="xs" color="gray.400" textAlign="right" mt={1}>
											{activeTab.orderNotes.length}/200
										</Text>
									</Box>
									<Flex justify="space-between" align="center" bg="blue.50" borderRadius="md" px={3} py={2}>
										<Text fontSize="sm" color="gray.600">
											Tổng tiền
										</Text>
										<Text fontSize="xl" fontWeight="bold" color="green.600">
											{formatCurrency(totalAmount)}
										</Text>
									</Flex>
								</VStack>
							</Box>
						</>
					)}
				</Box>

				{/* Resize Handle */}
				<Box
					display={{ base: 'none', xl: 'flex' }}
					w="8px"
					cursor="col-resize"
					bg="gray.200"
					transition="background-color 0.2s"
					onMouseDown={handleMouseDown}
					position="relative"
					flexShrink={0}
					zIndex={10}
					ml={4}
					mr={4}
					alignItems="center"
					justifyContent="center"
					_hover={{
						bg: 'blue.400',
					}}
				>
					<Box
						w="2px"
						h="40px"
						bg="gray.400"
						borderRadius="full"
						transition="background-color 0.2s"
						_groupHover={{ bg: 'white' }}
					/>
				</Box>

				{/* Right Column - Customer Selection and Available Services */}
				<Box
					flex="1"
					minW={{ base: '100%', xl: '200px' }}
					className="bg-white rounded-lg flex flex-col shadow-sm"
					overflow={{ base: 'visible', xl: 'hidden' }}
					border={{ base: '1px solid', xl: 'none' }}
					borderColor="gray.200"
				>
					{/* Customer Selection Section */}
					<Box p={{ base: 3, md: 4 }} borderBottom="1px solid" borderColor="gray.200" bg="gray.50">
						<HStack spacing={2} mb={2}>
							<FaUser color={palette.blue[500]} />
							<Text fontSize="sm" fontWeight="semibold" color="gray.700">
								Khách hàng
							</Text>
						</HStack>
						<Flex direction="row" gap={{ base: 2, md: 3 }} align="center">
							{!activeTab.selectedCustomer ? (
								<Box position="relative" ref={customerDropdownRef} flex="1">
									<SearchInput
										value={activeTab.customerSearch}
										onChange={(value) => updateTab(activeTabId, { customerSearch: value })}
										onFocus={handleCustomerSearchFocus}
										onBlur={handleCustomerSearchBlur}
										placeholder="Tìm khách hàng..."
										debounceMs={300}
									/>
									{/* Customer Dropdown */}
									{showCustomerDropdown && customers.length > 0 && (
										<Box
											position="absolute"
											top="100%"
											left={0}
											right={0}
											mt={1}
											bg="white"
											border="1px solid"
											borderColor="gray.200"
											borderRadius="md"
											boxShadow="lg"
											zIndex={1000}
											maxH="300px"
											overflowY="auto"
										>
											{customers.map((customer) => (
												<Box
													key={customer.id}
													p={3}
													cursor="pointer"
													_hover={{ bg: 'blue.50' }}
													onClick={() => handleSelectCustomer(customer)}
													borderBottom="1px solid"
													borderColor="gray.100"
													_last={{ borderBottom: 'none' }}
												>
													<VStack align="start" spacing={1}>
														<HStack>
															<Text fontWeight="semibold" fontSize="sm">
																{customer.displayName || `[${customer.ref}] ${customer.name}`}
															</Text>
														</HStack>
														<Text fontSize="xs" color="gray.600">
															📞 {customer.phone}
														</Text>
													</VStack>
												</Box>
											))}
										</Box>
									)}
									{showCustomerDropdown && !loadingCustomers && customers.length === 0 && activeTab.customerSearch.trim().length > 0 && (
										<Box
											position="absolute"
											top="100%"
											left={0}
											right={0}
											mt={1}
											p={3}
											bg="white"
											border="1px solid"
											borderColor="gray.200"
											borderRadius="md"
											boxShadow="lg"
											zIndex={1000}
										>
											<Text fontSize="sm" color="gray.500" mb={2}>
												Không tìm thấy khách hàng phù hợp.
											</Text>
											<Button
												size="sm"
												colorScheme="blue"
												leftIcon={<FiPlus />}
												onClick={openQuickCreateFromSearch}
												w="100%"
												_focus={{ boxShadow: 'none', outline: 'none' }}
											>
												Tạo nhanh: "{activeTab.customerSearch.trim()}"
											</Button>
										</Box>
									)}
									{showCustomerDropdown && loadingCustomers && (
										<Box position="absolute" top="100%" left={0} right={0} mt={1} p={2} bg="white" border="1px solid" borderColor="gray.200" borderRadius="md" boxShadow="lg" zIndex={1000}>
											<Flex justify="center" align="center" p={2}>
												<Spinner size="sm" />
											</Flex>
										</Box>
									)}
								</Box>
							) : (
								<Flex flex="1" align="center" gap={3} bg="blue.50" border="1px solid" borderColor="blue.200" borderRadius="md" px={3} py={2} minW={0}>
									<Avatar size="sm" name={activeTab.selectedCustomer.name} bg="blue.500" icon={<FaUser />} />
									<VStack align="start" spacing={0} flex="1" minW={0}>
										<Text fontSize="sm" fontWeight="semibold" color="gray.800" noOfLines={1}>
											{activeTab.selectedCustomer.name}
										</Text>
										<Text fontSize="xs" color="gray.600">
											{activeTab.selectedCustomer.phone}
										</Text>
									</VStack>
									<IconButton
										aria-label="Đóng"
										icon={<FiX />}
										size="sm"
										variant="ghost"
										onClick={() => {
											updateTab(activeTabId, {
												selectedCustomer: null,
												customerSearch: '',
											});
										}}
										_focus={{ boxShadow: 'none', outline: 'none' }}
									/>
								</Flex>
							)}
							<Button
								leftIcon={<FiPlus />}
								aria-label="Thêm khách hàng mới"
								iconSpacing={{ base: 0, md: 2 }}
								colorScheme="blue"
								size={{ base: "md", md: "sm" }}
								variant="outline"
								onClick={onCreateCustomerOpen}
								_focus={{ boxShadow: 'none', outline: 'none' }}
								flexShrink={0}
								whiteSpace="nowrap"
							>
								<Text as="span" display={{ base: 'none', md: 'inline' }}>Thêm khách hàng mới</Text>
							</Button>
						</Flex>
					</Box>

					{/* Services Grid Section */}
					<Box flex={{ base: "none", xl: "1" }} overflowY={{ base: 'visible', xl: 'auto' }} p={{ base: 3, md: 4 }}>
						{loadingServices ? (
							<Flex justify="center" align="center" h={{ base: "200px", xl: "full" }}>
								<Spinner />
							</Flex>
						) : (
							<>
								<Box mb={3}>
									<SearchInput
										value={serviceSearch}
										onChange={setServiceSearch}
										placeholder="Tìm dịch vụ..."
										debounceMs={300}
									/>
								</Box>
								{/* Chip phân loại dịch vụ — nạp từ Loại dịch vụ do người dùng CRUD */}
								<Flex gap={2} mb={4} wrap="wrap">
									{[
										{ key: 'all', label: 'Tất cả', icon: <FiGrid size={13} /> },
										...serviceCategories.map((c) => ({ key: c.id, label: c.name, icon: <FiTag size={13} /> })),
										{ key: 'none', label: 'Chưa phân loại', icon: <FiMoreHorizontal size={13} /> },
									].map((c) => (
										<Button
											key={c.key}
											size="sm"
											borderRadius="full"
											leftIcon={c.icon}
											variant={serviceCategory === c.key ? 'solid' : 'outline'}
											colorScheme={serviceCategory === c.key ? 'blue' : 'gray'}
											onClick={() => handleSelectCategory(c.key)}
											_focus={{ boxShadow: 'none', outline: 'none' }}
										>
											{c.label}
										</Button>
									))}
								</Flex>
								{paginatedServices.length === 0 ? (
									<Flex justify="center" align="center" h="200px">
										<Text color="gray.400">Không tìm thấy dịch vụ nào</Text>
									</Flex>
								) : (
									<>
										<SimpleGrid columns={{ base: 1, sm: 2, md: 3 }} spacing={3}>
											{paginatedServices.map((service) => {
												const isSelected = selectedServiceIds.has(service.id);
												// Chú thích cấu hình tối thiểu (kg/tiền) — chỉ hiện khi dịch vụ theo kg có cấu hình
												const minParts: string[] = [];
												if (service.isWeightBased) {
													if (service.minimumWeight && service.minimumWeight > 0) minParts.push(`tối thiểu ${service.minimumWeight}kg`);
													if (service.minimumPrice != null) minParts.push(formatCurrency(service.minimumPrice));
												}
												const minNote = minParts.join(' / ');
												return (
													<Card
														key={service.id}
														cursor="pointer"
														_hover={{ borderColor: 'blue.500' }}
														transition="all 0.15s"
														border="1px solid"
														borderColor={isSelected ? 'blue.500' : 'gray.200'}
														bg={isSelected ? 'blue.50' : 'white'}
														onClick={() => handleAddService(service)}
													>
														<CardBody p={3}>
															<Flex align="center" gap={3}>
																<Flex w="44px" h="44px" borderRadius="full" bg="blue.50" align="center" justify="center" flexShrink={0}>
																	<FiPackage size={22} color={palette.blue[500]} />
																</Flex>
																<VStack align="start" spacing={0} flex="1" minW={0}>
																	<Text fontSize="sm" fontWeight="bold" color="gray.800" noOfLines={1} w="full">
																		{service.name}
																	</Text>
																	<Text fontSize="sm" fontWeight="bold" color="blue.600" noOfLines={1}>
																		{formatCurrency(service.unitPrice)}
																		<Text as="span" fontSize="xs" fontWeight="normal" color="gray.400">
																			{' '}/ {service.unitOfMeasure}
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
																	alignSelf="flex-start"
																	flexShrink={0}
																/>
															</Flex>
														</CardBody>
													</Card>
												);
											})}
										</SimpleGrid>

										{/* Pagination */}
										{totalPages > 1 && (
											<Flex justify="center" align="center" mt={6} gap={2}>
												<Button
													size="sm"
													variant="outline"
													isDisabled={currentPage === 1}
													onClick={() => setCurrentPage(currentPage - 1)}
													_focus={{ boxShadow: 'none', outline: 'none' }}
												>
													‹
												</Button>
												<Text fontSize="sm" color="gray.600" px={3}>
													{currentPage} / {totalPages}
												</Text>
												<Button
													size="sm"
													variant="outline"
													isDisabled={currentPage === totalPages}
													onClick={() => setCurrentPage(currentPage + 1)}
													_focus={{ boxShadow: 'none', outline: 'none' }}
												>
													›
												</Button>
											</Flex>
										)}
									</>
								)}
							</>
						)}
					</Box>

					{/* Order Bar — tổng tiền + nút tạo đơn */}
					<Box p={{ base: 3, md: 4 }} borderTop="1px solid" borderColor="gray.200" bg="white">
						<Flex align="center" gap={{ base: 2, md: 4 }}>
							<Flex flex={{ base: '1', md: '0 0 auto' }} justify={{ base: 'space-between', md: 'center' }} align="center" gap={3} px={{ base: 1, md: 3 }}>
								<Text fontSize="sm" color="gray.600" whiteSpace="nowrap">
									Tổng tiền
								</Text>
								<Text fontSize="xl" fontWeight="bold" color="green.600" whiteSpace="nowrap">
									{formatCurrency(totalAmount)}
								</Text>
							</Flex>
							<Button
								w={{ base: 'auto', md: '40%' }}
								colorScheme="blue"
								size={{ base: "md", md: "lg" }}
								leftIcon={<FiCheck />}
								aria-label="Tạo đơn hàng"
								iconSpacing={{ base: 0, md: 2 }}
								isDisabled={activeTab.selectedServices.length === 0 || !activeTab.selectedCustomer || isCreating}
								isLoading={isCreating}
								onClick={handleCreateOrder}
								_focus={{ boxShadow: 'none', outline: 'none' }}
							>
								<Text as="span" display={{ base: 'none', md: 'inline' }}>Tạo đơn hàng (Ctrl + Enter)</Text>
							</Button>
						</Flex>
					</Box>
				</Box>
			</Flex>

			{/* Modal Tạo khách hàng mới */}
			<Modal isOpen={isCreateCustomerOpen} onClose={onCreateCustomerClose} size={{ base: "sm", md: "md" }} isCentered>
				<ModalOverlay />
				<ModalContent>
					<ModalHeader>Thêm khách hàng mới</ModalHeader>
					<ModalCloseButton />
					<ModalBody>
						<Stack spacing={4}>
							<Flex gap={3} align="flex-end">
								<FormControl isRequired flex={1}>
									<FormLabel>Tên khách hàng</FormLabel>
									<Input
										value={newCustomerForm.name}
										onChange={(e) => setNewCustomerForm({ ...newCustomerForm, name: e.target.value })}
										placeholder="Nhập tên khách hàng"
										_focus={{ boxShadow: 'none', outline: 'none', borderColor: 'blue.500' }}
									/>
								</FormControl>
								<FormControl isRequired w="130px" flexShrink={0}>
									<FormLabel whiteSpace="nowrap">3 số cuối SĐT</FormLabel>
									<Input
										value={newCustomerForm.phoneLastThreeDigits ?? ''}
										onChange={(e) => {
											const value = e.target.value.replace(/[^\d]/g, '').slice(0, 3);
											setNewCustomerForm({ ...newCustomerForm, phoneLastThreeDigits: value });
										}}
										maxLength={3}
										placeholder="Nhập 3 số cuối SĐT"
										_focus={{ boxShadow: 'none', outline: 'none', borderColor: 'blue.500' }}
									/>
								</FormControl>
							</Flex>
							<FormControl>
								<FormLabel>SĐT</FormLabel>
								<Input
									value={newCustomerForm.phone}
									onChange={(e) => handleNewCustomerPhoneChange(e.target.value)}
									placeholder="Nhập SĐT"
									_focus={{ boxShadow: 'none', outline: 'none', borderColor: 'blue.500' }}
								/>
							</FormControl>
							<FormControl>
								<FormLabel>Địa chỉ</FormLabel>
								<Input
									value={newCustomerForm.address ?? ''}
									onChange={(e) => setNewCustomerForm({ ...newCustomerForm, address: e.target.value })}
									placeholder="Nhập địa chỉ"
									_focus={{ boxShadow: 'none', outline: 'none', borderColor: 'blue.500' }}
								/>
							</FormControl>
						</Stack>
					</ModalBody>
					<ModalFooter>
						<Button
							variant="ghost"
							mr={3}
							onClick={onCreateCustomerClose}
							_focus={{ boxShadow: 'none', outline: 'none' }}
						>
							Hủy
						</Button>
						<Button
							colorScheme="green"
							onClick={handleCreateCustomer}
							isLoading={creatingCustomer}
							loadingText="Đang tạo..."
							_focus={{ boxShadow: 'none', outline: 'none' }}
						>
							Tạo khách hàng
						</Button>
					</ModalFooter>
				</ModalContent>
			</Modal>
		</Box>
	);
};

export default OrderCreate;
