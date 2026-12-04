import React, { useEffect, useMemo, useRef, useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import {
	Badge,
	Box,
	Button,
	Flex,
	FormControl,
	FormLabel,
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
	NumberInput,
	NumberInputField,
	Select,
	Spinner,
	Switch,
	Tab,
	TabList,
	TabPanel,
	TabPanels,
	Tabs,
	Text,
	useDisclosure,
} from '@chakra-ui/react';
import {
	FiAlertTriangle,
	FiArrowLeft,
	FiCheckCircle,
	FiEdit2,
	FiEye,
	FiPrinter,
	FiRotateCcw,
	FiRotateCw,
	FiSave,
	FiTrash2,
	FiCheckSquare,
} from 'react-icons/fi';
import {
	getPrintTemplateDetail,
	getPrintPaperProfiles,
	getPrintAssignments,
	getPrintTemplates,
	createPrintVersion,
	updatePrintVersion,
	validatePrintVersion,
	previewPrintVersion,
	publishPrintVersion,
	rollbackPrintVersion,
	updatePrintTemplateMeta,
	createPaperProfile,
	updatePaperProfile,
	deletePaperProfile,
} from '../../api/printing';
import { httpPost, httpPut } from '../../api/http';
import ConfirmModal from '../../components/ConfirmModal';
import { getOrders, type OrderDto } from '../../api/orders';
import type {
	PrintTemplateDetail,
	PrintTemplateVersion,
	PrintPaperProfile,
	PrintValidationResult,
} from '../../api/printing';
import { printHtml } from '../../utils/printService';
import {
	buildTemplate,
	parseOptions,
	defaultBuilderOptions,
	type PrintBuilderOptions,
} from '../../utils/printTemplateBuilder';
import { useToast } from '../../hooks/useToast';

const statusColor = (status: string) =>
	status === 'Published' ? 'green' : status === 'Draft' ? 'orange' : 'gray';

const statusLabel = (status: string) =>
	status === 'Published' ? 'Đang phát hành' : status === 'Draft' ? 'Bản nháp' : 'Đã lưu trữ';

const fmt = (d?: string | null) => (d ? new Date(d).toLocaleString('vi-VN') : '—');

/** Độ rộng khung giấy xem trước theo code (px) — theo mockup studio. */
const paperFrameWidth = (code?: string) =>
	code === 'A4' ? 390 : code === 'A5' ? 355 : code === 'K80' ? 310 : 340;

// ── Builder form (chế độ Trực quan) ─────────────────────────────────────────

const OptionRow: React.FC<{
	label: string;
	value: boolean;
	disabled?: boolean;
	onChange: (v: boolean) => void;
}> = ({ label, value, disabled, onChange }) => (
	<Flex justify="space-between" align="center" py={1.5}>
		<Text fontSize="sm" color="gray.700">
			{label}
		</Text>
		<Switch
			size="sm"
			colorScheme="green"
			isChecked={value}
			isDisabled={disabled}
			onChange={(e) => onChange(e.target.checked)}
		/>
	</Flex>
);

const SectionBox: React.FC<{ title: string; children: React.ReactNode }> = ({ title, children }) => (
	<Box borderWidth="1px" borderColor="gray.200" borderRadius="lg" overflow="hidden" bg="white">
		<Box bg="gray.50" px={4} py={2.5}>
			<Text fontSize="sm" fontWeight={700} color="gray.800">
				{title}
			</Text>
		</Box>
		<Box px={4} py={2}>
			{children}
		</Box>
	</Box>
);

const StyleCard: React.FC<{
	label: string;
	minimal: boolean;
	selected: boolean;
	onClick: () => void;
}> = ({ label, minimal, selected, onClick }) => (
	<Box
		flex="1"
		borderWidth="2px"
		borderColor={selected ? 'blue.500' : 'gray.200'}
		borderRadius="md"
		p={2}
		cursor="pointer"
		onClick={onClick}
		_hover={{ borderColor: selected ? 'blue.500' : 'gray.300' }}
	>
		<Flex gap="2px" direction="column">
			{[0, 1, 2].map((i) => (
				<Flex key={i} gap="2px">
					{[0, 1, 2].map((j) => (
						<Box
							key={j}
							flex="1"
							h="6px"
							borderRadius="2px"
							bg={minimal && i === 0 ? 'gray.200' : 'gray.100'}
							borderBottom={minimal && i > 0 && i < 3 ? '1px dashed #cbd5e0' : undefined}
						/>
					))}
				</Flex>
			))}
		</Flex>
		<Text fontSize="xs" textAlign="center" mt={1} color={selected ? 'blue.600' : 'gray.500'}>
			{label}
		</Text>
	</Box>
);

const BuilderPanel: React.FC<{
	options: PrintBuilderOptions;
	onChange: (patch: Partial<PrintBuilderOptions>) => void;
	disabled: boolean;
}> = ({ options, onChange, disabled }) => (
	<Flex direction="column" gap={3}>
		<SectionBox title="Thông tin chung">
			<FormControl mt={1}>
				<FormLabel fontSize="sm">Cỡ chữ</FormLabel>
				<HStack spacing={0} borderWidth="1px" borderRadius="md" overflow="hidden" w="fit-content">
					{(
						[
							['small', 'Nhỏ'],
							['medium', 'Vừa'],
							['large', 'Lớn'],
						] as const
					).map(([val, label]) => (
						<Button
							key={val}
							size="sm"
							borderRadius={0}
							variant={options.fontSize === val ? 'solid' : 'ghost'}
							colorScheme={options.fontSize === val ? 'green' : 'gray'}
							isDisabled={disabled}
							onClick={() => onChange({ fontSize: val })}
						>
							{label}
						</Button>
					))}
				</HStack>
			</FormControl>
			<FormControl mt={3}>
				<FormLabel fontSize="sm">Tiêu đề phiếu (bỏ trống = theo loại phiếu Nhận/Giao)</FormLabel>
				<Input
					size="sm"
					value={options.titleOverride}
					isDisabled={disabled}
					placeholder="VD: HÓA ĐƠN GIẶT ỦI"
					onChange={(e) => onChange({ titleOverride: e.target.value })}
				/>
			</FormControl>
		</SectionBox>

		<SectionBox title="Thông tin cửa hàng">
			<OptionRow label="Số điện thoại cửa hàng" value={options.showCompanyPhone} disabled={disabled} onChange={(v) => onChange({ showCompanyPhone: v })} />
			<OptionRow label="Địa chỉ cửa hàng" value={options.showCompanyAddress} disabled={disabled} onChange={(v) => onChange({ showCompanyAddress: v })} />
		</SectionBox>

		<SectionBox title="Thông tin đơn hàng">
			<OptionRow label="Mã đơn" value={options.showOrderCode} disabled={disabled} onChange={(v) => onChange({ showOrderCode: v })} />
			<OptionRow label="Ngày lập" value={options.showOrderDate} disabled={disabled} onChange={(v) => onChange({ showOrderDate: v })} />
		</SectionBox>

		<SectionBox title="Khách hàng">
			<OptionRow label="Tên khách hàng" value={options.showCustomerName} disabled={disabled} onChange={(v) => onChange({ showCustomerName: v })} />
			<OptionRow label="Số điện thoại khách hàng" value={options.showCustomerPhone} disabled={disabled} onChange={(v) => onChange({ showCustomerPhone: v })} />
			<OptionRow label="Địa chỉ khách hàng" value={options.showCustomerAddress} disabled={disabled} onChange={(v) => onChange({ showCustomerAddress: v })} />
		</SectionBox>

		<SectionBox title="Danh sách dịch vụ">
			<OptionRow label="Cột số thứ tự" value={options.showColIndex} disabled={disabled} onChange={(v) => onChange({ showColIndex: v })} />
			<OptionRow label="Cột đơn giá" value={options.showColUnitPrice} disabled={disabled} onChange={(v) => onChange({ showColUnitPrice: v })} />
			<OptionRow label="Đơn vị tính (kg, cái…)" value={options.showColUnit} disabled={disabled} onChange={(v) => onChange({ showColUnit: v })} />
			<FormControl mt={2}>
				<FormLabel fontSize="sm">Mẫu khung danh sách</FormLabel>
				<Flex gap={2}>
					<StyleCard label="Có khung" minimal={false} selected={options.tableStyle === 'bordered'} onClick={() => onChange({ tableStyle: 'bordered' })} />
					<StyleCard label="Không khung" minimal selected={options.tableStyle === 'minimal'} onClick={() => onChange({ tableStyle: 'minimal' })} />
				</Flex>
			</FormControl>
		</SectionBox>

		<SectionBox title="Thanh toán">
			<OptionRow label="Đã thanh toán" value={options.showPaid} disabled={disabled} onChange={(v) => onChange({ showPaid: v })} />
			<OptionRow label="Còn lại" value={options.showRemaining} disabled={disabled} onChange={(v) => onChange({ showRemaining: v })} />
			<OptionRow label="Ghi chú" value={options.showNotes} disabled={disabled} onChange={(v) => onChange({ showNotes: v })} />
		</SectionBox>
	</Flex>
);

// ── Trang studio ────────────────────────────────────────────────────────────

const Edit: React.FC = () => {
	const { id } = useParams<{ id: string }>();
	const navigate = useNavigate();
	const toast = useToast();

	const [template, setTemplate] = useState<PrintTemplateDetail | null>(null);
	const [allTemplates, setAllTemplates] = useState<{ id: string; name: string }[]>([]);
	const [papers, setPapers] = useState<PrintPaperProfile[]>([]);
	const [assignments, setAssignments] = useState<
		{ id: string; templateVersion: number; paperProfileCode: string; isDefault: boolean; templateVersionId: string; paperProfileId: string }[]
	>([]);
	const [recentOrders, setRecentOrders] = useState<OrderDto[]>([]);
	const [loading, setLoading] = useState(true);

	// Version đang soạn + nội dung
	const [versionId, setVersionId] = useState<string | null>(null);
	const [content, setContent] = useState('');
	const [css, setCss] = useState('');
	const [options, setOptions] = useState<PrintBuilderOptions>(defaultBuilderOptions);
	const [saving, setSaving] = useState(false);
	const [validation, setValidation] = useState<PrintValidationResult | null>(null);
	const [previewHtml, setPreviewHtml] = useState<string | null>(null);
	const [previewPaper, setPreviewPaper] = useState<string>('');
	const [previewRecordId, setPreviewRecordId] = useState<string>(''); // '' = dữ liệu mẫu
	const [previewing, setPreviewing] = useState(false);
	const [publishPaperId, setPublishPaperId] = useState<string>('');

	// Undo/redo (builder mode)
	const undoStack = useRef<string[]>([]);
	const redoStack = useRef<string[]>([]);
	const [, setStackTick] = useState(0); // force re-render nút undo/redo

	// Khổ giấy (modal thêm mới)
	const [paperForm, setPaperForm] = useState<Partial<PrintPaperProfile> | null>(null);
	const [savingPaper, setSavingPaper] = useState(false);

	const version = useMemo(
		() => template?.versions.find((v) => v.id === versionId) ?? null,
		[template, versionId]
	);
	const isEditable =
		!!version && version.status === 'Draft' && (!!version.companyId || !template?.isGlobal);
	const isBuilderCompatible = template?.code === 'laundry_invoice';
	const publishedVersion = template?.versions.find((v) => v.status === 'Published') ?? null;
	const draftVersion = template?.versions.find((v) => v.status === 'Draft') ?? null;
	const defaultAssignment = assignments.find((a) => a.isDefault) ?? null;
	const previewPaperProfile = papers.find((p) => p.code === previewPaper) ?? null;
	const { isOpen: isPaperOpen, onOpen: onPaperOpen, onClose: onPaperClose } = useDisclosure();
	const [confirmState, setConfirmState] = useState<{
		title: string;
		body: string;
		type?: 'confirm' | 'delete' | 'warning';
		confirmText?: string;
		action: () => void | Promise<void>;
	} | null>(null);

	const applyVersion = (v: PrintTemplateVersion | null) => {
		setVersionId(v?.id ?? null);
		setContent(v?.content ?? '');
		setCss(v?.cssContent ?? '');
		setValidation(null);
		setPreviewHtml(null);
		undoStack.current = [];
		redoStack.current = [];
		setStackTick((t) => t + 1);
		setOptions(parseOptions(v?.content) ?? defaultBuilderOptions);
	};

	const load = async () => {
		if (!id) return;
		setLoading(true);
		try {
			const [detail, paperList] = await Promise.all([
				getPrintTemplateDetail(id),
				getPrintPaperProfiles(),
			]);
			setTemplate(detail);
			setPapers(paperList);
			const assignList = await getPrintAssignments(id);
			setAssignments(assignList);
			// Ưu tiên bản nháp CÓ NỘI DUNG — nháp trắng (cũ) sẽ render giấy trắng.
			const nonEmpty = (v?: PrintTemplateVersion | null) => !!v && !!v.content?.trim();
			const draft = detail.versions.find((v) => v.status === 'Draft' && nonEmpty(v));
			const fallback = detail.versions.find(nonEmpty) ?? detail.versions[0] ?? null;
			applyVersion(draft ?? fallback);
			// Khổ preview mặc định: khổ của assignment mặc định, không thì khổ đầu tiên
			setPreviewPaper(assignList.find((a) => a.isDefault)?.paperProfileCode ?? paperList[0]?.code ?? '');
		} catch (err) {
			// Toast error đã được xử lý tự động
		} finally {
			setLoading(false);
		}
	};

	useEffect(() => {
		void load();
		void getPrintTemplates().then((ts) => setAllTemplates(ts.map((t: { id: string; name: string }) => ({ id: t.id, name: t.name }))));
		void getOrders({ limit: 15, offset: 0 })
			.then((res) => setRecentOrders(res.items ?? []))
			.catch(() => undefined);
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [id]);

	const selectVersion = (v: PrintTemplateVersion | null) => applyVersion(v);

	// ── Sửa nội dung ──────────────────────────────────────────────────────
	const patchOptions = (patch: Partial<PrintBuilderOptions>) => {
		setOptions((prev) => {
			undoStack.current.push(content);
			if (undoStack.current.length > 50) undoStack.current.shift();
			redoStack.current = [];
			const next = { ...prev, ...patch };
			setContent(buildTemplate(next));
			return next;
		});
		setStackTick((t) => t + 1);
	};

	const undo = () => {
		const snap = undoStack.current.pop();
		if (!snap) return;
		redoStack.current.push(content);
		setOptions(parseOptions(snap) ?? defaultBuilderOptions);
		setContent(snap);
		setStackTick((t) => t + 1);
	};

	const redo = () => {
		const snap = redoStack.current.pop();
		if (!snap) return;
		undoStack.current.push(content);
		setOptions(parseOptions(snap) ?? defaultBuilderOptions);
		setContent(snap);
		setStackTick((t) => t + 1);
	};

	// Nội dung hiện tại có sinh từ builder không (marker hợp lệ)?
	const builderParseable = useMemo(() => parseOptions(content) != null, [content]);

	// Mẫu chỉnh tay ngoài builder → nút này thay bằng mẫu trực quan mặc định
	const useBuilderDefault = () => {
		setConfirmState({
			title: 'Dùng mẫu trực quan mặc định?',
			body: 'Nội dung hiện tại đang chỉnh tay ngoài builder và sẽ bị thay thế. Bạn vẫn muốn tiếp tục?',
			type: 'warning',
			confirmText: 'Thay thế',
			action: () => {
				undoStack.current.push(content);
				redoStack.current = [];
				setOptions(defaultBuilderOptions);
				setContent(buildTemplate(defaultBuilderOptions));
				setStackTick((t) => t + 1);
			},
		});
	};

	// ── Lưu / validate / preview / publish ────────────────────────────────
	const saveDraft = async () => {
		if (!versionId || !isEditable) return true;
		await updatePrintVersion(versionId, content, css || null);
		return true;
	};

	const handleSaveDraft = async () => {
		setSaving(true);
		try {
			await saveDraft();
			toast({ status: 'success', title: 'Đã lưu nháp' });
		} catch (err) {
			// Toast error đã được xử lý tự động
		} finally {
			setSaving(false);
		}
	};

	const handleValidate = async () => {
		if (!versionId) return;
		try {
			await saveDraft();
			const result = await validatePrintVersion(versionId);
			setValidation(result);
			toast({
				status: result.isValid ? 'success' : 'error',
				title: result.isValid ? 'Template hợp lệ' : 'Template có lỗi',
			});
		} catch (err) {
			// Toast error đã được xử lý tự động
		}
	};

	const runPreview = async (): Promise<string | null> => {
		if (!versionId) return null;
		setPreviewing(true);
		try {
			await saveDraft();
			const result = await previewPrintVersion(versionId, {
				paperCode: previewPaper || undefined,
				recordId: previewRecordId || undefined,
			});
			setPreviewHtml(result.html);
			return result.html;
		} catch (err) {
			setPreviewHtml(null);
			return null;
		} finally {
			setPreviewing(false);
		}
	};

	// Preview tự động khi đổi options/paper/nguồn dữ liệu (debounce)
	const previewTimer = useRef<ReturnType<typeof setTimeout>>();
	const autoPreviewRef = useRef(false);
	useEffect(() => {
		if (!versionId) return;
		if (!autoPreviewRef.current) {
			autoPreviewRef.current = true;
			void runPreview();
			return;
		}
		clearTimeout(previewTimer.current);
		previewTimer.current = setTimeout(() => void runPreview(), 700);
		return () => clearTimeout(previewTimer.current);
		// eslint-disable-next-line react-hooks/exhaustive-deps
	}, [options, versionId, previewPaper, previewRecordId]);

	const handlePrintTest = async () => {
		// Chưa có preview (hoặc đang cũ) → render trước rồi in luôn, không cần bấm 2 lần
		const html = previewHtml ?? (await runPreview());
		if (html) await printHtml(html);
	};

	const handlePublish = async () => {
		if (!versionId) return;
		try {
			await saveDraft();
			await publishPrintVersion(versionId, publishPaperId || undefined);
			toast({ status: 'success', title: 'Đã phát hành template' });
			await load();
		} catch (err) {
			// Toast error đã được xử lý tự động (lỗi validate/thiếu khổ giấy…)
		}
	};

	const handleRollback = (v: PrintTemplateVersion) => {
		setConfirmState({
			title: `Khôi phục phiên bản v${v.version}?`,
			body: 'Nội dung của phiên bản này sẽ được lưu thành phiên bản mới và phát hành.',
			type: 'warning',
			confirmText: 'Khôi phục',
			action: async () => {
				try {
					await rollbackPrintVersion(v.id);
					toast({ status: 'success', title: 'Đã khôi phục' });
					await load();
				} catch (err) {
					// Toast error đã được xử lý tự động
				}
			},
		});
	};

	const handleNewDraft = async (from?: PrintTemplateVersion) => {
		if (!id) return;
		try {
			const newId = await createPrintVersion(id, from?.id);
			toast({ status: 'success', title: 'Đã tạo bản nháp' });
			await load();
			const detail = await getPrintTemplateDetail(id);
			setTemplate(detail);
			applyVersion(detail.versions.find((x) => x.id === newId) ?? null);
		} catch (err) {
			// Toast error đã được xử lý tự động
		}
	};

	const handleUpdateMeta = async (isActive: boolean) => {
		if (!id || !template || template.isGlobal) return;
		try {
			await updatePrintTemplateMeta(id, {
				name: template.name,
				description: template.description ?? null,
				isActive,
			});
			toast({ status: 'success', title: isActive ? 'Đã kích hoạt' : 'Đã ngưng template' });
			await load();
		} catch (err) {
			// Toast error đã được xử lý tự động
		}
	};

	// ── Khổ giấy ──────────────────────────────────────────────────────────
	const openNewPaper = () =>
		setPaperForm({
			code: '',
			name: '',
			widthMm: 80,
			heightMm: 200,
			orientation: 'Portrait',
			marginTopMm: 4,
			marginRightMm: 4,
			marginBottomMm: 4,
			marginLeftMm: 4,
		});

	const handleSavePaper = async () => {
		if (!paperForm) return;
		setSavingPaper(true);
		try {
			if (paperForm.id) {
				const { id: _id, code: _code, companyId: _c, ...payload } = paperForm;
				await updatePaperProfile(paperForm.id, payload as never);
			} else {
				await createPaperProfile(paperForm as never);
			}
			toast({ status: 'success', title: 'Đã lưu khổ giấy' });
			setPaperForm(null);
			setPapers(await getPrintPaperProfiles());
		} catch (err) {
			// Toast error đã được xử lý tự động
		} finally {
			setSavingPaper(false);
		}
	};

	const handleDeletePaper = (p: PrintPaperProfile) => {
		setConfirmState({
			title: `Xoá khổ giấy "${p.name}"?`,
			body: 'Các phiên bản đang dùng khổ giấy này có thể không còn xem trước được.',
			type: 'delete',
			confirmText: 'Xoá',
			action: async () => {
				try {
					await deletePaperProfile(p.id);
					toast({ status: 'success', title: 'Đã xoá khổ giấy' });
					setPapers(await getPrintPaperProfiles());
				} catch (err) {
					// Toast error đã được xử lý tự động
				}
			},
		});
	};

	const handleSetDefaultPaper = async () => {
		if (!id || !versionId || !previewPaperProfile) return;
		try {
			const body = {
				templateId: id,
				templateVersionId: versionId,
				paperProfileId: previewPaperProfile.id,
				isDefault: true,
			};
			if (defaultAssignment) {
				await httpPut(`/print-template-assignments/${defaultAssignment.id}`, body);
			} else {
				await httpPost('/print-template-assignments', body);
			}
			toast({ status: 'success', title: `Đặt khổ ${previewPaperProfile.code} làm mặc định` });
			setAssignments(await getPrintAssignments(id));
		} catch (err) {
			// Toast error đã được xử lý tự động
		}
	};

	if (loading) {
		return (
			<Flex justify="center" py={20}>
				<Spinner size="xl" />
			</Flex>
		);
	}
	if (!template) {
		return (
			<Box p={8} textAlign="center">
				<Text>Không tìm thấy mẫu in.</Text>
				<Button mt={4} onClick={() => navigate('/app/printing')}>
					Quay lại
				</Button>
			</Box>
		);
	}

	const sizeKb = (content.length / 1024).toFixed(1);
	const sizeLimitKb = '195';

	const validationBanner = validation ? (
		validation.isValid ? (
			<Flex
				px={3}
				py={2}
				borderRadius="md"
				bg="green.100"
				color="green.800"
				align="center"
				justify="space-between"
				gap={2}
			>
				<Flex align="center" gap={2}>
					<FiCheckCircle />
					<Text fontSize="sm">Cú pháp Scriban &amp; các trường dữ liệu hợp lệ. Sẵn sàng phát hành.</Text>
				</Flex>
				<Text fontSize="xs" fontFamily="monospace">
					{sizeKb} KB / {sizeLimitKb} KB
				</Text>
			</Flex>
		) : (
			<Flex px={3} py={2} borderRadius="md" bg="red.50" color="red.700" align="flex-start" gap={2}>
				<Box mt={1} flexShrink={0}><FiAlertTriangle /></Box>
				<Flex direction="column">
					{validation.errors.map((e, i) => (
						<Text key={i} fontSize="sm">
							• {e}
						</Text>
					))}
				</Flex>
			</Flex>
		)
	) : (
		<Flex
			px={3}
			py={2}
			borderRadius="md"
			bg="gray.100"
			color="gray.600"
			align="center"
			justify="space-between"
			gap={2}
		>
			<Text fontSize="sm">Chưa kiểm tra — bấm “Kiểm tra lỗi” để validate trước khi phát hành.</Text>
			<Text fontSize="xs" fontFamily="monospace">
				{sizeKb} KB / {sizeLimitKb} KB
			</Text>
		</Flex>
	);

	// ── Header studio ─────────────────────────────────────────────────────
	const studioHeader = (
		<Flex
			wrap="wrap"
			align="center"
			justify="space-between"
			gap={2}
			bg="white"
			borderBottom="1px solid"
			borderColor="gray.200"
			px={4}
			py={2}
			position="sticky"
			top={0}
			zIndex={20}
		>
			<Flex wrap="wrap" align="center" gap={2}>
				<IconButton aria-label="Quay lại" icon={<FiArrowLeft />} variant="ghost" size="sm" onClick={() => navigate('/app/printing')} />
				<Select
					size="sm"
					maxW={{ base: '100%', md: '280px' }}
					value={id}
					onChange={(e) => navigate(`/app/printing/${e.target.value}`)}
					aria-label="Chọn mẫu in"
				>
					{allTemplates.map((t) => (
						<option key={t.id} value={t.id}>
							{t.name}
						</option>
					))}
				</Select>
				{publishedVersion && (
					<Badge colorScheme="green" borderRadius="full" px={2} py={0.5} display="flex" alignItems="center" gap={1}>
						<Box w="6px" h="6px" borderRadius="full" bg="green.500" as="span" />
						Đang dùng v{publishedVersion.version}
					</Badge>
				)}
				{draftVersion && (
					<Badge colorScheme="orange" borderRadius="full" px={2} py={0.5} display="flex" alignItems="center" gap={1}>
						<Box w="6px" h="6px" borderRadius="full" bg="orange.500" as="span" />
						Đang sửa nháp v{draftVersion.version}
					</Badge>
				)}
			</Flex>

			<Flex wrap="wrap" align="center" gap={2}>
				{!template.isGlobal && (
					<Button
						size="sm"
						variant={template.isActive ? 'ghost' : 'outline'}
						colorScheme={template.isActive ? 'gray' : 'blue'}
						onClick={() => handleUpdateMeta(!template.isActive)}
					>
						{template.isActive ? 'Ngưng' : 'Kích hoạt'}
					</Button>
				)}
				<IconButton
					aria-label="Hoàn tác"
					title="Hoàn tác"
					icon={<FiRotateCcw />}
					variant="ghost"
					size="sm"
					isDisabled={undoStack.current.length === 0}
					onClick={undo}
				/>
				<IconButton
					aria-label="Làm lại"
					title="Làm lại"
					icon={<FiRotateCw />}
					variant="ghost"
					size="sm"
					isDisabled={redoStack.current.length === 0}
					onClick={redo}
				/>
				<Button
					size="sm"
					variant="outline"
					leftIcon={<FiCheckSquare />}
					onClick={handleValidate}
					isDisabled={!isEditable}
				>
					Kiểm tra lỗi
				</Button>
				<Button
					size="sm"
					variant="outline"
					leftIcon={<FiSave />}
					isLoading={saving}
					isDisabled={!isEditable}
					onClick={handleSaveDraft}
				>
					Lưu nháp
				</Button>
				<Button
					size="sm"
					colorScheme="blue"
					variant="outline"
					leftIcon={<FiPrinter />}
					onClick={() => void handlePrintTest()}
				>
					In thử
				</Button>
				<HStack spacing={1}>
					<Select
						size="sm"
						maxW="150px"
						value={publishPaperId}
						onChange={(e) => setPublishPaperId(e.target.value)}
						aria-label="Khổ giấy khi phát hành"
						isDisabled={!isEditable}
					>
						<option value="">Khổ mặc định</option>
						{papers.map((p) => (
							<option key={p.id} value={p.id}>
								{p.name}
							</option>
						))}
					</Select>
					<Button size="sm" colorScheme="blue" isDisabled={!isEditable} onClick={handlePublish}>
						Phát hành
					</Button>
				</HStack>
			</Flex>
		</Flex>
	);

	// ── Khung preview giấy ────────────────────────────────────────────────
	const previewSheet = (
		<Flex direction="column" gap={2} flex="1" minH={0}>
			<Flex wrap="wrap" justify="space-between" align="center" gap={2}>
				<HStack spacing={0} borderWidth="1px" borderRadius="md" overflow="hidden" bg="white">
					{papers.map((p) => (
						<Button
							key={p.id}
							size="xs"
							borderRadius={0}
							fontFamily="monospace"
							variant={previewPaper === p.code ? 'solid' : 'ghost'}
							colorScheme={previewPaper === p.code ? 'blue' : 'gray'}
							onClick={() => setPreviewPaper(p.code)}
						>
							{p.code}
						</Button>
					))}
				</HStack>
				<Select
					size="sm"
					maxW="200px"
					bg="white"
					value={previewRecordId}
					onChange={(e) => setPreviewRecordId(e.target.value)}
					aria-label="Nguồn dữ liệu xem trước"
				>
					<option value="">Dữ liệu mẫu</option>
					{recentOrders.map((o) => (
						<option key={o.id} value={o.id}>
							{o.code} — {o.partnerName}
						</option>
					))}
				</Select>
			</Flex>

			<Flex flex="1" justify="center" align="flex-start" overflowY="auto" py={2} minH="300px">
				{previewing && !previewHtml ? (
					<Flex justify="center" py={16}>
						<Spinner />
					</Flex>
				) : previewHtml ? (
					<Box
						w={paperFrameWidth(previewPaperProfile?.code)}
						maxW="100%"
						bg="white"
						border="1px solid"
						borderColor="gray.200"
						borderRadius="sm"
						boxShadow="0 4px 20px rgba(15, 23, 42, 0.08)"
						overflow="hidden"
						transition="all 0.18s"
					>
						<iframe
							title="preview"
							srcDoc={previewHtml}
							style={{
								width: '100%',
								height: previewPaperProfile
									? Math.min(780, Math.max(420, Math.round((paperFrameWidth(previewPaperProfile.code) * Number(previewPaperProfile.heightMm)) / Number(previewPaperProfile.widthMm))))
									: 520,
								border: 'none',
								display: 'block',
								background: 'white',
							}}
						/>
					</Box>
				) : (
					<Flex justify="center" py={16}>
						<Text fontSize="sm" color="gray.400">
							Không thể render bản xem trước — kiểm tra nội dung template.
						</Text>
					</Flex>
				)}
			</Flex>

			<Text textAlign="center" fontSize="xs" fontFamily="monospace" color="gray.500">
				{previewPaperProfile
					? `Khổ ${previewPaperProfile.code} • ${previewPaperProfile.widthMm} × ${previewPaperProfile.heightMm} mm • Lề ${previewPaperProfile.marginTopMm}mm`
					: 'Khổ mặc định hệ thống'}
			</Text>
		</Flex>
	);

	// ── Tab khổ giấy (phải) ───────────────────────────────────────────────
	const paperTab = (
		<Flex direction="column" gap={4} overflowY="auto">
			<Box bg="white" borderWidth="1px" borderColor="gray.200" borderRadius="lg" p={4}>
				<Text fontSize="sm" fontWeight={600} mb={3}>
					Khổ giấy
				</Text>
				<Flex wrap="wrap" gap={2}>
					{papers.map((p) => {
						const selected = previewPaper === p.code || (!previewPaper && defaultAssignment?.paperProfileCode === p.code);
						return (
							<Box
								key={p.id}
								w="calc(50% - 4px)"
								p={3}
								borderWidth="2px"
								borderColor={selected ? 'blue.500' : 'gray.200'}
								borderRadius="md"
								cursor="pointer"
								bg={selected ? 'blue.50' : 'white'}
								onClick={() => setPreviewPaper(p.code)}
								position="relative"
							>
								<Flex justify="space-between" align="center">
									<Text fontSize="sm" fontWeight={600} fontFamily="monospace">
										{p.code}
										{p.companyId ? '' : ' ·chung'}
									</Text>
									{p.companyId && (
										<HStack spacing={0}>
											<IconButton
												aria-label="Sửa khổ giấy"
												icon={<FiEdit2 />}
												size="xs"
												variant="ghost"
												onClick={(e) => {
													e.stopPropagation();
													setPaperForm(p);
													onPaperOpen();
												}}
											/>
											<IconButton
												aria-label="Xoá khổ giấy"
												icon={<FiTrash2 />}
												size="xs"
												variant="ghost"
												colorScheme="red"
												onClick={(e) => {
													e.stopPropagation();
													void handleDeletePaper(p);
												}}
											/>
										</HStack>
									)}
								</Flex>
								<Text fontSize="xs" color="gray.500">
									{p.widthMm} × {p.heightMm} mm • {p.orientation === 'Landscape' ? 'Ngang' : 'Dọc'}
								</Text>
								{defaultAssignment?.paperProfileCode === p.code && (
									<Badge colorScheme="green" mt={1} fontSize="2xs">
										Mặc định
									</Badge>
								)}
							</Box>
						);
					})}
					<Button
						w="calc(50% - 4px)"
						h="auto"
						py={3}
						variant="outline"
						borderStyle="dashed"
						onClick={() => {
							openNewPaper();
							onPaperOpen();
						}}
					>
						+ Thêm khổ giấy
					</Button>
				</Flex>
				<Button
					mt={3}
					size="sm"
					colorScheme="blue"
					variant="outline"
					w="100%"
					isDisabled={!previewPaperProfile || !isEditable}
					onClick={handleSetDefaultPaper}
				>
					{previewPaperProfile
						? `Đặt ${previewPaperProfile.code} làm khổ mặc định cho mẫu này`
						: 'Chọn khổ giấy ở trên để đặt mặc định'}
				</Button>
			</Box>

			<Text fontSize="xs" color="gray.400">
				Bấm chọn khổ để xem trước — lề và kích thước chỉnh trong modal sửa khổ giấy.
			</Text>
		</Flex>
	);

	// ── Tab lịch sử (phải) ────────────────────────────────────────────────
	const historyTab = (
		<Flex direction="column" gap={2} overflowY="auto">
			{template.versions.map((v) => {
				const isLive = v.status === 'Published';
				return (
					<Box
						key={v.id}
						bg="white"
						borderWidth={isLive ? '2px' : '1px'}
						borderColor={isLive ? 'green.500' : 'gray.200'}
						borderRadius="lg"
						p={3}
					>
						<Flex justify="space-between" align="center">
							<Text fontSize="sm" fontWeight={700} fontFamily="monospace">
								Phiên bản v{v.version}
							</Text>
							<Badge
								colorScheme={statusColor(v.status)}
								borderRadius="full"
								px={2}
								py={0.5}
							>
								{statusLabel(v.status)}
								{defaultAssignment?.templateVersionId === v.id ? ' · đang dùng' : ''}
							</Badge>
						</Flex>
						<Text fontSize="xs" color="gray.500" mt={1}>
							{v.createdBy || 'Hệ thống'} • {fmt(v.publishedTime ?? v.dateCreated)}
						</Text>
						<Flex gap={2} mt={2}>
							<Button size="xs" variant="outline" onClick={() => selectVersion(v)}>
								{v.status === 'Draft' && (!!v.companyId || !template.isGlobal) ? 'Sửa bản này' : 'Xem'}
							</Button>
							{v.status !== 'Draft' && (
								<Button size="xs" variant="outline" colorScheme="orange" onClick={() => void handleRollback(v)}>
									Khôi phục v{v.version}
								</Button>
							)}
						</Flex>
					</Box>
				);
			})}
			<Button
				size="sm"
				variant="outline"
				borderStyle="dashed"
				isDisabled={draftVersion != null && !template.isGlobal}
				onClick={() => handleNewDraft()}
			>
				+ Tạo bản nháp mới
			</Button>
		</Flex>
	);

	return (
		<Box w="100%" display="flex" flexDirection="column" minH="100vh">
			{studioHeader}

			{template.isGlobal && !isEditable && (
				<Box bg="purple.50" px={4} py={2} fontSize="sm" color="purple.700" display="flex" justifyContent="space-between" alignItems="center">
					<span>Mẫu dùng chung — không sửa trực tiếp. Tạo bản nháp của cửa hàng để tuỳ chỉnh.</span>
					<Button size="xs" colorScheme="purple" onClick={() => handleNewDraft()}>
						Tạo bản nháp của cửa hàng
					</Button>
				</Box>
			)}
			{!isEditable && !template.isGlobal && (
				<Box bg="orange.50" px={4} py={2} fontSize="sm" color="orange.700" display="flex" justifyContent="space-between" alignItems="center">
					<span>Đang xem phiên bản “{statusLabel(version?.status ?? '')}” — chỉ xem.</span>
					<Button size="xs" colorScheme="blue" onClick={() => handleNewDraft(version ?? undefined)}>
						Tạo bản nháp để chỉnh sửa
					</Button>
				</Box>
			)}

			<Flex flex="1" gap={0} align="stretch" direction={{ base: 'column', lg: 'row' }}>
				{/* GIỮA: soạn trực quan (bật/tắt trường) — tạm ẩn sidebar chèn dữ liệu và tab mã HTML */}
				<Flex direction="column" flex="1" minW={0} p={4} gap={3}>
					{validationBanner}

					{!isBuilderCompatible && (
						<Flex bg="orange.50" color="orange.700" px={3} py={2} borderRadius="md" fontSize="sm" align="flex-start" gap={2}>
							<Box mt="2px" flexShrink={0}><FiAlertTriangle /></Box>
							<span>Chế độ trực quan hiện chỉ hỗ trợ mẫu hóa đơn (laundry_invoice) — mẫu này chỉ xem trước được.</span>
						</Flex>
					)}
					{isBuilderCompatible && !builderParseable && isEditable && (
						<Flex bg="blue.50" color="blue.800" px={3} py={2} borderRadius="md" fontSize="sm" justify="space-between" align="center" gap={2}>
							<span>Nội dung mẫu này không sinh từ chế độ trực quan.</span>
							<Button size="xs" colorScheme="blue" onClick={useBuilderDefault}>
								Dùng mẫu trực quan mặc định
							</Button>
						</Flex>
					)}
					{isBuilderCompatible && !builderParseable && !isEditable && (
						<Flex bg="gray.100" color="gray.600" px={3} py={2} borderRadius="md" fontSize="sm">
							<span>Nội dung mẫu này không sinh từ chế độ trực quan — đang chỉ xem.</span>
						</Flex>
					)}

					{isBuilderCompatible && (
						<Box bg="white" borderWidth="1px" borderColor="gray.200" borderRadius="lg" p={4}>
							<Text fontSize="sm" color="gray.500" pb={2} borderBottom="1px solid" borderColor="gray.200" mb={3}>
								Bật/tắt từng phần trên giấy in — bản xem trước bên phải cập nhật ngay.
							</Text>
							<BuilderPanel options={options} onChange={patchOptions} disabled={!isEditable || !builderParseable} />
						</Box>
					)}
				</Flex>

				{/* PHẢI: preview / khổ giấy / lịch sử */}
				<Box
					w={{ base: '100%', lg: '430px' }}
					flexShrink={0}
					borderLeft={{ lg: '1px solid' }}
					borderColor="gray.200"
					maxH={{ lg: 'calc(100vh - 60px)' }}
					overflowY="auto"
				>
					<Flex direction="column" h="full">
						<Tabs variant="line" colorScheme="blue" display="flex" flexDirection="column" flex="1" minH={0}>
							<TabList px={4} bg="white" borderBottom="1px solid" borderColor="gray.200">
								<Tab fontSize="sm" gap={1}>
									<FiEye /> Xem trước
								</Tab>
								<Tab fontSize="sm" gap={1}>
									Khổ giấy
								</Tab>
								<Tab fontSize="sm" gap={1}>
									Lịch sử ({template.versions.length})
								</Tab>
							</TabList>
							<TabPanels p={3} flex="1" minH={0}>
								<TabPanel px={0} pt={3} display="flex" flexDirection="column" minH="400px">
									{previewSheet}
								</TabPanel>
								<TabPanel px={0} pt={3}>
									{paperTab}
								</TabPanel>
								<TabPanel px={0} pt={3}>
									{historyTab}
								</TabPanel>
							</TabPanels>
						</Tabs>
					</Flex>
				</Box>
			</Flex>

			{/* Modal khổ giấy */}
			<Modal isOpen={isPaperOpen} onClose={onPaperClose} size="lg">
				<ModalOverlay />
				<ModalContent>
					<ModalHeader>{paperForm?.id ? 'Sửa khổ giấy' : 'Thêm khổ giấy'}</ModalHeader>
					<ModalCloseButton />
					<ModalBody display="flex" flexDirection="column" gap={3}>
						<HStack>
							<FormControl isRequired={!paperForm?.id}>
								<FormLabel fontSize="sm">Mã</FormLabel>
								<Input
									size="sm"
									value={paperForm?.code ?? ''}
									isReadOnly={!!paperForm?.id}
									placeholder="VD: K58"
									onChange={(e) => setPaperForm({ ...paperForm, code: e.target.value })}
								/>
							</FormControl>
							<FormControl isRequired>
								<FormLabel fontSize="sm">Tên</FormLabel>
								<Input
									size="sm"
									value={paperForm?.name ?? ''}
									onChange={(e) => setPaperForm({ ...paperForm, name: e.target.value })}
								/>
							</FormControl>
						</HStack>
						<HStack>
							<FormControl isRequired>
								<FormLabel fontSize="sm">Rộng (mm)</FormLabel>
								<NumberInput
									size="sm"
									min={1}
									max={5000}
									value={paperForm?.widthMm ?? ''}
									onChange={(_, n) => setPaperForm({ ...paperForm, widthMm: n })}
								>
									<NumberInputField />
								</NumberInput>
							</FormControl>
							<FormControl isRequired>
								<FormLabel fontSize="sm">Cao (mm)</FormLabel>
								<NumberInput
									size="sm"
									min={1}
									max={5000}
									value={paperForm?.heightMm ?? ''}
									onChange={(_, n) => setPaperForm({ ...paperForm, heightMm: n })}
								>
									<NumberInputField />
								</NumberInput>
							</FormControl>
							<FormControl>
								<FormLabel fontSize="sm">Hướng giấy</FormLabel>
								<Select
									size="sm"
									value={paperForm?.orientation ?? 'Portrait'}
									onChange={(e) => setPaperForm({ ...paperForm, orientation: e.target.value })}
								>
									<option value="Portrait">Dọc</option>
									<option value="Landscape">Ngang</option>
								</Select>
							</FormControl>
						</HStack>
						<Flex direction="column" gap={1} pt={2} borderTop="1px solid" borderTopColor="gray.200">
							<FormLabel fontSize="sm" color="gray.500">
								Căn lề trang in (mm)
							</FormLabel>
							<HStack>
								{(['marginTopMm', 'marginBottomMm', 'marginLeftMm', 'marginRightMm'] as const).map((key, i) => (
									<FormControl key={key}>
										<FormLabel fontSize="xs">{['Trên', 'Dưới', 'Trái', 'Phải'][i]}</FormLabel>
										<NumberInput
											size="sm"
											min={0}
											value={paperForm?.[key] ?? 0}
											onChange={(_, n) => setPaperForm({ ...paperForm, [key]: n })}
										>
											<NumberInputField />
										</NumberInput>
									</FormControl>
								))}
							</HStack>
						</Flex>
					</ModalBody>
					<ModalFooter>
						<Button onClick={onPaperClose}>Huỷ</Button>
						<Button colorScheme="blue" ml={2} isLoading={savingPaper} onClick={handleSavePaper}>
							Lưu
						</Button>
					</ModalFooter>
				</ModalContent>
			</Modal>

			<ConfirmModal
				isOpen={!!confirmState}
				onClose={() => setConfirmState(null)}
				onConfirm={() => {
					const action = confirmState?.action;
					setConfirmState(null);
					void action?.();
				}}
				title={confirmState?.title}
				bodyText={confirmState?.body}
				type={confirmState?.type ?? 'confirm'}
				confirmText={confirmState?.confirmText}
			/>
		</Box>
	);
};

export default Edit;
