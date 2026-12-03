/**
 * Template builder cho laundry_invoice: sinh nội dung Scriban + HTML từ options (checkbox),
 * options lưu nhúng trong comment đầu content để parse lại khi mở editor.
 * Content không chứa marker (chỉnh tay) → parse null → chế độ nâng cao (editor HTML thô).
 * ponytail: builder chỉ cho laundry_invoice; định nghĩa tài liệu mới dùng editor nâng cao.
 */

export type PrintBuilderOptions = {
	fontSize: 'small' | 'medium' | 'large';
	/** '' = dùng {{ o.invoice.title }} theo phiếu (Nhận/Giao). */
	titleOverride: string;
	showCompanyPhone: boolean;
	showCompanyAddress: boolean;
	showOrderCode: boolean;
	showOrderDate: boolean;
	showCustomerName: boolean;
	showCustomerPhone: boolean;
	showCustomerAddress: boolean;
	showNotes: boolean;
	showColIndex: boolean;
	showColUnitPrice: boolean;
	showColUnit: boolean;
	showPaid: boolean;
	showRemaining: boolean;
	tableStyle: 'bordered' | 'minimal';
};

export const defaultBuilderOptions: PrintBuilderOptions = {
	fontSize: 'medium',
	titleOverride: '',
	showCompanyPhone: true,
	showCompanyAddress: true,
	showOrderCode: true,
	showOrderDate: true,
	showCustomerName: true,
	showCustomerPhone: true,
	showCustomerAddress: true,
	showNotes: true,
	showColIndex: true,
	showColUnitPrice: true,
	showColUnit: true,
	showPaid: true,
	showRemaining: true,
	tableStyle: 'bordered',
};

const MARKER = 'klaundry-print-builder';

const escapeHtml = (s: string) =>
	s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');

const fontSizePx: Record<PrintBuilderOptions['fontSize'], string> = {
	small: '11px',
	medium: '12px',
	large: '14px',
};

/** Sinh toàn bộ content = marker blob + HTML/Scriban. */
export function buildTemplate(options: PrintBuilderOptions): string {
	const o: PrintBuilderOptions = { ...defaultBuilderOptions, ...options };
	const title = o.titleOverride.trim()
		? escapeHtml(o.titleOverride.trim())
		: '{{ o.invoice.title }}';

	const cols: string[] = [];
	if (o.showColIndex) cols.push('        <th class="center">STT</th>');
	cols.push('        <th>Dịch vụ</th>');
	cols.push('        <th class="right">SL</th>');
	if (o.showColUnitPrice) cols.push('        <th class="right">Đơn giá</th>');
	cols.push('        <th class="right">Thành tiền</th>');

	const rows: string[] = [];
	if (o.showColIndex) rows.push('        <td class="center">{{ line.index }}</td>');
	rows.push('        <td>{{ line.name }}</td>');
	const qty = o.showColUnit
		? '{{ line.quantity }} {{ line.unit }}'
		: '{{ line.quantity }}';
	rows.push(`        <td class="right">${qty}</td>`);
	if (o.showColUnitPrice) rows.push(`        <td class="right">{{ line.unitPrice | money }}</td>`);
	rows.push(`        <td class="right">{{ line.totalPrice | money }}</td>`);

	const totals: string[] = [];
	totals.push('    <tr>');
	totals.push('      <td>Tổng tiền</td>');
	totals.push('      <td class="right total-strong">{{ o.invoice.totalAmount | money }}</td>');
	totals.push('    </tr>');
	if (o.showPaid) {
		totals.push('    <tr>');
		totals.push('      <td>Đã thanh toán</td>');
		totals.push('      <td class="right">{{ o.invoice.paidAmount | money }}</td>');
		totals.push('    </tr>');
	}
	if (o.showRemaining) {
		totals.push('    <tr>');
		totals.push('      <td>Còn lại</td>');
		totals.push('      <td class="right">{{ o.invoice.remainingAmount | money }}</td>');
		totals.push('    </tr>');
	}

	const html = `<div class="doc pl-root">
  <style>
    .pl-root { font-size: ${fontSizePx[o.fontSize]}; }
    .pl-root h1 { font-size: 1.3em; margin: 0 0 4px; }
    .pl-root h2 { font-size: 1.2em; margin: 0 0 4px; }
    .pl-items.minimal th, .pl-items.minimal td { border: none; border-bottom: 1px dashed #ddd; }
    .pl-items.minimal thead th { border-bottom: 1px solid #999; }
  </style>
  <div class="doc-header">
    <div>
      <h1>{{ o.company.name }}</h1>${o.showCompanyAddress ? `\n      <div class="muted">{{ o.company.address }}</div>` : ''}${o.showCompanyPhone ? `\n      <div class="muted">ĐT: {{ o.company.phone }}</div>` : ''}
    </div>
    <div class="right">
      <h2>${title}</h2>${o.showOrderCode ? `\n      <div class="muted">Mã: {{ o.invoice.code }}</div>` : ''}${o.showOrderDate ? `\n      <div class="muted">Ngày: {{ fmt_date o.invoice.orderDate "dd/MM/yyyy HH:mm" }}</div>` : ''}
    </div>
  </div>
${o.showCustomerName || o.showCustomerPhone || o.showCustomerAddress ? `
  <div>${o.showCustomerName ? '<strong>Khách hàng:</strong> {{ o.customer.displayName }}' : ''}</div>` : ''}${o.showCustomerPhone || o.showCustomerAddress ? `
  <div class="muted">${o.showCustomerPhone ? '{{ o.customer.phone }}' : ''}${o.showCustomerPhone && o.showCustomerAddress ? ' — ' : ''}${o.showCustomerAddress ? '{{ o.customer.address }}' : ''}</div>` : ''

}
  <table class="items pl-items ${o.tableStyle}">
    <thead>
      <tr>
${cols.join('\n')}
      </tr>
    </thead>
    <tbody>
    {{ for line in o.lines }}
      <tr>
${rows.join('\n')}
      </tr>
    {{ end }}
    </tbody>
  </table>

  <table class="totals">
${totals.join('\n')}
  </table>
${o.showNotes ? `
  {{ if o.invoice.notes }}<div class="muted">Ghi chú: {{ o.invoice.notes }}</div>{{ end }}` : ''}
</div>
`;

	return `<!--${MARKER}:${JSON.stringify(o)}-->\n${html}`;
}

/** Tách options từ content; không có marker/JSON hỏng → null (content chỉnh tay). */
export function parseOptions(content: string | null | undefined): PrintBuilderOptions | null {
	if (!content) return null;
	const start = content.indexOf(`<!--${MARKER}:`);
	if (start === -1) return null;
	const jsonStart = start + MARKER.length + 5; // sau '<!--' + MARKER + ':'
	const end = content.indexOf('-->', jsonStart);
	if (end === -1) return null;
	try {
		const raw = JSON.parse(content.slice(jsonStart, end));
		return { ...defaultBuilderOptions, ...raw };
	} catch {
		return null;
	}
}

/** Content hiện tại có phải do builder sinh (chưa chỉnh tay)? */
export function isBuilderContent(content: string): boolean {
	const opts = parseOptions(content);
	return opts != null && buildTemplate(opts) === content;
}
