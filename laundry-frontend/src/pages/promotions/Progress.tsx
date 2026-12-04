import React, { useEffect, useMemo, useState } from 'react';
import { Box, Button, Card, Flex, HStack, Progress, Select, Text } from '@chakra-ui/react';
import { FiActivity, FiArrowLeft, FiInbox, FiUsers } from 'react-icons/fi';
import { useNavigate, useSearchParams } from 'react-router-dom';
import PageHeader from '../../components/ui/PageHeader';
import EmptyState from '../../components/ui/EmptyState';
import DataTable from '../../components/ui/DataTable';
import SearchInput from '../../components/SearchInput';
import {
	getPromotionCustomerProgress,
	getPromotions,
	type PromotionCustomerProgressDto,
	type PromotionDto,
} from '../../api/promotions';
import { CONDITION_LABELS, REWARD_LABELS } from './List';

const formatCurrency = (v: number) =>
	new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(v);

const formatNumber = (v: number) => new Intl.NumberFormat('vi-VN').format(v);

const MILESTONE_TYPES = new Set(['order_count', 'service_usage', 'spend_amount', 'birthday']);

/**
 * Tiến độ ưu đãi: với mỗi chương trình milestone đang chạy, xem khách nào đã tích lũy
 * bao nhiêu lượt/chi tiêu (tính từ đơn đã hoàn thành) để biết ai sắp/đã đạt ngưỡng nhận thưởng.
 * Không thêm bảng mới — đọc trực tiếp từ đơn hàng + phần thưởng đã cấp.
 */
const PromotionProgress: React.FC = () => {
	const navigate = useNavigate();
	const [searchParams, setSearchParams] = useSearchParams();
	const [promotions, setPromotions] = useState<PromotionDto[]>([]);
	const [selectedId, setSelectedId] = useState<string>('');
	const [rows, setRows] = useState<PromotionCustomerProgressDto[]>([]);
	const [loadingPromotions, setLoadingPromotions] = useState(false);
	const [loadingRows, setLoadingRows] = useState(false);
	const [keyword, setKeyword] = useState('');

	useEffect(() => {
		setLoadingPromotions(true);
		getPromotions({ status: 'active', limit: 100 })
			.then((res) => {
				const items = res.items ?? [];
				setPromotions(items);
				const fromUrl = searchParams.get('promotionId');
				const preferred =
					items.find((p) => p.id === fromUrl) ??
					items.find((p) => MILESTONE_TYPES.has(p.conditionType)) ??
					items[0];
				if (preferred) setSelectedId(preferred.id);
			})
			.catch(() => setPromotions([]))
			.finally(() => setLoadingPromotions(false));
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, []);

	useEffect(() => {
		if (!selectedId) {
			setRows([]);
			return;
		}
		setLoadingRows(true);
		getPromotionCustomerProgress(selectedId)
			.then(setRows)
			.catch(() => setRows([]))
			.finally(() => setLoadingRows(false));
		setSearchParams({ promotionId: selectedId }, { replace: true });
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [selectedId]);

	const selectedPromotion = promotions.find((p) => p.id === selectedId);
	const isMilestone = selectedPromotion ? MILESTONE_TYPES.has(selectedPromotion.conditionType) : false;
	const isSpend = selectedPromotion?.conditionType === 'spend_amount';
	const isBirthday = selectedPromotion?.conditionType === 'birthday';
	const target = selectedPromotion
		? isSpend
			? selectedPromotion.conditionAmount ?? 0
			: selectedPromotion.conditionCount ?? 0
		: 0;

	const filteredRows = useMemo(() => {
		const kw = keyword.trim().toLowerCase();
		if (!kw) return rows;
		return rows.filter(
			(r) => r.partnerName.toLowerCase().includes(kw) || (r.phone ?? '').toLowerCase().includes(kw)
		);
	}, [rows, keyword]);

	const reachedCount = rows.filter((r) => r.reached).length;

	const valueLabel = (v: number) => (isSpend ? formatCurrency(v) : `${formatNumber(v)} lượt`);

	return (
		<Box w="100%" display="flex" flexDirection="column">
			<PageHeader
				title="Tiến độ ưu đãi"
				description="Khách hàng đang tích lũy bao nhiêu lượt/chỉ tiêu cho từng chương trình đang chạy"
				actions={
					<Button leftIcon={<FiArrowLeft />} variant="outline" onClick={() => navigate('/app/promotions')}>
						Danh sách khuyến mãi
					</Button>
				}
			/>

			<Card overflow="hidden" display="flex" flexDirection="column" flex={{ md: '1' }} minH="0">
				<Box px={{ base: 4, md: 5 }} py={4}>
					<Flex direction={{ base: 'column', md: 'row' }} gap={3} align={{ md: 'center' }}>
						<Box flex={{ md: 1 }} maxW={{ md: '520px' }}>
							<Select
								value={selectedId}
								onChange={(e) => setSelectedId(e.target.value)}
								isDisabled={loadingPromotions || promotions.length === 0}
								placeholder={promotions.length === 0 ? 'Chưa có chương trình đang chạy' : 'Chọn chương trình'}
							>
								{promotions.map((p) => (
									<option key={p.id} value={p.id}>
										{p.name} · {CONDITION_LABELS[p.conditionType] ?? p.conditionType}
										{MILESTONE_TYPES.has(p.conditionType) ? '' : ' (không tích lũy)'}
									</option>
								))}
							</Select>
						</Box>
						{isMilestone && (
							<Box maxW={{ md: '280px' }} flex={{ md: 1 }}>
								<SearchInput value={keyword} onChange={setKeyword} placeholder="Tìm khách…" debounceMs={250} />
							</Box>
						)}
						{isMilestone && rows.length > 0 && (
							<HStack spacing={4} fontSize="sm" color="gray.600" flexShrink={0}>
								<HStack spacing={1}>
									<FiUsers />
									<Text>{rows.length} khách</Text>
								</HStack>
								<Text color="green.600" fontWeight={600}>
									{reachedCount} đã đạt
								</Text>
							</HStack>
						)}
					</Flex>
				</Box>

				{promotions.length === 0 && !loadingPromotions ? (
					<EmptyState
						icon={<FiActivity />}
						title="Chưa có chương trình đang chạy"
						description="Kích hoạt chương trình khuyến mãi để theo dõi tiến độ tích lũy của khách."
					/>
				) : !isMilestone ? (
					<EmptyState
						icon={<FiActivity />}
						title="Chương trình này không tích lũy số lần"
						description="Chương trình khách mới / ngày trong tuần / giá trị đơn được áp tự động khi tạo đơn, không có tiến độ theo khách."
					/>
				) : (
					<DataTable
						items={filteredRows}
						rowKey={(r) => r.partnerId}
						loading={loadingRows}
						onRowClick={(r) => navigate(`/app/customers/${r.partnerId}`)}
						columns={[
							{
								key: 'customer',
								header: 'Khách hàng',
								render: (r) => (
									<Box>
										<Text fontSize="sm" fontWeight={600}>
											{r.partnerName || '—'}
										</Text>
										{r.phone && (
											<Text fontSize="xs" color="gray.500">
												{r.phone}
											</Text>
										)}
									</Box>
								),
							},
							{
								key: 'progress',
								header: 'Tiến độ',
								width: '45%',
								render: (r) => {
									if (isBirthday)
										return (
											<Text fontSize="sm" fontWeight={600} color="green.600">
												Sinh nhật tháng này — đủ điều kiện
											</Text>
										);
									const pct = r.targetValue > 0 ? Math.min(100, (r.currentValue / r.targetValue) * 100) : 0;
									return (
										<Box minW="160px">
											<Flex justify="space-between" mb={1}>
												<Text fontSize="xs" color="gray.600" className="tabular-nums">
													{valueLabel(r.currentValue)} / {valueLabel(r.targetValue)}
												</Text>
												<Text fontSize="xs" fontWeight={600} color={r.reached ? 'green.600' : 'gray.500'}>
													{Math.round(pct)}%
												</Text>
											</Flex>
											<Progress
												value={pct}
												size="sm"
												borderRadius="full"
												colorScheme={r.reached ? 'green' : 'blue'}
											/>
										</Box>
									);
								},
							},
							{
								key: 'rewards',
								header: 'Thưởng đã nhận',
								isNumeric: true,
								render: (r) => (
									<Text fontSize="sm" fontWeight={r.rewardIssuedCount > 0 ? 600 : 400}>
										{r.rewardIssuedCount > 0 ? `${r.rewardIssuedCount} phần thưởng` : '—'}
									</Text>
								),
							},
							{
								key: 'updated',
								header: 'Cập nhật gần nhất',
								render: (r) => (
									<Text fontSize="sm" color="gray.500" whiteSpace="nowrap">
										{r.lastAchievedAt ? new Date(r.lastAchievedAt).toLocaleDateString('vi-VN') : '—'}
									</Text>
								),
							},
						]}
						renderMobileCard={(r) => {
							if (isBirthday) {
								return (
									<>
										<Text fontSize="sm" fontWeight={700}>{r.partnerName || '—'}</Text>
										{r.phone && <Text fontSize="xs" color="gray.500">{r.phone}</Text>}
										<Text fontSize="xs" color="green.600" mt={1}>Sinh nhật tháng này — đủ điều kiện</Text>
									</>
								);
							}
							const pct = r.targetValue > 0 ? Math.min(100, (r.currentValue / r.targetValue) * 100) : 0;
							return (
								<>
									<Flex justify="space-between" align="flex-start">
										<Text fontSize="sm" fontWeight={700}>
											{r.partnerName || '—'}
										</Text>
										<Text fontSize="xs" fontWeight={600} color={r.reached ? 'green.600' : 'gray.500'}>
											{Math.round(pct)}%
										</Text>
									</Flex>
									<Text fontSize="xs" color="gray.500" mt={1} className="tabular-nums">
										{valueLabel(r.currentValue)} / {valueLabel(r.targetValue)}
									</Text>
									<Progress value={pct} size="xs" mt={2} borderRadius="full" colorScheme={r.reached ? 'green' : 'blue'} />
									{r.rewardIssuedCount > 0 && (
										<Text fontSize="xs" color="green.600" mt={1}>
											Đã nhận {r.rewardIssuedCount} phần thưởng
										</Text>
									)}
								</>
							);
						}}
						empty={
							<EmptyState
								icon={<FiInbox />}
								title={selectedPromotion ? `${REWARD_LABELS[selectedPromotion.rewardType] ?? 'Phần thưởng'} — chưa có khách tích lũy` : 'Chưa có dữ liệu'}
								description="Tiến độ được tính từ các đơn hàng đã chuyển sang trạng thái Hoàn thành (Delivered)."
							/>
						}
					/>
				)}

				{isMilestone && selectedPromotion && target > 0 && (
					<Box px={{ base: 4, md: 5 }} py={3} borderTopWidth="1px" borderColor="gray.100">
						<Text fontSize="xs" color="gray.500">
							Ngưỡng nhận thưởng: <strong>{valueLabel(target)}</strong> · Đơn chỉ được tính khi đã hoàn thành
							(Delivered){isSpend && selectedPromotion.conditionPeriodDays ? ` trong ${selectedPromotion.conditionPeriodDays} ngày` : ''}.
						</Text>
					</Box>
				)}
			</Card>
		</Box>
	);
};

export default PromotionProgress;
