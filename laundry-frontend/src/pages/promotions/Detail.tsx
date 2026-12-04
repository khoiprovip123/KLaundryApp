import React, { useEffect, useState } from 'react';
import { Badge, Box, Button, HStack, SimpleGrid, Text, VStack } from '@chakra-ui/react';
import { useNavigate, useParams } from 'react-router-dom';
import Breadcrumb from '../../components/Breadcrumb';
import { FiPause, FiPlay } from 'react-icons/fi';
import PageHeader from '../../components/ui/PageHeader';
import { ProtectedButton } from '../../components/ProtectedButton';
import { useToast } from '../../hooks/useToast';
import { activatePromotion, getPromotionById, pausePromotion, type PromotionDto } from '../../api/promotions';
import { Permissions } from '../../constants/permissions';
import { CONDITION_LABELS, REWARD_LABELS, STATUS_LABELS } from './List';

const formatVnd = (v: number) => new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(v);
const formatDate = (iso?: string | null) => (iso ? new Date(iso).toLocaleDateString('vi-VN') : '—');

const Row: React.FC<{ label: string; children: React.ReactNode }> = ({ label, children }) => (
	<HStack justify="space-between" py={1}>
		<Text fontSize="sm" color="gray.500">
			{label}
		</Text>
		<Text fontSize="sm" fontWeight={500} textAlign="right">
			{children}
		</Text>
	</HStack>
);

const PromotionDetail: React.FC = () => {
	const { id } = useParams<{ id: string }>();
	const navigate = useNavigate();
	const toast = useToast();
	const [promo, setPromo] = useState<PromotionDto | null>(null);
	const [loading, setLoading] = useState(true);

	const load = async () => {
		if (!id) return;
		setLoading(true);
		try {
			setPromo(await getPromotionById(id));
		} catch {
			navigate('/app/promotions');
		} finally {
			setLoading(false);
		}
	};

	useEffect(() => {
		void load();
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [id]);

	if (loading || !promo) {
		return (
			<Text fontSize="sm" color="gray.400">
				Đang tải…
			</Text>
		);
	}

	return (
		<Box w="100%" display="flex" flexDirection="column" gap={4}>
			<PageHeader
				title={promo.name}
				breadcrumb={<Breadcrumb items={[{ label: 'Khuyến mãi', to: '/app/promotions' }, { label: promo.name }]} />}
				description={promo.description || CONDITION_LABELS[promo.conditionType]}
				actions={
					<HStack spacing={2} flexWrap="wrap">
						<Button variant="outline" onClick={() => navigate('/app/promotions')}>
							← Danh sách
						</Button>
						<ProtectedButton permission={Permissions.Promotions_Update} variant="outline" onClick={() => navigate(`/app/promotions/${promo.id}/edit`)}>
							Sửa
						</ProtectedButton>
						{promo.status === 'active' ? (
							<ProtectedButton
								permission={Permissions.Promotions_Update}
								leftIcon={<FiPause />}
								colorScheme="orange"
								onClick={async () => {
									await pausePromotion(promo.id);
									toast({ status: 'success', title: 'Đã tạm dừng' });
									void load();
								}}
							>
								Tạm dừng
							</ProtectedButton>
						) : (
							<ProtectedButton
								permission={Permissions.Promotions_Update}
								leftIcon={<FiPlay />}
								colorScheme="green"
								onClick={async () => {
									try {
										await activatePromotion(promo.id);
										toast({ status: 'success', title: 'Đã kích hoạt' });
										void load();
									} catch {
										// lỗi validate hiển thị bởi http wrapper
									}
								}}
							>
								Kích hoạt
							</ProtectedButton>
						)}
					</HStack>
				}
			/>

			<SimpleGrid columns={{ base: 1, md: 2 }} spacing={4}>
				<Box borderWidth="1px" borderRadius="lg" p={4}>
					<Text fontWeight={700} mb={2}>
						Điều kiện
					</Text>
					<VStack align="stretch" spacing={0}>
						<Row label="Loại">{CONDITION_LABELS[promo.conditionType] ?? promo.conditionType}</Row>
						{promo.conditionCount && <Row label="Số lượt">{promo.conditionCount}</Row>}
						{promo.conditionAmount && <Row label="Mức tiền">{formatVnd(promo.conditionAmount)}</Row>}
						{promo.conditionPeriodDays && <Row label="Chu kỳ">{promo.conditionPeriodDays} ngày</Row>}
						<Row label="Dịch vụ điều kiện">{promo.conditionServiceName || 'Tất cả'}</Row>
						{promo.weekDays && <Row label="Ngày trong tuần">{promo.weekDays}</Row>}
						{promo.minWeight && <Row label="Kg tối thiểu">{promo.minWeight} kg</Row>}
					</VStack>
				</Box>
				<Box borderWidth="1px" borderRadius="lg" p={4}>
					<Text fontWeight={700} mb={2}>
						Phần thưởng
					</Text>
					<VStack align="stretch" spacing={0}>
						<Row label="Loại">{REWARD_LABELS[promo.rewardType] ?? promo.rewardType}</Row>
						<Row label="Giá trị">
							{promo.rewardType === 'percent_off'
								? `${promo.rewardValue}%${promo.rewardMaxAmount ? ` (tối đa ${formatVnd(promo.rewardMaxAmount)})` : ''}`
								: promo.rewardType === 'points'
									? `${promo.rewardValue} điểm`
									: promo.rewardType === 'free_service'
										? `${promo.rewardFreeServiceName ?? '—'}${promo.rewardFreeMaxWeight ? ` ≤ ${promo.rewardFreeMaxWeight}kg` : ''}`
										: formatVnd(promo.rewardValue)}
						</Row>
						{promo.rewardValidityDays && <Row label="Hạn dùng reward">{promo.rewardValidityDays} ngày</Row>}
						<Row label="Lặp lại chu kỳ">{promo.repeatCycle ? 'Có' : 'Không'}</Row>
					</VStack>
				</Box>
				<Box borderWidth="1px" borderRadius="lg" p={4}>
					<Text fontWeight={700} mb={2}>
						Quy tắc &amp; thời hạn
					</Text>
					<VStack align="stretch" spacing={0}>
						<Row label="Bắt đầu">{formatDate(promo.startDate)}</Row>
						<Row label="Kết thúc">{formatDate(promo.endDate)}</Row>
						<Row label="Đơn tối thiểu">{promo.minOrderAmount ? formatVnd(promo.minOrderAmount) : '—'}</Row>
						<Row label="Giới hạn / khách">{promo.perCustomerLimit ?? 'Không giới hạn'}</Row>
						<Row label="Tự động áp dụng">{promo.autoApply ? 'Có' : 'Chọn thủ công'}</Row>
						<Row label="Cộng dồn">{promo.stackable ? 'Có' : 'Không'}</Row>
					</VStack>
				</Box>
				<Box borderWidth="1px" borderRadius="lg" p={4}>
					<Text fontWeight={700} mb={2}>
						Trạng thái
					</Text>
					<Badge colorScheme={STATUS_LABELS[promo.status]?.color ?? 'gray'} fontSize="sm">
						{STATUS_LABELS[promo.status]?.label ?? promo.status}
					</Badge>
					<Text fontSize="xs" color="gray.500" mt={2}>
						Chương trình tạm dừng không cấp thưởng mới; phần thưởng đã cấp vẫn dùng theo hạn.
					</Text>
				</Box>
			</SimpleGrid>
		</Box>
	);
};

export default PromotionDetail;
