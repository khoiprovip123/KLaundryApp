import React, { Suspense, useState } from 'react';
import {
	Avatar,
	Box,
	Drawer,
	DrawerBody,
	DrawerCloseButton,
	DrawerContent,
	DrawerOverlay,
	Flex,
	HStack,
	Icon,
	IconButton,
	Spinner,
	Text,
	useDisclosure,
	VStack,
} from '@chakra-ui/react';
import { Link, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { FiChevronDown, FiDroplet, FiLogOut, FiMenu } from 'react-icons/fi';
import type { IconType } from 'react-icons';
import ProfileModal from '../ProfileModal';

export type NavItem = {
	label: string;
	path: string;
	icon: IconType;
	/** Menu con — có thì render dạng nhóm có sổ xuống. */
	children?: { label: string; path: string }[];
};

type AppShellProps = {
	/** Filtered navigation items for the current user. */
	nav: NavItem[];
	/** Small line under the product name — company name or area label. */
	brandSubtitle?: string;
	userName?: string;
	userRoleLabel?: string;
	homePath: string;
	onLogout: () => void;
};

const isActivePath = (pathname: string, path: string) =>
	pathname === path || pathname.startsWith(`${path}/`);

/** Spinner chỉ trong vùng nội dung, giữ nguyên chiều cao tối thiểu của trang. */
const PageLoading: React.FC = () => (
	<Box display="flex" justifyContent="center" alignItems="center" minH="50vh" w="100%">
		<Spinner size="xl" thickness="3px" color="blue.600" emptyColor="gray.200" />
	</Box>
);

const NavItemLink: React.FC<{ item: NavItem; onNavigate?: () => void }> = ({ item, onNavigate }) => {
	const { pathname } = useLocation();
	const isActive = isActivePath(pathname, item.path);

	return (
		<Link to={item.path} onClick={onNavigate} style={{ textDecoration: 'none' }}>
			<Box
				display="flex"
				alignItems="center"
				gap={3}
				px={3}
				py={2.5}
				borderRadius="md"
				fontWeight={isActive ? 600 : 500}
				fontSize="sm"
				color={isActive ? 'blue.700' : 'gray.600'}
				bg={isActive ? 'blue.50' : 'transparent'}
				position="relative"
				transition="background-color .15s ease, color .15s ease"
				_hover={{ bg: isActive ? 'blue.50' : 'gray.100', color: isActive ? 'blue.700' : 'gray.900' }}
				sx={
					isActive
						? { '&::before': { content: '""', position: 'absolute', left: 0, top: '20%', height: '60%', width: '3px', borderRadius: 'full', bg: 'blue.600' } }
						: undefined
				}
			>
				<Icon as={item.icon} boxSize={5} flexShrink={0} color={isActive ? 'blue.600' : 'gray.400'} />
				<Text noOfLines={1}>{item.label}</Text>
			</Box>
		</Link>
	);
};

const Brand: React.FC<{ subtitle?: string }> = ({ subtitle }) => (
	<HStack spacing={3} px={2} py={1}>
		<Flex
			align="center"
			justify="center"
			w={9}
			h={9}
			borderRadius="lg"
			bg="blue.600"
			color="white"
			flexShrink={0}
		>
			<Icon as={FiDroplet} boxSize={5} />
		</Flex>
		<Box minW={0}>
			<Text fontWeight={700} fontSize="md" color="gray.900" lineHeight="1.2" letterSpacing="-0.01em">
				KLaundry
			</Text>
			{subtitle && (
				<Text fontSize="xs" color="gray.500" noOfLines={1}>
					{subtitle}
				</Text>
			)}
		</Box>
	</HStack>
);

const UserBlock: React.FC<{
	userName?: string;
	userRoleLabel?: string;
	onLogout: () => void;
	onProfile?: () => void;
}> = ({ userName, userRoleLabel, onLogout, onProfile }) => (
	<HStack spacing={3} px={2} py={2} borderRadius="md" _hover={{ bg: 'gray.100' }}>
		<Box
			as="button"
			display="flex"
			alignItems="center"
			gap={3}
			minW={0}
			flex={1}
			textAlign="left"
			cursor="pointer"
			onClick={onProfile}
			title="Xem hồ sơ & đổi mật khẩu"
		>
			<Avatar size="sm" name={userName} bg="blue.100" color="blue.700" fontWeight={600} flexShrink={0} />
			<Box minW={0}>
				<Text fontSize="sm" fontWeight={600} color="gray.800" noOfLines={1}>
					{userName || 'Người dùng'}
				</Text>
				{userRoleLabel && (
					<Text fontSize="xs" color="gray.500" noOfLines={1}>
						{userRoleLabel}
					</Text>
				)}
			</Box>
		</Box>
		<IconButton
			aria-label="Đăng xuất"
			icon={<FiLogOut />}
			size="sm"
			variant="ghost"
			color="gray.500"
			_hover={{ bg: 'red.50', color: 'red.600' }}
			onClick={onLogout}
			flexShrink={0}
		/>
	</HStack>
);

/**
 * Nhóm menu có sổ xuống. Bấm vào header: điều hướng tới trang gốc + mở sổ;
 * bấm lần nữa khi đang mở thì thu gọn. Mặc định mở nếu đang đứng ở trang con.
 */
const NavItemGroup: React.FC<{ item: NavItem; onNavigate?: () => void }> = ({ item, onNavigate }) => {
	const { pathname } = useLocation();
	const navigate = useNavigate();
	const [open, setOpen] = useState(() => isActivePath(pathname, item.path));

	const active = isActivePath(pathname, item.path);
	const children = item.children ?? [];

	return (
		<Box>
			<Box
				as="button"
				onClick={() => {
					setOpen((o) => !o);
					if (!active) navigate(item.path);
				}}
				w="100%"
				textAlign="left"
				display="flex"
				alignItems="center"
				gap={3}
				px={3}
				py={2.5}
				borderRadius="md"
				fontWeight={active ? 600 : 500}
				fontSize="sm"
				color={active ? 'blue.700' : 'gray.600'}
				bg={active ? 'blue.50' : 'transparent'}
				transition="background-color .15s ease, color .15s ease"
				_hover={{ bg: active ? 'blue.50' : 'gray.100', color: active ? 'blue.700' : 'gray.900' }}
				sx={
					active
						? { '&::before': { content: '""', position: 'absolute', left: 0, top: '20%', height: '60%', width: '3px', borderRadius: 'full', bg: 'blue.600' } }
						: undefined
				}
				position="relative"
			>
				<Icon as={item.icon} boxSize={5} flexShrink={0} color={active ? 'blue.600' : 'gray.400'} />
				<Text noOfLines={1} flex={1}>
					{item.label}
				</Text>
				<Icon
					as={FiChevronDown}
					boxSize={4}
					flexShrink={0}
					color="gray.400"
					transition="transform .15s ease"
					transform={open ? 'rotate(180deg)' : undefined}
				/>
			</Box>
			{open && (
				<VStack as="ul" align="stretch" spacing={0} mt={1} mb={1} listStyleType="none">
					{children.map((child) => {
						// So khớp chính xác: child là trang lá — startsWith sẽ làm
						// "Tổng quan" (/app/reports) dính active cả ở /app/reports/day.
						const childActive = pathname === child.path;
						return (
							<li key={child.path}>
								<Link to={child.path} onClick={onNavigate} style={{ textDecoration: 'none' }}>
									<Box
										display="flex"
										alignItems="center"
										pl={12}
										pr={3}
										py={2}
										borderRadius="md"
										fontSize="sm"
										fontWeight={childActive ? 600 : 400}
										color={childActive ? 'blue.700' : 'gray.500'}
										bg={childActive ? 'blue.50' : 'transparent'}
										transition="background-color .15s ease"
										_hover={{ bg: childActive ? 'blue.50' : 'gray.100', color: childActive ? 'blue.700' : 'gray.800' }}
									>
										<Text noOfLines={1}>{child.label}</Text>
									</Box>
								</Link>
							</li>
						);
					})}
				</VStack>
			)}
		</Box>
	);
};

const NavList: React.FC<{ nav: NavItem[]; onNavigate?: () => void }> = ({ nav, onNavigate }) => (
	<VStack as="nav" align="stretch" spacing={1} px={2}>
		{nav.map((item) =>
			item.children?.length ? (
				<NavItemGroup key={item.path} item={item} onNavigate={onNavigate} />
			) : (
				<NavItemLink key={item.path} item={item} onNavigate={onNavigate} />
			)
		)}
	</VStack>
);

/**
 * Responsive application shell: persistent sidebar on laptop+, slide-over drawer on
 * phone/tablet. The page content receives the remaining width and the shared padding.
 */
const AppShell: React.FC<AppShellProps> = ({
	nav,
	brandSubtitle,
	userName,
	userRoleLabel,
	homePath,
	onLogout,
}) => {
	const { isOpen, onOpen, onClose } = useDisclosure();
	const profile = useDisclosure();

	return (
		<Flex minH="100vh" bg="gray.50" align="flex-start">
			{/* Desktop sidebar */}
			<Box
				as="aside"
				display={{ base: 'none', lg: 'flex' }}
				flexDirection="column"
				w="264px"
				flexShrink={0}
				h="100vh"
				position="sticky"
				top={0}
				bg="white"
				borderRight="1px solid"
				borderColor="gray.200"
				px={2}
				py={4}
			>
				<Link to={homePath} style={{ textDecoration: 'none' }} onClick={onClose}>
					<Box mb={6} px={2}>
						<Brand subtitle={brandSubtitle} />
					</Box>
				</Link>
				<Text px={4} mb={2} fontSize="xs" fontWeight={600} letterSpacing="0.08em" color="gray.400" textTransform="uppercase">
					Điều hướng
				</Text>
				<Box flex="1" overflowY="auto">
					<NavList nav={nav} />
				</Box>
				<Box borderTop="1px solid" borderColor="gray.200" pt={2} mt={2}>
					<UserBlock userName={userName} userRoleLabel={userRoleLabel} onLogout={onLogout} onProfile={profile.onOpen} />
				</Box>
			</Box>

			{/* Mobile top bar */}
			<Box flex="1" minW={0} display="flex" flexDirection="column" minH="100vh">
				<Flex
					display={{ base: 'flex', lg: 'none' }}
					position="sticky"
					top={0}
					zIndex={20}
					align="center"
					justify="space-between"
					px={4}
					py={3}
					bg="white"
					borderBottom="1px solid"
					borderColor="gray.200"
				>
					<IconButton
						aria-label="Mở menu"
						icon={<FiMenu size={20} />}
						variant="ghost"
						size="md"
						onClick={onOpen}
					/>
					<Brand subtitle={brandSubtitle} />
					<Box as="button" cursor="pointer" onClick={profile.onOpen} title="Xem hồ sơ & đổi mật khẩu">
						<Avatar size="sm" name={userName} bg="blue.100" color="blue.700" fontWeight={600} />
					</Box>
				</Flex>

				<Box
					as="main"
					flex="1"
					minW={0}
					display="flex"
					flexDirection="column"
					p={{ base: 4, md: 6, xl: 8 }}
					w="100%"
					maxW="1600px"
					mx="auto"
				>
					{/* Suspense boundary tại chỗ: lazy-page load chỉ thay spinner trong vùng
					    nội dung, sidebar/menu không bị unmount như F5 toàn app. */}
					<Suspense fallback={<PageLoading />}>
						<Outlet />
					</Suspense>
				</Box>
			</Box>

			{/* Mobile drawer */}
			<Drawer isOpen={isOpen} placement="left" onClose={onClose} size="xs">
				<DrawerOverlay bg="blackAlpha.400" />
				<DrawerContent>
					<DrawerCloseButton />
					<DrawerBody display="flex" flexDirection="column" px={2} py={4}>
						<Box mb={6} mt={2} px={2}>
							<Brand subtitle={brandSubtitle} />
						</Box>
						<Box flex="1" overflowY="auto">
							<NavList nav={nav} onNavigate={onClose} />
						</Box>
						<Box borderTop="1px solid" borderColor="gray.200" pt={2} mt={2}>
							<UserBlock
								userName={userName}
								userRoleLabel={userRoleLabel}
								onLogout={() => {
									onClose();
									onLogout();
								}}
								onProfile={() => {
									onClose();
									profile.onOpen();
								}}
							/>
						</Box>
					</DrawerBody>
				</DrawerContent>
			</Drawer>

			<ProfileModal isOpen={profile.isOpen} onClose={profile.onClose} userRoleLabel={userRoleLabel} />
		</Flex>
	);
};

export default AppShell;
