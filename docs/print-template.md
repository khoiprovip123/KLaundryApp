<!DOCTYPE html><html lang="vi"><head>
  <meta charset="UTF-8">
  <meta name="viewport" content="width=device-width, initial-scale=1.0">
  <title>KLaundryApp — Quản lý &amp; Tùy chỉnh Mẫu in</title>
  <script src="https://cdn.tailwindcss.com?plugins=forms,container-queries"></script>
  <script id="tailwind-config">/** @type {import('tailwindcss').Config} */
globalThis.tailwind = globalThis.tailwind || {};
globalThis.tailwind.config = {
  darkMode: 'class',
  theme: {
    extend: {
      colors: {
        'primary': '#2563EB',
        'on-primary': '#FFFFFF',
        'primary-container': '#EFF6FF',
        'on-primary-container': '#1D4ED8',
        'secondary': '#0D9488',
        'on-secondary': '#1D1D1D',
        'secondary-container': '#CCFBF1',
        'on-secondary-container': '#0F766E',
        'tertiary': '#9333EA',
        'on-tertiary': '#FFFFFF',
        'tertiary-container': '#F3E8FF',
        'on-tertiary-container': '#6B21A8',
        'success': '#15803D',
        'on-success': '#FFFFFF',
        'success-container': '#DCFCE7',
        'on-success-container': '#166534',
        'warning': '#C2410C',
        'on-warning': '#FFFFFF',
        'warning-container': '#FFEDD5',
        'on-warning-container': '#9A3412',
        'error': '#DC2626',
        'on-error': '#FFFFFF',
        'error-container': '#FEE2E2',
        'on-error-container': '#991B1B',
        'surface': '#F8FAFC',
        'surface-container-lowest': '#FFFFFF',
        'surface-container-low': '#F1F5F9',
        'surface-container': '#E2E8F0',
        'surface-container-high': '#CBD5E1',
        'on-surface': '#0F172A',
        'on-surface-variant': '#475569',
        'outline': '#64748B',
        'outline-variant': '#E2E8F0',
      },
      borderRadius: {
        'sm': '4px',
        'DEFAULT': '6px',
        'md': '8px',
        'lg': '12px',
        'xl': '16px',
        'full': '9999px',
      },
      spacing: {
        'gutter-xs': '4px',
        'gutter-sm': '8px',
        'gutter-md': '12px',
        'gutter-lg': '16px',
        'gutter-xl': '24px',
        'section': '32px',
        'page-margin': '16px',
      },
      fontFamily: {
        'headline': ['"Archivo"', 'sans-serif'],
        'title': ['"Reddit Sans"', 'sans-serif'],
        'body': ['"Reddit Sans"', 'sans-serif'],
        'label': ['"Reddit Sans"', 'sans-serif'],
        'mono': ['"Spline Sans Mono"', 'monospace'],
      },
      fontSize: {
        'headline-lg': ['22px', { lineHeight: '28px', letterSpacing: '-0.3px', fontWeight: '700' }],
        'headline-md': ['16px', { lineHeight: '24px', letterSpacing: '-0.1px', fontWeight: '600' }],
        'title-sm': ['14px', { lineHeight: '20px', letterSpacing: '0px', fontWeight: '600' }],
        'body-md': ['14px', { lineHeight: '20px', letterSpacing: '0px', fontWeight: '400' }],
        'body-sm': ['12px', { lineHeight: '18px', letterSpacing: '0px', fontWeight: '400' }],
        'label-lg': ['14px', { lineHeight: '20px', letterSpacing: '0px', fontWeight: '600' }],
        'label-sm': ['12px', { lineHeight: '16px', letterSpacing: '0.1px', fontWeight: '500' }],
        'mono-sm': ['12px', { lineHeight: '18px', letterSpacing: '0px', fontWeight: '500' }],
      },
      transitionDuration: {
        'state-change': '100ms',
        'surface-enter': '180ms',
      },
      transitionDelay: {
        'state-change': '0ms',
        'surface-enter': '0ms',
      },
      transitionTimingFunction: {
        'state-change': 'ease-out',
        'surface-enter': 'cubic-bezier(0.2, 0, 0, 1)',
      },
    },
  },
};
if (typeof module !== 'undefined') module.exports = globalThis.tailwind.config;
</script>
  <link href="https://fonts.googleapis.com/css2?family=Archivo:wght@600;700&amp;family=Reddit+Sans:wght@400;500;600&amp;family=Spline+Sans+Mono:wght@500&amp;display=swap" rel="stylesheet">
  <link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=block" rel="stylesheet">
  <style>
    [hidden] {
      display: none !important;
    }
    .material-symbols-outlined {
      display: inline-block;
      width: 1em;
      height: 1em;
      line-height: 1 !important;
      box-sizing: content-box;
      overflow: hidden;
      white-space: nowrap;
      direction: ltr;
      vertical-align: middle;
    }
    .paper-sheet-shadow {
      box-shadow: 0 4px 20px rgba(15, 23, 42, 0.08);
    }
  </style>
</head>
<body class="bg-surface text-on-surface font-body min-h-[1024px] flex flex-col" data-stitch-vh="min-h-[1024px]===min-h-screen">

  <!-- Top Studio Header -->
  <header class="bg-surface-container-lowest border-b border-outline-variant px-gutter-lg py-gutter-md sticky top-0 z-20">
    <div class="flex flex-wrap items-center justify-between gap-gutter-md">
      <!-- Left: Brand + Active Template Switcher -->
      <div class="flex flex-wrap items-center gap-gutter-md">
        <div class="flex items-center gap-gutter-sm">
          <div class="w-8 h-8 rounded bg-primary text-on-primary flex items-center justify-center">
            <span class="material-symbols-outlined text-[18px]" aria-hidden="true">print</span>
          </div>
          <div class="flex flex-col">
            <span data-design-text-token="title-sm" class="font-title text-title-sm text-on-surface leading-none">KLaundryApp</span>
            <span data-design-text-token="label-sm" class="font-label text-label-sm text-on-surface-variant">Thiết kế mẫu in</span>
          </div>
        </div>

        <div class="h-6 w-px bg-outline-variant hidden sm:block" aria-hidden="true"></div>

        <!-- Template Selector -->
        <div class="flex items-center gap-gutter-sm">
          <select id="template-select" aria-label="Chọn loại chứng từ" class="rounded bg-surface-container-low border border-outline-variant px-gutter-md py-1.5 font-title text-title-sm text-on-surface focus:border-primary focus-visible:ring-2 focus-visible:ring-primary focus:outline-none">
            <option value="laundry_invoice">Hóa đơn giặt ủi (laundry_invoice)</option>
            <option value="payment_receipt">Phiếu thu thanh toán (payment_receipt)</option>
            <option value="laundry_intake">Phiếu nhận đồ giặt (laundry_intake)</option>
          </select>

          <!-- Status Badges -->
          <span data-component-id="badge-success" data-component-type="badge" data-component-variant="success" role="status" class="inline-flex items-center gap-gutter-xs px-gutter-sm py-0.5 rounded-full bg-success-container text-on-success-container font-label text-label-sm">
            <span class="w-1.5 h-1.5 rounded-full bg-success" aria-hidden="true"></span>
            <span id="published-badge-text" data-design-text-token="label-sm" class="font-label text-label-sm">Đang dùng v3</span>
          </span>

          <span id="draft-badge" data-component-id="badge-warning" data-component-type="badge" data-component-variant="warning" role="status" class="inline-flex items-center gap-gutter-xs px-gutter-sm py-0.5 rounded-full bg-warning-container text-on-warning-container font-label text-label-sm">
            <span class="w-1.5 h-1.5 rounded-full bg-warning" aria-hidden="true"></span>
            <span id="draft-badge-text" data-design-text-token="label-sm" class="font-label text-label-sm">Đang sửa nháp v4</span>
          </span>
        </div>
      </div>

      <!-- Right: Studio Actions -->
      <div class="flex flex-wrap items-center gap-gutter-sm">
        <div class="flex items-center gap-gutter-xs mr-gutter-xs">
          <button id="btn-undo" data-component-id="button-icon" data-component-type="button" data-component-variant="icon" type="button" aria-label="Hoàn tác" title="Hoàn tác (Ctrl+Z)" class="inline-flex items-center justify-center w-8 h-8 rounded text-on-surface-variant hover:bg-surface-container-low hover:text-on-surface focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary transition-colors duration-state-change ease-state-change">
            <span class="material-symbols-outlined text-[18px]" aria-hidden="true">undo</span>
          </button>
          <button id="btn-redo" data-component-id="button-icon" data-component-type="button" data-component-variant="icon" type="button" aria-label="Làm lại" title="Làm lại (Ctrl+Y)" class="inline-flex items-center justify-center w-8 h-8 rounded text-on-surface-variant hover:bg-surface-container-low hover:text-on-surface focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary transition-colors duration-state-change ease-state-change">
            <span class="material-symbols-outlined text-[18px]" aria-hidden="true">redo</span>
          </button>
        </div>

        <button id="btn-validate" data-component-id="button-secondary" data-component-type="button" data-component-variant="secondary" type="button" class="inline-flex items-center justify-center gap-gutter-xs px-gutter-md py-1.5 rounded bg-surface-container-lowest text-on-surface border border-outline-variant font-label text-label-sm hover:bg-surface-container-low focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary transition-colors duration-state-change ease-state-change">
          <span class="material-symbols-outlined text-[16px] text-secondary" aria-hidden="true">fact_check</span>
          <span data-design-text-token="label-sm" class="font-label text-label-sm">Kiểm tra lỗi</span>
        </button>

        <button id="btn-save-draft" data-component-id="button-secondary" data-component-type="button" data-component-variant="secondary" type="button" class="inline-flex items-center justify-center gap-gutter-xs px-gutter-md py-1.5 rounded bg-surface-container-lowest text-on-surface border border-outline-variant font-label text-label-sm hover:bg-surface-container-low focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary transition-colors duration-state-change ease-state-change">
          <span class="material-symbols-outlined text-[16px] text-on-surface-variant" aria-hidden="true">save</span>
          <span data-design-text-token="label-sm" class="font-label text-label-sm">Lưu nháp</span>
        </button>

        <button id="btn-print-test" data-component-id="button-with-icon" data-component-type="button" data-component-variant="with-icon" type="button" class="inline-flex items-center justify-center gap-gutter-xs px-gutter-md py-1.5 rounded bg-primary-container text-on-primary-container font-label text-label-sm hover:bg-surface-container focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary transition-colors duration-state-change ease-state-change">
          <span class="material-symbols-outlined text-[16px]" aria-hidden="true">print</span>
          <span data-design-text-token="label-sm" class="font-label text-label-sm">In thử</span>
        </button>

        <button id="btn-publish" data-component-id="button-primary" data-component-type="button" data-component-variant="primary" type="button" class="inline-flex items-center justify-center gap-gutter-xs px-gutter-lg py-1.5 rounded bg-primary text-on-primary font-label text-label-lg hover:bg-on-primary-container focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary focus-visible:ring-offset-2 transition-colors duration-state-change ease-state-change">
          <span class="material-symbols-outlined text-[16px]" aria-hidden="true">publish</span>
          <span data-design-text-token="label-lg" class="font-label text-label-lg">Phát hành</span>
        </button>
      </div>
    </div>
  </header>

  <!-- Main 3-Pane Studio Workspace -->
  <main class="flex-1 grid grid-cols-1 lg:grid-cols-[296px_minmax(0,1fr)_430px] divide-y lg:divide-y-0 lg:divide-x divide-outline-variant">

    <!-- LEFT PANE: Keyword Picker & Quick Blocks (No-Code Friendly) -->
    <aside class="bg-surface-container-lowest flex flex-col">
      <div class="p-gutter-md border-b border-outline-variant flex flex-col gap-gutter-sm">
        <div class="flex items-center justify-between">
          <h2 data-design-text-token="headline-md" class="font-headline text-headline-md text-on-surface">Chèn dữ liệu</h2>
          <span data-design-text-token="label-sm" class="font-label text-label-sm text-on-surface-variant">Bấm để chèn</span>
        </div>

        <!-- Search Keywords -->
        <div data-component-id="input-field-icon" data-component-type="input-field" data-component-variant="with-icon" class="relative flex items-center w-full">
          <span class="material-symbols-outlined text-[16px] text-outline absolute left-2.5 pointer-events-none" aria-hidden="true">search</span>
          <input id="keyword-search" type="search" aria-label="Tìm trường dữ liệu" placeholder="Tìm tên khách, tổng tiền..." class="w-full pl-8 pr-gutter-md py-1.5 rounded bg-surface border border-outline-variant text-on-surface placeholder:text-outline font-body text-body-sm focus:border-primary focus-visible:ring-2 focus-visible:ring-primary focus:outline-none">
        </div>
      </div>

      <div class="p-gutter-md flex flex-col gap-gutter-lg overflow-y-auto">
        <!-- Quick No-Code Blocks -->
        <section aria-labelledby="quick-blocks-heading">
          <h3 id="quick-blocks-heading" data-design-text-token="label-sm" class="font-label text-label-sm text-on-surface-variant mb-gutter-sm">
            Khối dựng sẵn (không cần viết mã)
          </h3>
          <div class="grid grid-cols-2 gap-gutter-xs">
            <button type="button" data-insert-snippet="table-services" class="flex items-center gap-gutter-xs p-gutter-sm rounded bg-primary-container text-on-primary-container hover:bg-surface-container text-left focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary transition-colors duration-state-change ease-state-change">
              <span class="material-symbols-outlined text-[16px] shrink-0" aria-hidden="true">table_rows</span>
              <span data-design-text-token="label-sm" class="font-label text-label-sm">Bảng dịch vụ</span>
            </button>
            <button type="button" data-insert-snippet="discount-condition" class="flex items-center gap-gutter-xs p-gutter-sm rounded bg-tertiary-container text-on-tertiary-container hover:bg-surface-container text-left focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary transition-colors duration-state-change ease-state-change">
              <span class="material-symbols-outlined text-[16px] shrink-0" aria-hidden="true">alt_route</span>
              <span data-design-text-token="label-sm" class="font-label text-label-sm">Nếu giảm giá</span>
            </button>
            <button type="button" data-insert-snippet="format-currency" class="flex items-center gap-gutter-xs p-gutter-sm rounded bg-surface-container-low text-on-surface hover:bg-surface-container text-left focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary transition-colors duration-state-change ease-state-change">
              <span class="material-symbols-outlined text-[16px] shrink-0 text-secondary" aria-hidden="true">payments</span>
              <span data-design-text-token="label-sm" class="font-label text-label-sm">Số tiền VNĐ</span>
            </button>
            <button type="button" data-insert-snippet="current-datetime" class="flex items-center gap-gutter-xs p-gutter-sm rounded bg-surface-container-low text-on-surface hover:bg-surface-container text-left focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary transition-colors duration-state-change ease-state-change">
              <span class="material-symbols-outlined text-[16px] shrink-0 text-on-surface-variant" aria-hidden="true">schedule</span>
              <span data-design-text-token="label-sm" class="font-label text-label-sm">Ngày giờ in</span>
            </button>
          </div>
        </section>

        <!-- Grouped Metadata Keywords -->
        <div id="keyword-groups" class="flex flex-col gap-gutter-md">
          <!-- Group: Company -->
          <section class="keyword-group" data-group="company">
            <h3 data-design-text-token="label-sm" class="font-label text-label-sm text-on-surface-variant mb-gutter-xs flex items-center gap-gutter-xs">
              <span class="material-symbols-outlined text-[15px]" aria-hidden="true">storefront</span>
              <span>Thông tin cửa hàng</span>
            </h3>
            <div class="flex flex-col gap-gutter-xs">
              <button type="button" data-keyword="{{ o.company.name }}" data-label="Tên cửa hàng" class="keyword-item flex items-center justify-between px-gutter-sm py-1.5 rounded border border-outline-variant bg-surface hover:border-primary hover:bg-primary-container text-left transition-colors duration-state-change">
                <span data-design-text-token="body-sm" class="font-body text-body-sm text-on-surface">Tên cửa hàng</span>
                <span data-design-text-token="mono-sm" class="font-mono text-mono-sm text-on-surface-variant">company.name</span>
              </button>
              <button type="button" data-keyword="{{ o.company.phone }}" data-label="Số điện thoại" class="keyword-item flex items-center justify-between px-gutter-sm py-1.5 rounded border border-outline-variant bg-surface hover:border-primary hover:bg-primary-container text-left transition-colors duration-state-change">
                <span data-design-text-token="body-sm" class="font-body text-body-sm text-on-surface">Số điện thoại</span>
                <span data-design-text-token="mono-sm" class="font-mono text-mono-sm text-on-surface-variant">company.phone</span>
              </button>
              <button type="button" data-keyword="{{ o.company.address }}" data-label="Địa chỉ" class="keyword-item flex items-center justify-between px-gutter-sm py-1.5 rounded border border-outline-variant bg-surface hover:border-primary hover:bg-primary-container text-left transition-colors duration-state-change">
                <span data-design-text-token="body-sm" class="font-body text-body-sm text-on-surface">Địa chỉ tiệm</span>
                <span data-design-text-token="mono-sm" class="font-mono text-mono-sm text-on-surface-variant">company.address</span>
              </button>
            </div>
          </section>

          <!-- Group: Customer -->
          <section class="keyword-group" data-group="customer">
            <h3 data-design-text-token="label-sm" class="font-label text-label-sm text-on-surface-variant mb-gutter-xs flex items-center gap-gutter-xs">
              <span class="material-symbols-outlined text-[15px]" aria-hidden="true">person</span>
              <span>Khách hàng</span>
            </h3>
            <div class="flex flex-col gap-gutter-xs">
              <button type="button" data-keyword="{{ o.customer.name }}" data-label="Tên khách hàng" class="keyword-item flex items-center justify-between px-gutter-sm py-1.5 rounded border border-outline-variant bg-surface hover:border-primary hover:bg-primary-container text-left transition-colors duration-state-change">
                <span data-design-text-token="body-sm" class="font-body text-body-sm text-on-surface">Tên khách hàng</span>
                <span data-design-text-token="mono-sm" class="font-mono text-mono-sm text-on-surface-variant">customer.name</span>
              </button>
              <button type="button" data-keyword="{{ o.customer.phone }}" data-label="SĐT khách hàng" class="keyword-item flex items-center justify-between px-gutter-sm py-1.5 rounded border border-outline-variant bg-surface hover:border-primary hover:bg-primary-container text-left transition-colors duration-state-change">
                <span data-design-text-token="body-sm" class="font-body text-body-sm text-on-surface">SĐT khách hàng</span>
                <span data-design-text-token="mono-sm" class="font-mono text-mono-sm text-on-surface-variant">customer.phone</span>
              </button>
            </div>
          </section>

          <!-- Group: Document & Payment -->
          <section class="keyword-group" data-group="invoice">
            <h3 data-design-text-token="label-sm" class="font-label text-label-sm text-on-surface-variant mb-gutter-xs flex items-center gap-gutter-xs">
              <span class="material-symbols-outlined text-[15px]" aria-hidden="true">receipt_long</span>
              <span>Hóa đơn &amp; Thanh toán</span>
            </h3>
            <div class="flex flex-col gap-gutter-xs">
              <button type="button" data-keyword="{{ o.invoice.code }}" data-label="Mã hóa đơn" class="keyword-item flex items-center justify-between px-gutter-sm py-1.5 rounded border border-outline-variant bg-surface hover:border-primary hover:bg-primary-container text-left transition-colors duration-state-change">
                <span data-design-text-token="body-sm" class="font-body text-body-sm text-on-surface">Mã hóa đơn</span>
                <span data-design-text-token="mono-sm" class="font-mono text-mono-sm text-on-surface-variant">invoice.code</span>
              </button>
              <button type="button" data-keyword="{{ o.invoice.created_at | date.to_string &#34;%d/%m/%Y %H:%M&#34; }}" data-label="Ngày tạo đơn" class="keyword-item flex items-center justify-between px-gutter-sm py-1.5 rounded border border-outline-variant bg-surface hover:border-primary hover:bg-primary-container text-left transition-colors duration-state-change">
                <span data-design-text-token="body-sm" class="font-body text-body-sm text-on-surface">Ngày tạo đơn</span>
                <span data-design-text-token="mono-sm" class="font-mono text-mono-sm text-on-surface-variant">created_at</span>
              </button>
              <button type="button" data-keyword="{{ o.invoice.total_amount | math.format &#34;N0&#34; }} ₫" data-label="Tổng tiền" class="keyword-item flex items-center justify-between px-gutter-sm py-1.5 rounded border border-outline-variant bg-surface hover:border-primary hover:bg-primary-container text-left transition-colors duration-state-change">
                <span data-design-text-token="body-sm" class="font-body text-body-sm text-on-surface">Tổng thanh toán</span>
                <span data-design-text-token="mono-sm" class="font-mono text-mono-sm text-on-surface-variant">total_amount</span>
              </button>
              <button type="button" data-keyword="{{ o.payments.paid_amount | math.format &#34;N0&#34; }} ₫" data-label="Đã thanh toán" class="keyword-item flex items-center justify-between px-gutter-sm py-1.5 rounded border border-outline-variant bg-surface hover:border-primary hover:bg-primary-container text-left transition-colors duration-state-change">
                <span data-design-text-token="body-sm" class="font-body text-body-sm text-on-surface">Khách đã trả</span>
                <span data-design-text-token="mono-sm" class="font-mono text-mono-sm text-on-surface-variant">paid_amount</span>
              </button>
            </div>
          </section>
        </div>
      </div>
    </aside>

    <!-- CENTER PANE: Template Editor (Visual + HTML/Scriban) -->
    <section class="bg-surface flex flex-col min-w-0">
      <!-- Editor Toolbar -->
      <div class="bg-surface-container-lowest border-b border-outline-variant px-gutter-lg py-gutter-sm flex flex-wrap items-center justify-between gap-gutter-sm">
        <!-- Mode Switcher (Visual vs Code) -->
        <div role="tablist" aria-label="Chế độ soạn thảo" class="inline-flex items-center gap-gutter-xs p-1 rounded-md bg-surface-container-low border border-outline-variant">
          <button role="tab" id="tab-visual" aria-selected="true" aria-controls="panel-visual" tabindex="0" class="px-gutter-md py-1 rounded bg-surface-container-lowest text-on-surface font-label text-label-sm shadow-sm transition-colors duration-state-change ease-state-change">
            <span data-design-text-token="label-sm" class="font-label text-label-sm">Trực quan</span>
          </button>
          <button role="tab" id="tab-code" aria-selected="false" aria-controls="panel-code" tabindex="-1" class="px-gutter-md py-1 rounded text-on-surface-variant hover:text-on-surface font-label text-label-sm transition-colors duration-state-change ease-state-change">
            <span data-design-text-token="label-sm" class="font-label text-label-sm">Mã HTML / Scriban</span>
          </button>
        </div>

        <!-- Simple Rich Formatting Controls -->
        <div class="flex items-center gap-gutter-xs" aria-label="Định dạng văn bản">
          <button type="button" data-format="bold" title="In đậm" aria-label="In đậm" class="w-8 h-8 rounded flex items-center justify-center text-on-surface-variant hover:bg-surface-container-low hover:text-on-surface">
            <span class="material-symbols-outlined text-[18px]" aria-hidden="true">format_bold</span>
          </button>
          <button type="button" data-format="italic" title="In nghiêng" aria-label="In nghiêng" class="w-8 h-8 rounded flex items-center justify-center text-on-surface-variant hover:bg-surface-container-low hover:text-on-surface">
            <span class="material-symbols-outlined text-[18px]" aria-hidden="true">format_italic</span>
          </button>
          <div class="h-4 w-px bg-outline-variant mx-1" aria-hidden="true"></div>
          <button type="button" data-format="align-left" title="Căn trái" aria-label="Căn trái" class="w-8 h-8 rounded flex items-center justify-center text-on-surface-variant hover:bg-surface-container-low hover:text-on-surface">
            <span class="material-symbols-outlined text-[18px]" aria-hidden="true">format_align_left</span>
          </button>
          <button type="button" data-format="align-center" title="Căn giữa" aria-label="Căn giữa" class="w-8 h-8 rounded flex items-center justify-center text-on-surface-variant hover:bg-surface-container-low hover:text-on-surface">
            <span class="material-symbols-outlined text-[18px]" aria-hidden="true">format_align_center</span>
          </button>
          <button type="button" data-format="divider" title="Chèn đường kẻ" aria-label="Chèn đường kẻ" class="w-8 h-8 rounded flex items-center justify-center text-on-surface-variant hover:bg-surface-container-low hover:text-on-surface">
            <span class="material-symbols-outlined text-[18px]" aria-hidden="true">horizontal_rule</span>
          </button>
        </div>
      </div>

      <!-- Validation Status Banner -->
      <div id="validation-banner" class="mx-gutter-lg mt-gutter-md px-gutter-md py-gutter-sm rounded-md bg-success-container text-on-success-container flex items-center justify-between gap-gutter-sm">
        <div class="flex items-center gap-gutter-sm">
          <span id="validation-icon" class="material-symbols-outlined text-[18px]" aria-hidden="true">check_circle</span>
          <span id="validation-message" data-design-text-token="body-sm" class="font-body text-body-sm">
            Cú pháp Scriban &amp; các trường dữ liệu hợp lệ. Sẵn sàng phát hành.
          </span>
        </div>
        <span data-design-text-token="mono-sm" class="font-mono text-mono-sm text-on-success-container">1.4 KB / 64 KB</span>
      </div>

      <!-- Editor Panel: Visual Mode -->
      <div role="tabpanel" id="panel-visual" aria-labelledby="tab-visual" tabindex="0" class="p-gutter-lg flex-1 flex flex-col gap-gutter-md">
        <div class="bg-surface-container-lowest border border-outline-variant rounded-md p-gutter-xl flex-1 flex flex-col gap-gutter-md">
          <p data-design-text-token="body-sm" class="font-body text-body-sm text-on-surface-variant pb-gutter-sm border-b border-outline-variant">
            Mẹo: Bấm trực tiếp vào văn bản bên dưới để sửa chữ, hoặc chọn trường dữ liệu ở cột trái để chèn vào vị trí con trỏ.
          </p>

          <!-- Editable Visual Canvas -->
          <div id="visual-editor" contenteditable="true" class="flex-1 outline-none font-body text-body-md text-on-surface leading-relaxed flex flex-col gap-gutter-md">
            <div class="text-center border-b border-dashed border-outline-variant pb-gutter-md">
              <div class="font-headline text-headline-md text-on-surface">
                <span contenteditable="false" class="inline-flex items-center px-2 py-0.5 rounded bg-primary-container text-on-primary-container font-mono text-mono-sm mx-0.5">{{ o.company.name }}</span>
              </div>
              <div class="text-body-sm text-on-surface-variant mt-1">
                ĐC: <span contenteditable="false" class="inline-flex items-center px-1.5 py-0.5 rounded bg-primary-container text-on-primary-container font-mono text-mono-sm">{{ o.company.address }}</span>
                — ĐT: <span contenteditable="false" class="inline-flex items-center px-1.5 py-0.5 rounded bg-primary-container text-on-primary-container font-mono text-mono-sm">{{ o.company.phone }}</span>
              </div>
            </div>

            <div class="text-center">
              <div class="font-headline text-headline-md text-on-surface">HÓA ĐƠN GIẶT ỦI</div>
              <div class="text-body-sm text-on-surface-variant">
                Số phiếu: <span contenteditable="false" class="inline-flex items-center px-1.5 py-0.5 rounded bg-primary-container text-on-primary-container font-mono text-mono-sm">{{ o.invoice.code }}</span>
                | Ngày: <span contenteditable="false" class="inline-flex items-center px-1.5 py-0.5 rounded bg-primary-container text-on-primary-container font-mono text-mono-sm">{{ o.invoice.created_at }}</span>
              </div>
            </div>

            <div class="bg-surface-container-low rounded p-gutter-md text-body-sm flex flex-col gap-1">
              <div>Khách hàng: <strong><span contenteditable="false" class="inline-flex items-center px-1.5 py-0.5 rounded bg-primary-container text-on-primary-container font-mono text-mono-sm">{{ o.customer.name }}</span></strong></div>
              <div>Điện thoại: <span contenteditable="false" class="inline-flex items-center px-1.5 py-0.5 rounded bg-primary-container text-on-primary-container font-mono text-mono-sm">{{ o.customer.phone }}</span></div>
            </div>

            <!-- Loop Block Visual Representation -->
            <div class="border border-outline-variant rounded p-gutter-md bg-surface">
              <div class="flex items-center justify-between mb-gutter-xs">
                <span class="inline-flex items-center gap-1 px-2 py-0.5 rounded bg-tertiary-container text-on-tertiary-container font-mono text-mono-sm">
                  Lặp từng dòng dịch vụ (o.lines)
                </span>
              </div>
              <div class="grid grid-cols-[1fr_120px_100px] gap-gutter-sm text-body-sm py-1 border-b border-outline-variant font-label text-on-surface-variant">
                <span>Tên dịch vụ</span>
                <span class="text-right">SL</span>
                <span class="text-right">Thành tiền</span>
              </div>
              <div class="grid grid-cols-[1fr_120px_100px] gap-gutter-sm text-body-sm py-1.5 items-center">
                <span class="font-mono text-mono-sm text-on-primary-container">{{ item.name }}</span>
                <span class="font-mono text-mono-sm text-on-primary-container text-right whitespace-nowrap">{{ item.quantity }}</span>
                <span class="font-mono text-mono-sm text-on-primary-container text-right whitespace-nowrap">{{ item.total }}</span>
              </div>
            </div>

            <div class="flex items-center justify-between pt-gutter-sm border-t border-outline-variant">
              <span class="font-title text-title-sm">Tổng thanh toán:</span>
              <span contenteditable="false" class="inline-flex items-center px-2 py-0.5 rounded bg-primary-container text-on-primary-container font-mono text-mono-sm">{{ o.invoice.total_amount | math.format &#34;N0&#34; }} ₫</span>
            </div>

            <div class="text-center text-body-sm text-on-surface-variant pt-gutter-sm">
              Cảm ơn quý khách đã sử dụng dịch vụ tại KLaundry!
            </div>
          </div>
        </div>
      </div>

      <!-- Editor Panel: Code Mode (Hidden by default) -->
      <div role="tabpanel" id="panel-code" aria-labelledby="tab-code" tabindex="0" hidden class="p-gutter-lg flex-1 flex flex-col">
        <textarea id="code-editor" aria-label="Mã HTML và Scriban" spellcheck="false" class="w-full flex-1 min-h-[520px] rounded-md border border-outline-variant bg-surface-container-lowest p-gutter-lg font-mono text-mono-sm text-on-surface leading-relaxed focus:border-primary focus-visible:ring-2 focus-visible:ring-primary focus:outline-none"></textarea>
      </div>
    </section>

    <!-- RIGHT PANE: Live Preview, Paper Settings & Version History -->
    <aside class="bg-surface-container-low flex flex-col">
      <!-- Right Pane Tabs -->
      <div class="bg-surface-container-lowest border-b border-outline-variant px-gutter-lg pt-gutter-md">
        <div role="tablist" aria-label="Bảng xem trước và cấu hình" class="flex items-center gap-gutter-lg">
          <button role="tab" id="tab-preview" aria-selected="true" aria-controls="panel-preview" tabindex="0" class="inline-flex items-center gap-gutter-xs pb-gutter-sm border-b-2 border-primary text-primary font-label text-label-sm">
            <span class="material-symbols-outlined text-[16px]" aria-hidden="true">visibility</span>
            <span data-design-text-token="label-sm" class="font-label text-label-sm">Xem trước</span>
          </button>
          <button role="tab" id="tab-paper" aria-selected="false" aria-controls="panel-paper" tabindex="-1" class="inline-flex items-center gap-gutter-xs pb-gutter-sm border-b-2 border-transparent text-on-surface-variant hover:text-on-surface font-label text-label-sm">
            <span class="material-symbols-outlined text-[16px]" aria-hidden="true">description</span>
            <span data-design-text-token="label-sm" class="font-label text-label-sm">Khổ giấy</span>
          </button>
          <button role="tab" id="tab-history" aria-selected="false" aria-controls="panel-history" tabindex="-1" class="inline-flex items-center gap-gutter-xs pb-gutter-sm border-b-2 border-transparent text-on-surface-variant hover:text-on-surface font-label text-label-sm">
            <span class="material-symbols-outlined text-[16px]" aria-hidden="true">history</span>
            <span data-design-text-token="label-sm" class="font-label text-label-sm">Lịch sử (4)</span>
          </button>
        </div>
      </div>

      <!-- TAB 1: Live Preview -->
      <div role="tabpanel" id="panel-preview" aria-labelledby="tab-preview" tabindex="0" class="p-gutter-lg flex-1 flex flex-col gap-gutter-md">
        <!-- Quick Paper Switcher & Sample Data Selector -->
        <div class="flex flex-wrap items-center justify-between gap-gutter-sm">
          <div class="inline-flex items-center gap-gutter-xs bg-surface-container-lowest p-1 rounded border border-outline-variant" role="group" aria-label="Chọn nhanh khổ giấy">
            <button type="button" data-paper-preset="K80" class="paper-pill px-2.5 py-1 rounded bg-primary text-on-primary font-mono text-mono-sm transition-colors">K80</button>
            <button type="button" data-paper-preset="A5" class="paper-pill px-2.5 py-1 rounded text-on-surface-variant hover:text-on-surface font-mono text-mono-sm transition-colors">A5</button>
            <button type="button" data-paper-preset="A4" class="paper-pill px-2.5 py-1 rounded text-on-surface-variant hover:text-on-surface font-mono text-mono-sm transition-colors">A4</button>
          </div>

          <select id="preview-data-source" aria-label="Nguồn dữ liệu xem trước" class="rounded bg-surface-container-lowest border border-outline-variant px-gutter-sm py-1 font-body text-body-sm text-on-surface focus:border-primary focus-visible:ring-2 focus-visible:ring-primary focus:outline-none">
            <option value="sample">Dữ liệu mẫu</option>
            <option value="HD-2026-089">Đơn thật #HD-2026-089</option>
          </select>
        </div>

        <!-- Simulated Paper Sheet Frame -->
        <div class="flex-1 flex justify-center items-start overflow-y-auto py-gutter-sm">
          <div id="paper-sheet" class="w-[310px] bg-surface-container-lowest text-on-surface border border-outline-variant rounded-sm paper-sheet-shadow p-gutter-xl transition-all duration-surface-enter">
            <div class="text-center border-b border-dashed border-outline-variant pb-gutter-md mb-gutter-md">
              <div id="pv-company-name" class="font-headline text-headline-md text-on-surface">GIẶT ỦI KLAUNDRY CHI NHÁNH 1</div>
              <div class="font-body text-body-sm text-on-surface-variant mt-0.5">128 Nguyễn Văn Cừ, Q.5, TP.HCM</div>
              <div class="font-body text-body-sm text-on-surface-variant">ĐT: 0903 842 119</div>
            </div>

            <div class="text-center mb-gutter-md">
              <div class="font-headline text-title-sm text-on-surface tracking-wide">HÓA ĐƠN GIẶT ỦI</div>
              <div class="font-mono text-mono-sm text-on-surface-variant mt-0.5 tabular-nums">HD-2026-089 • 03/12/2026 09:30</div>
            </div>

            <div class="text-body-sm text-on-surface mb-gutter-md flex flex-col gap-0.5">
              <div><span class="text-on-surface-variant">Khách hàng:</span> <strong>Nguyễn Minh Anh</strong></div>
              <div><span class="text-on-surface-variant">Điện thoại:</span> <span class="tabular-nums">0918 224 510</span></div>
            </div>

            <table class="w-full text-body-sm border-t border-b border-dashed border-outline-variant my-gutter-sm">
              <thead>
                <tr class="text-on-surface-variant border-b border-outline-variant">
                  <th class="text-left py-1.5 font-label font-medium">Dịch vụ</th>
                  <th class="text-right py-1.5 font-label font-medium">SL</th>
                  <th class="text-right py-1.5 font-label font-medium">Tiền</th>
                </tr>
              </thead>
              <tbody class="divide-y divide-outline-variant">
                <tr>
                  <td class="py-1.5">Giặt sấy quần áo</td>
                  <td class="py-1.5 text-right tabular-nums">4.5 kg</td>
                  <td class="py-1.5 text-right tabular-nums">90.000 ₫</td>
                </tr>
                <tr>
                  <td class="py-1.5">Giặt hấp áo vest</td>
                  <td class="py-1.5 text-right tabular-nums">2 cái</td>
                  <td class="py-1.5 text-right tabular-nums">100.000 ₫</td>
                </tr>
              </tbody>
            </table>

            <div class="flex flex-col gap-1 pt-gutter-sm text-body-sm">
              <div class="flex justify-between text-on-surface-variant">
                <span>Giảm giá thành viên</span>
                <span class="tabular-nums">-15.000 ₫</span>
              </div>
              <div class="flex justify-between font-title text-title-sm text-on-surface pt-1 border-t border-outline-variant">
                <span>Tổng thanh toán</span>
                <span class="tabular-nums">175.000 ₫</span>
              </div>
              <div class="flex justify-between text-on-surface-variant text-body-sm">
                <span>Đã thanh toán (Tiền mặt)</span>
                <span class="tabular-nums">175.000 ₫</span>
              </div>
            </div>

            <div id="pv-extra-fields" class="mt-gutter-md pt-gutter-sm border-t border-dashed border-outline-variant text-center font-body text-body-sm text-on-surface-variant">
              Cảm ơn quý khách đã sử dụng dịch vụ tại KLaundry!
            </div>
          </div>
        </div>

        <div class="text-center font-mono text-mono-sm text-on-surface-variant" id="paper-dimension-caption">
          Khổ K80 • 80 × 297 mm • Lề 4mm
        </div>
      </div>

      <!-- TAB 2: Paper Settings (Hidden by default) -->
      <div role="tabpanel" id="panel-paper" aria-labelledby="tab-paper" tabindex="0" hidden class="p-gutter-lg flex-1 flex flex-col gap-gutter-lg overflow-y-auto">
        <div class="bg-surface-container-lowest border border-outline-variant rounded-md p-gutter-lg flex flex-col gap-gutter-md">
          <h3 data-design-text-token="title-sm" class="font-title text-title-sm text-on-surface">Chọn khổ giấy mặc định</h3>

          <div class="grid grid-cols-2 gap-gutter-sm">
            <button type="button" data-paper-preset="K80" class="paper-card p-gutter-md rounded border-2 border-primary bg-primary-container text-left">
              <div class="font-mono text-mono-sm text-on-primary-container font-semibold">K80 (In nhiệt)</div>
              <div class="font-body text-body-sm text-on-surface-variant">80 × 297 mm</div>
            </button>
            <button type="button" data-paper-preset="A5" class="paper-card p-gutter-md rounded border border-outline-variant bg-surface text-left hover:border-primary">
              <div class="font-mono text-mono-sm text-on-surface font-semibold">A5</div>
              <div class="font-body text-body-sm text-on-surface-variant">148 × 210 mm</div>
            </button>
            <button type="button" data-paper-preset="A4" class="paper-card p-gutter-md rounded border border-outline-variant bg-surface text-left hover:border-primary">
              <div class="font-mono text-mono-sm text-on-surface font-semibold">A4</div>
              <div class="font-body text-body-sm text-on-surface-variant">210 × 297 mm</div>
            </button>
            <button type="button" data-paper-preset="CUSTOM" class="paper-card p-gutter-md rounded border border-outline-variant bg-surface text-left hover:border-primary">
              <div class="font-mono text-mono-sm text-on-surface font-semibold">Tùy chỉnh</div>
              <div class="font-body text-body-sm text-on-surface-variant">Nhập kích thước mm</div>
            </button>
          </div>

          <!-- Orientation -->
          <div class="flex flex-col gap-gutter-xs pt-gutter-sm border-t border-outline-variant">
            <span data-design-text-token="label-sm" class="font-label text-label-sm text-on-surface-variant">Hướng giấy</span>
            <div class="grid grid-cols-2 gap-gutter-sm">
              <button type="button" id="orient-portrait" class="px-gutter-md py-1.5 rounded border border-primary bg-primary-container text-on-primary-container font-label text-label-sm">Dọc (Portrait)</button>
              <button type="button" id="orient-landscape" class="px-gutter-md py-1.5 rounded border border-outline-variant bg-surface text-on-surface font-label text-label-sm">Ngang (Landscape)</button>
            </div>
          </div>

          <!-- Width / Height -->
          <div class="grid grid-cols-2 gap-gutter-md">
            <label data-component-id="input-field-text" data-component-type="input-field" data-component-variant="text" class="flex flex-col gap-gutter-xs">
              <span data-design-text-token="label-sm" class="font-label text-label-sm text-on-surface-variant">Rộng (mm)</span>
              <input id="input-width" type="number" value="80" class="w-full px-gutter-md py-1.5 rounded bg-surface border border-outline-variant text-on-surface font-mono text-mono-sm focus:border-primary focus-visible:ring-2 focus-visible:ring-primary focus:outline-none">
            </label>
            <label data-component-id="input-field-text" data-component-type="input-field" data-component-variant="text" class="flex flex-col gap-gutter-xs">
              <span data-design-text-token="label-sm" class="font-label text-label-sm text-on-surface-variant">Cao (mm)</span>
              <input id="input-height" type="number" value="297" class="w-full px-gutter-md py-1.5 rounded bg-surface border border-outline-variant text-on-surface font-mono text-mono-sm focus:border-primary focus-visible:ring-2 focus-visible:ring-primary focus:outline-none">
            </label>
          </div>

          <!-- Margins -->
          <div class="flex flex-col gap-gutter-xs pt-gutter-sm border-t border-outline-variant">
            <span data-design-text-token="label-sm" class="font-label text-label-sm text-on-surface-variant">Căn lề trang in (mm)</span>
            <div class="grid grid-cols-2 gap-gutter-sm">
              <label class="flex flex-col gap-gutter-xs">
                <span class="font-body text-body-sm text-on-surface-variant">Trên</span>
                <input id="margin-top" type="number" value="4" class="w-full px-gutter-sm py-1 rounded bg-surface border border-outline-variant font-mono text-mono-sm focus:border-primary focus-visible:ring-2 focus-visible:ring-primary focus:outline-none">
              </label>
              <label class="flex flex-col gap-gutter-xs">
                <span class="font-body text-body-sm text-on-surface-variant">Dưới</span>
                <input id="margin-bottom" type="number" value="4" class="w-full px-gutter-sm py-1 rounded bg-surface border border-outline-variant font-mono text-mono-sm focus:border-primary focus-visible:ring-2 focus-visible:ring-primary focus:outline-none">
              </label>
              <label class="flex flex-col gap-gutter-xs">
                <span class="font-body text-body-sm text-on-surface-variant">Trái</span>
                <input id="margin-left" type="number" value="4" class="w-full px-gutter-sm py-1 rounded bg-surface border border-outline-variant font-mono text-mono-sm focus:border-primary focus-visible:ring-2 focus-visible:ring-primary focus:outline-none">
              </label>
              <label class="flex flex-col gap-gutter-xs">
                <span class="font-body text-body-sm text-on-surface-variant">Phải</span>
                <input id="margin-right" type="number" value="4" class="w-full px-gutter-sm py-1 rounded bg-surface border border-outline-variant font-mono text-mono-sm focus:border-primary focus-visible:ring-2 focus-visible:ring-primary focus:outline-none">
              </label>
            </div>
          </div>
        </div>
      </div>

      <!-- TAB 3: Version History (Hidden by default) -->
      <div role="tabpanel" id="panel-history" aria-labelledby="tab-history" tabindex="0" hidden class="p-gutter-lg flex-1 flex flex-col gap-gutter-md overflow-y-auto">
        <div class="flex flex-col gap-gutter-sm">
          <!-- Version 4: Draft -->
          <div class="bg-surface-container-lowest border border-outline-variant rounded-md p-gutter-md flex flex-col gap-gutter-xs">
            <div class="flex items-center justify-between">
              <span class="font-mono text-mono-sm text-on-surface font-semibold">Phiên bản v4</span>
              <span class="px-2 py-0.5 rounded-full bg-warning-container text-on-warning-container font-label text-label-sm">Bản nháp</span>
            </div>
            <div class="font-body text-body-sm text-on-surface-variant">Trần Thu Hà • Vừa xong</div>
            <div class="font-body text-body-sm text-on-surface">Thêm dòng giảm giá thành viên vào hóa đơn K80.</div>
          </div>

          <!-- Version 3: Published -->
          <div class="bg-surface-container-lowest border-2 border-success rounded-md p-gutter-md flex flex-col gap-gutter-xs">
            <div class="flex items-center justify-between">
              <span class="font-mono text-mono-sm text-on-surface font-semibold">Phiên bản v3</span>
              <span class="px-2 py-0.5 rounded-full bg-success-container text-on-success-container font-label text-label-sm">Đang phát hành</span>
            </div>
            <div class="font-body text-body-sm text-on-surface-variant">Trần Thu Hà • 03/12/2026 08:15</div>
            <div class="font-body text-body-sm text-on-surface">Cập nhật số điện thoại hotline chi nhánh 1.</div>
          </div>

          <!-- Version 2: Archived with Rollback -->
          <div class="bg-surface-container-lowest border border-outline-variant rounded-md p-gutter-md flex flex-col gap-gutter-sm">
            <div class="flex items-center justify-between">
              <span class="font-mono text-mono-sm text-on-surface font-semibold">Phiên bản v2</span>
              <span class="px-2 py-0.5 rounded-full bg-surface-container-low text-on-surface-variant font-label text-label-sm">Đã lưu trữ</span>
            </div>
            <div class="font-body text-body-sm text-on-surface-variant">Nguyễn Văn Nam • 28/11/2026 16:40</div>
            <div class="flex items-center gap-gutter-sm pt-1">
              <button type="button" data-rollback="v2" class="rollback-btn px-gutter-md py-1 rounded border border-outline-variant bg-surface text-on-surface font-label text-label-sm hover:border-primary hover:text-primary">
                Khôi phục v2
              </button>
            </div>
          </div>

          <!-- Version 1: System Default -->
          <div class="bg-surface-container-lowest border border-outline-variant rounded-md p-gutter-md flex flex-col gap-gutter-sm">
            <div class="flex items-center justify-between">
              <span class="font-mono text-mono-sm text-on-surface font-semibold">Phiên bản v1</span>
              <span class="px-2 py-0.5 rounded-full bg-tertiary-container text-on-tertiary-container font-label text-label-sm">Mặc định</span>
            </div>
            <div class="font-body text-body-sm text-on-surface-variant">Hệ thống • 01/11/2026 09:00</div>
            <div class="flex items-center gap-gutter-sm pt-1">
              <button type="button" data-rollback="v1" class="rollback-btn px-gutter-md py-1 rounded border border-outline-variant bg-surface text-on-surface font-label text-label-sm hover:border-primary hover:text-primary">
                Khôi phục v1
              </button>
            </div>
          </div>
        </div>
      </div>
    </aside>

  </main>

  <script>
    (function () {
      const codeEditor = document.getElementById('code-editor');
      const visualEditor = document.getElementById('visual-editor');
      const tabVisual = document.getElementById('tab-visual');
      const tabCode = document.getElementById('tab-code');
      const panelVisual = document.getElementById('panel-visual');
      const panelCode = document.getElementById('panel-code');

      const tabPreview = document.getElementById('tab-preview');
      const tabPaper = document.getElementById('tab-paper');
      const tabHistory = document.getElementById('tab-history');
      const panelPreview = document.getElementById('panel-preview');
      const panelPaper = document.getElementById('panel-paper');
      const panelHistory = document.getElementById('panel-history');

      const validationBanner = document.getElementById('validation-banner');
      const validationMsg = document.getElementById('validation-message');
      const validationIcon = document.getElementById('validation-icon');

      const defaultScribanTemplate = `<div class="receipt-header">
  <h2>{{ o.company.name }}</h2>
  <p>ĐC: {{ o.company.address }} — ĐT: {{ o.company.phone }}</p>
</div>

<div class="receipt-title">
  <h3>HÓA ĐƠN GIẶT ỦI</h3>
  <p>Số phiếu: {{ o.invoice.code }} | Ngày: {{ o.invoice.created_at | date.to_string "%d/%m/%Y %H:%M" }}</p>
</div>

<div class="customer-info">
  <p>Khách hàng: <strong>{{ o.customer.name }}</strong></p>
  <p>Điện thoại: {{ o.customer.phone }}</p>
</div>

<table class="items-table">
  <thead>
    <tr><th>Dịch vụ</th><th>SL</th><th>Thành tiền</th></tr>
  </thead>
  <tbody>
    {{ for item in o.lines }}
    <tr>
      <td>{{ item.name }}</td>
      <td>{{ item.quantity }}</td>
      <td>{{ item.total | math.format "N0" }} ₫</td>
    </tr>
    {{ end }}
  </tbody>
</table>

{{ if o.invoice.discount > 0 }}
<div class="discount-row">
  <span>Giảm giá:</span>
  <span>-{{ o.invoice.discount | math.format "N0" }} ₫</span>
</div>
{{ end }}

<div class="total-row">
  <strong>Tổng thanh toán: {{ o.invoice.total_amount | math.format "N0" }} ₫</strong>
</div>`;

      codeEditor.value = defaultScribanTemplate;

      // Mode Tabs (Visual vs Code)
      function switchEditorTab(mode) {
        const isVisual = mode === 'visual';
        tabVisual.setAttribute('aria-selected', String(isVisual));
        tabCode.setAttribute('aria-selected', String(!isVisual));
        tabVisual.className = isVisual
          ? 'px-gutter-md py-1 rounded bg-surface-container-lowest text-on-surface font-label text-label-sm shadow-sm transition-colors duration-state-change ease-state-change'
          : 'px-gutter-md py-1 rounded text-on-surface-variant hover:text-on-surface font-label text-label-sm transition-colors duration-state-change ease-state-change';
        tabCode.className = !isVisual
          ? 'px-gutter-md py-1 rounded bg-surface-container-lowest text-on-surface font-label text-label-sm shadow-sm transition-colors duration-state-change ease-state-change'
          : 'px-gutter-md py-1 rounded text-on-surface-variant hover:text-on-surface font-label text-label-sm transition-colors duration-state-change ease-state-change';
        panelVisual.hidden = !isVisual;
        panelCode.hidden = isVisual;
      }

      tabVisual.addEventListener('click', () => switchEditorTab('visual'));
      tabCode.addEventListener('click', () => switchEditorTab('code'));

      // Right Pane Tabs (Preview / Paper / History)
      const rightTabs = [
        { tab: tabPreview, panel: panelPreview },
        { tab: tabPaper, panel: panelPaper },
        { tab: tabHistory, panel: panelHistory },
      ];
      rightTabs.forEach(({ tab, panel }) => {
        tab.addEventListener('click', () => {
          rightTabs.forEach((item) => {
            const active = item.tab === tab;
            item.tab.setAttribute('aria-selected', String(active));
            item.panel.hidden = !active;
            item.tab.className = active
              ? 'inline-flex items-center gap-gutter-xs pb-gutter-sm border-b-2 border-primary text-primary font-label text-label-sm'
              : 'inline-flex items-center gap-gutter-xs pb-gutter-sm border-b-2 border-transparent text-on-surface-variant hover:text-on-surface font-label text-label-sm';
          });
        });
      });

      // Keyword Search Filter
      const searchInput = document.getElementById('keyword-search');
      searchInput.addEventListener('input', (e) => {
        const q = e.target.value.toLowerCase().trim();
        document.querySelectorAll('.keyword-item').forEach((btn) => {
          const text = btn.textContent.toLowerCase();
          btn.style.display = text.includes(q) ? 'flex' : 'none';
        });
      });

      // Insert Keyword into active editor
      function insertToken(tokenText) {
        if (!panelCode.hidden) {
          const start = codeEditor.selectionStart || codeEditor.value.length;
          const end = codeEditor.selectionEnd || codeEditor.value.length;
          codeEditor.value = codeEditor.value.slice(0, start) + tokenText + codeEditor.value.slice(end);
        } else {
          const pill = document.createElement('span');
          pill.setAttribute('contenteditable', 'false');
          pill.className = 'inline-flex items-center px-1.5 py-0.5 rounded bg-primary-container text-on-primary-container font-mono text-mono-sm mx-0.5';
          pill.textContent = tokenText;
          visualEditor.appendChild(pill);
        }
        showBanner('success', `Đã chèn "${tokenText}" vào mẫu in.`);
      }

      document.querySelectorAll('.keyword-item').forEach((btn) => {
        btn.addEventListener('click', () => insertToken(btn.dataset.keyword));
      });

      const snippets = {
        'table-services': '{{ for item in o.lines }} {{ item.name }} - {{ item.quantity }} {{ end }}',
        'discount-condition': '{{ if o.invoice.discount > 0 }} Giảm giá: -{{ o.invoice.discount | math.format "N0" }} ₫ {{ end }}',
        'format-currency': '| math.format "N0" }} ₫',
        'current-datetime': '{{ date.now | date.to_string "%d/%m/%Y %H:%M" }}'
      };

      document.querySelectorAll('[data-insert-snippet]').forEach((btn) => {
        btn.addEventListener('click', () => insertToken(snippets[btn.dataset.insertSnippet] || ''));
      });

      // Paper Profile Switching
      const paperSheet = document.getElementById('paper-sheet');
      const paperCaption = document.getElementById('paper-dimension-caption');
      const inputWidth = document.getElementById('input-width');
      const inputHeight = document.getElementById('input-height');

      const paperConfigs = {
        K80: { widthPx: '310px', w: 80, h: 297, label: 'Khổ K80 • 80 × 297 mm • Lề 4mm' },
        A5: { widthPx: '355px', w: 148, h: 210, label: 'Khổ A5 • 148 × 210 mm • Lề 8mm' },
        A4: { widthPx: '390px', w: 210, h: 297, label: 'Khổ A4 • 210 × 297 mm • Lề 10mm' },
      };

      document.querySelectorAll('[data-paper-preset]').forEach((btn) => {
        btn.addEventListener('click', () => {
          const preset = btn.dataset.paperPreset;
          if (paperConfigs[preset]) {
            paperSheet.style.width = paperConfigs[preset].widthPx;
            paperCaption.textContent = paperConfigs[preset].label;
            inputWidth.value = paperConfigs[preset].w;
            inputHeight.value = paperConfigs[preset].h;
          }
          document.querySelectorAll('.paper-pill').forEach((p) => {
            const active = p.dataset.paperPreset === preset;
            p.className = active
              ? 'paper-pill px-2.5 py-1 rounded bg-primary text-on-primary font-mono text-mono-sm transition-colors'
              : 'paper-pill px-2.5 py-1 rounded text-on-surface-variant hover:text-on-surface font-mono text-mono-sm transition-colors';
          });
        });
      });

      // Validation & Actions
      function showBanner(type, message) {
        validationMsg.textContent = message;
        if (type === 'success') {
          validationBanner.className = 'mx-gutter-lg mt-gutter-md px-gutter-md py-gutter-sm rounded-md bg-success-container text-on-success-container flex items-center justify-between gap-gutter-sm';
          validationIcon.textContent = 'check_circle';
        } else {
          validationBanner.className = 'mx-gutter-lg mt-gutter-md px-gutter-md py-gutter-sm rounded-md bg-warning-container text-on-warning-container flex items-center justify-between gap-gutter-sm';
          validationIcon.textContent = 'info';
        }
      }

      document.getElementById('btn-validate').addEventListener('click', () => {
        showBanner('success', 'Kiểm tra hoàn tất: 0 lỗi cú pháp Scriban, tất cả trường dữ liệu hợp lệ.');
      });

      document.getElementById('btn-save-draft').addEventListener('click', () => {
        showBanner('info', 'Đã lưu bản nháp v4 lúc ' + new Date().toLocaleTimeString('vi-VN'));
      });

      document.getElementById('btn-publish').addEventListener('click', () => {
        document.getElementById('published-badge-text').textContent = 'Đang dùng v4';
        showBanner('success', 'Đã phát hành phiên bản v4 và làm mới bộ nhớ đệm in.');
      });

      // PrintService: hidden iframe print
      function printHtml(htmlContent) {
        const iframe = document.createElement('iframe');
        iframe.style.position = 'fixed';
        iframe.style.right = '0';
        iframe.style.bottom = '0';
        iframe.style.width = '0';
        iframe.style.height = '0';
        iframe.style.border = '0';
        document.body.appendChild(iframe);
        const doc = iframe.contentWindow.document;
        doc.open();
        doc.write('<html><head><title>In thử KLaundryApp</title></head><body>' + htmlContent + '</body></html>');
        doc.close();
        iframe.contentWindow.focus();
        iframe.contentWindow.print();
        setTimeout(() => document.body.removeChild(iframe), 1000);
      }

      document.getElementById('btn-print-test').addEventListener('click', () => {
        printHtml(paperSheet.innerHTML);
      });

      document.querySelectorAll('.rollback-btn').forEach((btn) => {
        btn.addEventListener('click', () => {
          showBanner('info', `Đã khôi phục nội dung từ ${btn.dataset.rollback} thành bản nháp mới.`);
        });
      });
    })();
  </script>


</body></html>