import { httpGet, httpPost, httpPut, httpDelete } from './http';

export type PrintField = {
	path: string;
	label: string;
	dataType: string;
	description?: string | null;
};

export type PrintDocumentDefinition = {
	code: string;
	name: string;
	description: string;
	modelType: string;
	supportedPaperCodes: string[];
	fields: PrintField[];
};

export type PrintTemplateListItem = {
	id: string;
	code: string;
	name: string;
	description?: string | null;
	isActive: boolean;
	publishedVersion?: number | null;
	lastModified?: string | null;
	lastModifiedBy?: string | null;
	isGlobal: boolean;
};

export type PrintTemplateVersion = {
	id: string;
	version: number;
	content: string;
	cssContent?: string | null;
	status: string;
	publishedTime?: string | null;
	publishedBy?: string | null;
	dateCreated: string;
	createdBy?: string | null;
	/** Null = bản hệ thống (global); có giá trị = bản của cửa hàng (được sửa). */
	companyId?: string | null;
};

export type PrintTemplateDetail = {
	id: string;
	code: string;
	name: string;
	description?: string | null;
	isActive: boolean;
	isGlobal: boolean;
	versions: PrintTemplateVersion[];
};

export type PrintPaperProfile = {
	id: string;
	code: string;
	name: string;
	widthMm: number;
	heightMm: number;
	orientation: string;
	marginTopMm: number;
	marginRightMm: number;
	marginBottomMm: number;
	marginLeftMm: number;
	companyId?: string | null;
};

export type PrintRenderResult = {
	html: string;
	templateCode: string;
	templateVersion: number;
	paperProfileCode: string;
};

export type PrintValidationResult = { isValid: boolean; errors: string[] };

export const getPrintTemplates = async (isActive?: boolean) => {
	const { data } = await httpGet<PrintTemplateListItem[]>('/print-templates', { params: { isActive } });
	return data ?? [];
};

export const getPrintTemplateDetail = async (id: string) => {
	const { data } = await httpGet<PrintTemplateDetail>(`/print-templates/${id}`);
	return data;
};

export const getPrintDocumentDefinitions = async () => {
	const { data } = await httpGet<PrintDocumentDefinition[]>('/print-document-definitions');
	return data ?? [];
};

export const getPrintPaperProfiles = async () => {
	const { data } = await httpGet<PrintPaperProfile[]>('/print-paper-profiles');
	return data ?? [];
};

export const createPrintTemplate = async (payload: {
	code: string;
	name: string;
	description?: string | null;
	content: string;
	cssContent?: string | null;
}) => {
	const { data } = await httpPost<{ id: string }>('/print-templates', payload);
	return data.id;
};

export const updatePrintTemplateMeta = async (
	id: string,
	payload: { name: string; description?: string | null; isActive: boolean }
) => {
	await httpPut(`/print-templates/${id}`, payload);
};

export const getPrintAssignments = async (templateId: string) => {
	const { data } = await httpGet<
		{ id: string; templateId: string; templateVersionId: string; templateVersion: number; paperProfileId: string; paperProfileCode: string; isDefault: boolean }[]
	>('/print-template-assignments', { params: { templateId } });
	return data ?? [];
};

export const createPrintVersion = async (templateId: string, fromVersionId?: string) => {
	const { data } = await httpPost<{ id: string }>(`/print-templates/${templateId}/versions`, { fromVersionId });
	return data.id;
};

export const updatePrintVersion = async (versionId: string, content: string, cssContent?: string | null) => {
	await httpPut(`/print-template-versions/${versionId}`, { content, cssContent });
};

export const validatePrintVersion = async (versionId: string) => {
	const { data } = await httpPost<PrintValidationResult>(`/print-template-versions/${versionId}/validate`);
	return data;
};

export const previewPrintVersion = async (versionId: string, opts?: { recordId?: string; paperCode?: string }) => {
	const { data } = await httpPost<PrintRenderResult>(
		`/print-template-versions/${versionId}/preview`,
		undefined,
		{ params: opts }
	);
	return data;
};

export const publishPrintVersion = async (versionId: string, paperProfileId?: string) => {
	await httpPost(`/print-template-versions/${versionId}/publish`, undefined, { params: { paperProfileId } });
};

export const rollbackPrintVersion = async (versionId: string) => {
	const { data } = await httpPost<{ id: string }>(`/print-template-versions/${versionId}/rollback`);
	return data.id;
};

export const renderPrint = async (
	templateCode: string,
	recordId?: string,
	paperCode?: string,
	printType?: 'Receive' | 'Delivery'
) => {
	const { data } = await httpPost<PrintRenderResult>('/print/render', {
		templateCode,
		recordId,
		paperCode,
		printType,
	});
	return data;
};

export const createPaperProfile = async (payload: Omit<PrintPaperProfile, 'id' | 'companyId'>) => {
	const { data } = await httpPost<{ id: string }>('/print-paper-profiles', payload);
	return data.id;
};

export const updatePaperProfile = async (id: string, payload: Omit<PrintPaperProfile, 'id' | 'companyId' | 'code'>) => {
	await httpPut(`/print-paper-profiles/${id}`, payload);
};

export const deletePaperProfile = async (id: string) => {
	await httpDelete(`/print-paper-profiles/${id}`);
};
