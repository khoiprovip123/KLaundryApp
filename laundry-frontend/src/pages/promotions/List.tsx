import React, { useEffect, useState } from 'react';
import {
	Badge,
	Box,
	Button,
	Card,
	Flex,
	HStack,
	IconButton,
	Table,
	TableContainer,
	Tbody,
	Td,
	Text,
	Th,
	Thead,
	Tr,
	useDisclosure,
} from '@chakra-ui/react';
import { AddIcon, EditIcon } from '@chakra-ui/icons';
import { FiInbox, FiPause, FiPlay, FiSettings, FiTrash2 } from 'react-icons/fi';
import { useNavigate } from 'react-router-dom';
import PageHeader from '../../components/ui/PageHeader';
import EmptyState from '../../components/ui/EmptyState';
import SearchInput from '../../components/SearchInput';
import ConfirmModal from '../../components/ConfirmModal';
import { ProtectedButton } from '../../components/ProtectedButton';
import { useToast } from '../../hooks/useToast';
import {
	activatePromotion,
	deletePromotion,
	getPromotions,
	pausePromotion,
	type PromotionDto,
} from '../../api/promotions';
import { Permissions } from '../../constants/permissions';
import LoyaltyProgramModal from './LoyaltyProgramModal';

export const CONDITION_LABELS: Record<string, string> = {
	order_count: 'Số lượt giặt',
	service_usage: 'Số lần dùng dịch vụ',
	spend_amount: 'Chi tiêu tích lũy',
	new_customer: 'Khách mới',
	order_min_value: 'Giá trị đơn tối thiểu',
	day_of_week: 'Ngày trong tuần',
	birthday: 'Tháng sinh nhật',
};

export const REWARD_LABELS: Record<string, string> = {
	percent_off: 'Giảm %',
	fixed_amount_off: 'Giảm tiền cố định',
	free_service: 'Miễn phí dịch vụ',
	points: 'Tặng điểm',
	voucher: 'Voucher',
};

export const STATUS_LABELS: Record<string, { label: string; color: string }> = {
	draft: { label: 'Nháp', color: 'gray' },
	active: { label: 'Đang chạy', color: 'green' },
	paused: { label: 'Tạm dừng', color: 'orange' },
};

const PromotionsList: React.FC = () => {
	const navigate = useNavigate();
	const toast = useToast();
	const [items, setItems] = useState<PromotionDto[]>([]);
	const [keyword, setKeyword] = useState('');
	const [statusFilter, setStatusFilter] = useState('all');
	const [loading, setLoading] = useState(false);
	const [deleteTarget, setDeleteTarget] = useState<PromotionDto | null>(null);
	const { isOpen: isDeleteOpen, onOpen: onDeleteOpen, onClose: onDeleteClose } = useDisclosure();
	const { isOpen: isSettingsOpen, onOpen: onSettingsOpen, onClose: onSettingsClose } = useDisclosure();

	const load = async () => {
		setLoading(true);
		try {
			const res = await getPromotions({ limit: 50, search: keyword || undefined, status: statusFilter });
			setItems(res.items ?? []);
		} catch {
			// handled
		} finally {
			setLoading(false);
		}
	};

	useEffect(() => {
		void load();
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [keyword, statusFilter]);

	const handlePause = async (p: PromotionDto) => {
		try {
			await pausePromotion(p.id);
			toast({ status: 'success', title: `Đã tạm dừng "${p.name}"` });
			await load();
		} catch {
			// handled
		}
	};

	const handleActivate = async (p: PromotionDto) => {
		try {
			await activatePromotion(p.id);
			toast({ status: 'success', title: `Đã kích hoạt "${p.name}"` });
			await load();
		} catch {
			// handled — backend trả lỗi nếu cấu hình chưa đủ
		}
	};

	const handleDelete = async () => {
		if (!deleteTarget) return;
		try {
			await deletePromotion(deleteTarget.id);
			toast({ status: 'success', title: 'Đã xóa chương trình nháp' });
			onDeleteClose();
			setDeleteTarget(null);
			await load();
		} catch {
			// handled
		}
	};

	return (
		<Box w="100%" display="flex" flexDirection="column">
			<PageHeader
				title="Khuyến mãi"
				description="Chương trình khuyến mãi và phần thưởng khách hàng"
				actions={
					<HStack>
						<ProtectedButton permission={Permissions.Loyalty_Adjust} leftIcon={<FiSettings size={16} />} variant="outline" onClick={onSettingsOpen}>
							Tích điểm
						</ProtectedButton>
						<ProtectedButton permission={Permissions.Promotions_Create} leftIcon={<AddIcon />} colorScheme="blue" onClick={() => navigate('/app/promotions/new')}>
							Tạo chương trình
						</ProtectedButton>
					</HStack>
				}
			/>

			<Card overflow="hidden" display="flex" flexDirection="column" flex={{ md: '1' }} minH="0">
				<Box px={{ base: 4, md: 5 }} py={4}>
					<Flex direction={{ base: 'column', md: 'row' }} gap={3}>
						<Box maxW={{ md: '320px' }} flex={{ md: 1 }}>
							<SearchInput
								value={keyword}
								onChange={setKeyword}
								placeholder="Tìm tên chương trình…"
								debounceMs={300}
							/>
						</Box>
						<HStack spacing={1}>
							{['all', 'draft', 'active', 'paused'].map((s) => (
								<Button
									key={s}
									size="sm"
									variant={statusFilter === s ? 'solid' : 'outline'}
									colorScheme={statusFilter === s ? 'blue' : 'gray'}
									onClick={() => setStatusFilter(s)}
								>
									{s === 'all' ? 'Tất cả' : STATUS_LABELS[s].label}
								</Button>
							))}
						</HStack>
					</Flex>
				</Box>

				<Box flex="1" minH="0" overflowY="auto" display={{ base: 'none', md: 'block' }}>
					<TableContainer>
						<Table size="sm">
							<Thead>
								<Tr>
									<Th>Tên chương trình</Th>
									<Th>Điều kiện</Th>
									<Th>Phần thưởng</Th>
									<Th>Thời hạn</Th>
									<Th>Trạng thái</Th>
									<Th textAlign="right">Thao tác</Th>
								</Tr>
							</Thead>
							<Tbody>
								{items.map((p) => (
									<Tr key={p.id} _hover={{ cursor: 'pointer' }} onClick={() => navigate(`/app/promotions/${p.id}`)}>
										<Td fontSize="sm" fontWeight={600}>
											{p.name}
										</Td>
										<Td fontSize="sm">{CONDITION_LABELS[p.conditionType] ?? p.conditionType}</Td>
										<Td fontSize="sm">
											{REWARD_LABELS[p.rewardType] ?? p.rewardType}
											{p.rewardType === 'percent_off' && ` ${p.rewardValue}%`}
											{p.rewardType === 'fixed_amount_off' && ` ${new Intl.NumberFormat('vi-VN').format(p.rewardValue)}đ`}
										</Td>
										<Td fontSize="sm" color="gray.500" whiteSpace="nowrap">
											{p.startDate ? new Date(p.startDate).toLocaleDateString('vi-VN') : '—'}
											{p.endDate ? ` → ${new Date(p.endDate).toLocaleDateString('vi-VN')}` : ''}
										</Td>
										<Td>
											<Badge colorScheme={STATUS_LABELS[p.status]?.color ?? 'gray'}>{STATUS_LABELS[p.status]?.label ?? p.status}</Badge>
										</Td>
										<Td textAlign="right" onClick={(e) => e.stopPropagation()}>
											<Flex justify="flex-end" gap={1}>
												<ProtectedButton permission={Permissions.Promotions_Update}>
													<IconButton
														aria-label="Sửa"
														title="Sửa"
														icon={<EditIcon />}
														size="sm"
														variant="ghost"
														colorScheme="blue"
														onClick={() => navigate(`/app/promotions/${p.id}/edit`)}
													/>
												</ProtectedButton>
												{p.status === 'active' && (
													<ProtectedButton permission={Permissions.Promotions_Update}>
														<IconButton
															aria-label="Tạm dừng"
															title="Tạm dừng"
															icon={<FiPause />}
															size="sm"
															variant="ghost"
															colorScheme="orange"
															onClick={() => handlePause(p)}
														/>
													</ProtectedButton>
												)}
												{p.status !== 'active' && (
													<ProtectedButton permission={Permissions.Promotions_Update}>
														<IconButton
															aria-label="Kích hoạt"
															title="Kích hoạt"
															icon={<FiPlay />}
															size="sm"
															variant="ghost"
															colorScheme="green"
															onClick={() => handleActivate(p)}
														/>
													</ProtectedButton>
												)}
												{p.status === 'draft' && (
													<ProtectedButton permission={Permissions.Promotions_Delete}>
														<IconButton
															aria-label="Xóa"
															title="Xóa"
															icon={<FiTrash2 />}
															size="sm"
															variant="ghost"
															colorScheme="red"
															onClick={() => {
																setDeleteTarget(p);
																onDeleteOpen();
															}}
														/>
													</ProtectedButton>
												)}
											</Flex>
										</Td>
									</Tr>
								))}
							</Tbody>
						</Table>
					</TableContainer>
				</Box>

				{/* Cards — mobile */}
				<Box display={{ base: 'block', md: 'none' }} flex="1" overflowY="auto">
					{items.map((p) => (
						<Box key={p.id} px={4} py={3} borderBottom="1px solid" borderColor="gray.100" onClick={() => navigate(`/app/promotions/${p.id}`)}>
							<Flex justify="space-between" align="flex-start">
								<Text fontSize="sm" fontWeight={700} noOfLines={1}>
									{p.name}
								</Text>
								<Badge colorScheme={STATUS_LABELS[p.status]?.color ?? 'gray'}>{STATUS_LABELS[p.status]?.label ?? p.status}</Badge>
							</Flex>
							<Text fontSize="xs" color="gray.500" mt={1}>
								{CONDITION_LABELS[p.conditionType] ?? p.conditionType} → {REWARD_LABELS[p.rewardType] ?? p.rewardType}
							</Text>
						</Box>
					))}
				</Box>

				{loading ? (
					<Flex justify="center" py={10}>
						<Text fontSize="sm" color="gray.400">
							Đang tải…
						</Text>
					</Flex>
				) : (
					items.length === 0 && (
						<EmptyState
							icon={<FiInbox />}
							title="Chưa có chương trình"
							description="Tạo chương trình 10+1, giảm %, voucher… không cần sửa code."
						/>
					)
				)}
			</Card>

			<ConfirmModal
				isOpen={isDeleteOpen}
				type="delete"
				title="Xóa chương trình nháp"
				bodyText={
					<Text>
						Xóa <strong>{deleteTarget?.name}</strong>? Chỉ xóa được chương trình nháp chưa phát sinh dữ liệu.
					</Text>
				}
				confirmText="Xóa"
				onConfirm={handleDelete}
				onClose={onDeleteClose}
			/>

			<LoyaltyProgramModal isOpen={isSettingsOpen} onClose={onSettingsClose} />
		</Box>
	);
};

export default PromotionsList;
