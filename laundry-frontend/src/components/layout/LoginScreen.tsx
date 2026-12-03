import React, { useState } from 'react';
import {
	Alert,
	AlertDescription,
	AlertIcon,
	Box,
	Button,
	Flex,
	FormControl,
	FormLabel,
	Heading,
	HStack,
	Icon,
	IconButton,
	Input,
	InputGroup,
	InputRightElement,
	Text,
	VStack,
} from '@chakra-ui/react';
import { FiCheckCircle, FiDroplet, FiEye, FiEyeOff, FiLock, FiMail } from 'react-icons/fi';
import { useNavigate } from 'react-router-dom';
import { useAuthStore } from '../../store/auth';

type Area = 'app' | 'admin';

const COPY: Record<
	Area,
	{
		eyebrow: string;
		title: string;
		subtitle: string;
		submit: string;
		heroTitle: string;
		heroText: string;
		benefits: string[];
		forbidden: string;
	}
> = {
	app: {
		eyebrow: 'Đăng nhập cửa hàng',
		title: 'Đăng nhập',
		subtitle: 'Dành cho chủ cửa hàng và nhân viên.',
		submit: 'Đăng nhập',
		heroTitle: 'Quản lý tiệm giặt của bạn, gọn gàng.',
		heroText: 'Đơn hàng, khách hàng, dịch vụ và doanh thu — tất cả trong một nơi.',
		benefits: [
			'Tạo đơn và cập nhật trạng thái trong vài giây',
			'Theo dõi công nợ và lịch sử thanh toán',
			'Báo cáo doanh thu, xuất Excel khi cần',
		],
		forbidden: 'Tài khoản quản trị không thể đăng nhập tại đây. Vui lòng dùng trang đăng nhập quản trị.',
	},
	admin: {
		eyebrow: 'Quản trị hệ thống',
		title: 'Đăng nhập quản trị',
		subtitle: 'Dành riêng cho quản trị viên KLaundry.',
		submit: 'Đăng nhập',
		heroTitle: 'KLaundry Control',
		heroText: 'Quản lý danh sách cửa hàng và trạng thái hoạt động trên toàn hệ thống.',
		benefits: ['Tạo và cập nhật cửa hàng', 'Theo dõi trạng thái hoạt động', 'Phân quyền theo từng cửa hàng'],
		forbidden: 'Tài khoản cửa hàng không thể đăng nhập tại đây. Vui lòng dùng trang đăng nhập cửa hàng.',
	},
};

const LoginScreen: React.FC<{ area: Area }> = ({ area }) => {
	const navigate = useNavigate();
	const login = useAuthStore((state) => state.login);
	const copy = COPY[area];

	const [email, setEmail] = useState('');
	const [password, setPassword] = useState('');
	const [showPassword, setShowPassword] = useState(false);
	const [isLoading, setIsLoading] = useState(false);
	const [error, setError] = useState<string | null>(null);

	const handleSubmit = async (e: React.FormEvent) => {
		e.preventDefault();
		setError(null);
		setIsLoading(true);

		try {
			await login(email.trim(), password, area);
			navigate(area === 'admin' ? '/admin/companies' : '/app/dashboard', { replace: true });
		} catch (err: unknown) {
			const status = (err as { response?: { status?: number; data?: { message?: string } } })?.response?.status;
			const message = (err as { response?: { data?: { message?: string } } })?.response?.data?.message;

			if (status === 403) {
				setError(copy.forbidden);
			} else if (status === 401) {
				setError('Email hoặc mật khẩu không đúng.');
			} else {
				setError(message || 'Không thể đăng nhập. Vui lòng kiểm tra kết nối và thử lại.');
			}
		} finally {
			setIsLoading(false);
		}
	};

	return (
		<Flex minH="100vh" bg="gray.50">
			{/* Brand panel — desktop only */}
			<Flex
				display={{ base: 'none', lg: 'flex' }}
				direction="column"
				justify="space-between"
				w="44%"
				maxW="560px"
				bg="gray.900"
				color="white"
				p={12}
			>
				<HStack spacing={3}>
					<Flex align="center" justify="center" w={10} h={10} borderRadius="lg" bg="blue.600">
						<Icon as={FiDroplet} boxSize={5} />
					</Flex>
					<Box>
						<Text fontWeight={700} fontSize="lg" letterSpacing="-0.01em">
							KLaundry
						</Text>
						<Text fontSize="xs" color="gray.400">
							Quản lý tiệm giặt ủi
						</Text>
					</Box>
				</HStack>

				<Box>
					<Heading size="lg" color="white" lineHeight="1.25" letterSpacing="-0.02em">
						{copy.heroTitle}
					</Heading>
					<Text mt={4} color="gray.400" fontSize="md" maxW="md">
						{copy.heroText}
					</Text>
					<VStack align="flex-start" spacing={3} mt={8}>
						{copy.benefits.map((benefit) => (
							<HStack key={benefit} spacing={3} align="flex-start">
								<Icon as={FiCheckCircle} color="blue.400" boxSize={5} mt="2px" />
								<Text fontSize="sm" color="gray.300">
									{benefit}
								</Text>
							</HStack>
						))}
					</VStack>
				</Box>

				<Text fontSize="xs" color="gray.500">
					© {new Date().getFullYear()} KLaundry
				</Text>
			</Flex>

			{/* Form panel */}
			<Flex flex="1" align="center" justify="center" px={{ base: 5, md: 8 }} py={10}>
				<Box w="100%" maxW="400px">
					{/* Brand — mobile only */}
					<HStack spacing={3} mb={8} display={{ base: 'flex', lg: 'none' }}>
						<Flex align="center" justify="center" w={9} h={9} borderRadius="lg" bg="blue.600" color="white">
							<Icon as={FiDroplet} boxSize={5} />
						</Flex>
						<Text fontWeight={700} fontSize="lg" color="gray.900">
							KLaundry
						</Text>
					</HStack>

					<Text fontSize="sm" fontWeight={600} color="blue.600" mb={1}>
						{copy.eyebrow}
					</Text>
					<Heading size="md" fontSize="2xl" color="gray.900">
						{copy.title}
					</Heading>
					<Text mt={1} mb={6} fontSize="sm" color="gray.500">
						{copy.subtitle}
					</Text>

					<form onSubmit={handleSubmit} noValidate>
						{error && (
							<Alert status="error" borderRadius="md" mb={4} fontSize="sm" alignItems="flex-start">
								<AlertIcon mt="2px" />
								<AlertDescription>{error}</AlertDescription>
							</Alert>
						)}

						<FormControl isRequired mb={4}>
							<FormLabel>Email</FormLabel>
							<InputGroup>
								<Input
									type="email"
									value={email}
									onChange={(e) => setEmail(e.target.value)}
									placeholder="ten@cuahang.vn"
									autoComplete="username"
									autoFocus
									pl={10}
									size="lg"
									isInvalid={!!error}
								/>
								<Box position="absolute" left={3} top="50%" transform="translateY(-50%)" color="gray.400">
									<Icon as={FiMail} />
								</Box>
							</InputGroup>
						</FormControl>

						<FormControl isRequired mb={6}>
							<FormLabel>Mật khẩu</FormLabel>
							<InputGroup>
								<Input
									type={showPassword ? 'text' : 'password'}
									value={password}
									onChange={(e) => setPassword(e.target.value)}
									placeholder="Nhập mật khẩu"
									autoComplete="current-password"
									pl={10}
									pr={10}
									size="lg"
									isInvalid={!!error}
								/>
								<Box position="absolute" left={3} top="50%" transform="translateY(-50%)" color="gray.400">
									<Icon as={FiLock} />
								</Box>
								<InputRightElement h="12">
									<IconButton
										aria-label={showPassword ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
										icon={<Icon as={showPassword ? FiEyeOff : FiEye} />}
										variant="ghost"
										size="sm"
										color="gray.500"
										onClick={() => setShowPassword((v) => !v)}
									/>
								</InputRightElement>
							</InputGroup>
						</FormControl>

						<Button type="submit" colorScheme="blue" w="100%" size="lg" isLoading={isLoading} loadingText="Đang đăng nhập…">
							{copy.submit}
						</Button>
					</form>

					<Text mt={8} fontSize="xs" color="gray.400" textAlign="center">
						Bằng việc đăng nhập, bạn đồng ý tuân thủ quy định sử dụng của KLaundry.
					</Text>
				</Box>
			</Flex>
		</Flex>
	);
};

export default LoginScreen;
