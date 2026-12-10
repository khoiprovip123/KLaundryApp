<!DOCTYPE html><html lang="vi"><head>
  <meta charset="UTF-8">
  <meta name="viewport" content="width=device-width, initial-scale=1.0">
  <title>KLaundryApp — Phiếu thu chi · Đặc tả UX/UI</title>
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
    [hidden] { display: none !important; }
    .material-symbols-outlined {
      display: inline-block;
      width: 1em; height: 1em;
      line-height: 1 !important;
      box-sizing: content-box;
      overflow: hidden;
      white-space: nowrap;
      direction: ltr;
      vertical-align: middle;
    }
    .frame-shadow { box-shadow: 0 4px 20px rgba(15, 23, 42, 0.08); }
    .phone-frame { box-shadow: 0 8px 28px rgba(15, 23, 42, 0.14); }
    .tabular-nums { font-variant-numeric: tabular-nums; }
  </style>
</head>
<body class="bg-surface text-on-surface font-body min-h-screen flex flex-col">

  <!-- Doc header -->
  <header class="bg-surface-container-lowest border-b border-outline-variant px-gutter-lg py-gutter-md sticky top-0 z-20">
    <div class="flex flex-wrap items-center justify-between gap-gutter-md">
      <div class="flex items-center gap-gutter-sm">
        <div class="w-8 h-8 rounded bg-secondary text-on-secondary flex items-center justify-center">
          <span class="material-symbols-outlined text-[18px]" aria-hidden="true">account_balance_wallet</span>
        </div>
        <div class="flex flex-col">
          <span class="font-title text-title-sm text-on-surface leading-none">KLaundryApp — Phiếu thu chi &amp; Sổ quỹ</span>
          <span class="font-label text-label-sm text-on-surface-variant">Đặc tả UX/UI · 5 màn hình + 3 modal · cập nhật 03/12/2026</span>
        </div>
      </div>
      <div class="flex items-center gap-gutter-sm">
        <span class="inline-flex items-center gap-gutter-xs px-gutter-sm py-0.5 rounded-full bg-primary-container text-on-primary-container font-label text-label-sm">Desktop-first, có biến thể mobile</span>
      </div>
    </div>
  </header>

  <main class="flex-1 max-w-[1240px] w-full mx-auto px-gutter-lg py-section flex flex-col gap-section">

    <!-- ===== Luồng tổng quan ===== -->
    <section class="bg-surface-container-lowest border border-outline-variant rounded-lg p-gutter-lg">
      <h2 class="font-headline text-headline-md text-on-surface mb-gutter-md">Luồng nghiệp vụ</h2>
      <div class="flex flex-wrap items-center gap-gutter-sm font-label text-label-sm">
        <span class="px-gutter-md py-1 rounded-full bg-surface-container-low border border-outline-variant">Ghi thu (đơn / thu khác)</span>
        <span class="material-symbols-outlined text-[16px] text-outline" aria-hidden="true">arrow_forward</span>
        <span class="px-gutter-md py-1 rounded-full bg-surface-container-low border border-outline-variant">Ghi chi theo danh mục</span>
        <span class="material-symbols-outlined text-[16px] text-outline" aria-hidden="true">arrow_forward</span>
        <span class="px-gutter-md py-1 rounded-full bg-primary-container text-on-primary-container">Sổ giao dịch hợp nhất</span>
        <span class="material-symbols-outlined text-[16px] text-outline" aria-hidden="true">arrow_forward</span>
        <span class="px-gutter-md py-1 rounded-full bg-success-container text-on-success-container">Tổng quan dòng tiền theo kỳ</span>
      </div>
      <ul class="mt-gutter-md flex flex-col gap-1 font-body text-body-sm text-on-surface-variant list-disc pl-4">
        <li>Sai sót <strong>không xóa</strong> — chỉ hủy kèm lý do; bản ghi giữ nguyên lịch sử, hiển thị mờ (audit).</li>
        <li>Thu từ đơn hàng &amp; hoàn tiền do hệ thống ghi tự động khi thu tiền / trả tiền khách; nhân viên chỉ ghi <strong>thu khác</strong> và <strong>khoản chi</strong>.</li>
        <li>Dòng tiền ròng = thu − chi − hoàn tiền, <strong>không phải lợi nhuận</strong> (chưa có giá vốn, khấu hao, công nợ) — luôn kèm ghi chú.</li>
        <li>Phân quyền: <span class="font-mono text-mono-sm">Finance.View / Categories / Income.Create·Update·Cancel / Expense.Create·Update·Cancel / Debts</span>.</li>
      </ul>
    </section>

    <!-- ===== MÀN 1: TỔNG QUAN THU/CHI ===== -->
    <section class="flex flex-col gap-gutter-md">
      <div class="flex items-center gap-gutter-sm">
        <span class="w-6 h-6 rounded bg-secondary text-on-secondary flex items-center justify-center font-label text-label-sm">1</span>
        <h2 class="font-headline text-headline-md text-on-surface">Tổng quan thu/chi</h2>
        <span class="font-mono text-mono-sm text-on-surface-variant">/app/finance</span>
      </div>

      <div class="bg-surface-container-lowest border border-outline-variant rounded-lg frame-shadow overflow-hidden">
        <!-- Page header + range pills -->
        <div class="px-gutter-xl pt-gutter-lg pb-gutter-md flex flex-wrap items-end justify-between gap-gutter-md">
          <div>
            <h3 class="font-headline text-[20px] leading-[26px] text-on-surface">Tổng quan thu/chi</h3>
            <p class="font-body text-body-sm text-on-surface-variant mt-0.5">Tiền thu từ đơn, thu khác, khoản chi và dòng tiền ròng theo thời gian</p>
          </div>
          <div class="inline-flex items-center gap-gutter-xs p-1 rounded-md bg-surface-container-low border border-outline-variant" role="group" aria-label="Chọn khoảng thời gian">
            <button type="button" class="px-gutter-md py-1 rounded bg-surface-container-lowest text-on-surface font-label text-label-sm shadow-sm">Hôm nay</button>
            <button type="button" class="px-gutter-md py-1 rounded text-on-surface-variant hover:text-on-surface font-label text-label-sm">7 ngày</button>
            <button type="button" class="px-gutter-md py-1 rounded text-on-surface-variant hover:text-on-surface font-label text-label-sm">Tháng này</button>
            <button type="button" class="px-gutter-md py-1 rounded text-on-surface-variant hover:text-on-surface font-label text-label-sm">Tháng trước</button>
          </div>
        </div>

        <!-- Stat cards -->
        <div class="px-gutter-xl pb-gutter-md grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-gutter-md">
          <div class="rounded-lg border border-success/25 bg-success-container/40 p-gutter-lg flex items-start justify-between gap-gutter-sm">
            <div class="flex flex-col gap-0.5">
              <span class="font-label text-label-sm text-on-surface-variant">Thu từ đơn hàng</span>
              <span class="font-headline text-headline-lg text-success tabular-nums">4.850.000 ₫</span>
              <span class="font-body text-body-sm text-on-surface-variant">21 giao dịch</span>
            </div>
            <span class="material-symbols-outlined text-[24px] text-success" aria-hidden="true">credit_card</span>
          </div>
          <div class="rounded-lg border border-secondary/25 bg-secondary-container/40 p-gutter-lg flex items-start justify-between gap-gutter-sm">
            <div class="flex flex-col gap-0.5">
              <span class="font-label text-label-sm text-on-surface-variant">Thu khác</span>
              <span class="font-headline text-headline-lg text-secondary tabular-nums">185.000 ₫</span>
              <span class="font-body text-body-sm text-on-surface-variant">4 giao dịch</span>
            </div>
            <span class="material-symbols-outlined text-[24px] text-secondary" aria-hidden="true">volunteer_activism</span>
          </div>
          <div class="rounded-lg border border-warning/25 bg-warning-container/40 p-gutter-lg flex items-start justify-between gap-gutter-sm">
            <div class="flex flex-col gap-0.5">
              <span class="font-label text-label-sm text-on-surface-variant">Tổng chi</span>
              <span class="font-headline text-headline-lg text-warning tabular-nums">1.470.000 ₫</span>
              <span class="font-body text-body-sm text-on-surface-variant">6 giao dịch</span>
            </div>
            <span class="material-symbols-outlined text-[24px] text-warning" aria-hidden="true">north_east</span>
          </div>
          <div class="rounded-lg border border-error/25 bg-error-container/40 p-gutter-lg flex items-start justify-between gap-gutter-sm">
            <div class="flex flex-col gap-0.5">
              <span class="font-label text-label-sm text-on-surface-variant">Hoàn tiền</span>
              <span class="font-headline text-headline-lg text-error tabular-nums">90.000 ₫</span>
              <span class="font-body text-body-sm text-on-surface-variant">1 giao dịch</span>
            </div>
            <span class="material-symbols-outlined text-[24px] text-error" aria-hidden="true">replay</span>
          </div>
        </div>

        <!-- Net flow banner -->
        <div class="mx-gutter-xl mb-gutter-md rounded-lg border-2 border-primary/30 bg-primary-container/60 p-gutter-lg flex items-center justify-between gap-gutter-md">
          <div class="flex items-center gap-gutter-md">
            <span class="w-10 h-10 rounded-full bg-primary text-on-primary flex items-center justify-center">
              <span class="material-symbols-outlined text-[20px]" aria-hidden="true">calculate</span>
            </span>
            <div class="flex flex-col">
              <span class="font-label text-label-lg text-on-surface">Dòng tiền ròng (thu − chi − hoàn)</span>
              <span class="font-body text-body-sm text-on-surface-variant">Không phải lợi nhuận — chưa tính giá vốn, khấu hao, công nợ</span>
            </div>
          </div>
          <span class="font-headline text-[22px] text-success tabular-nums">+3.475.000 ₫</span>
        </div>

        <!-- Breakdown panels -->
        <div class="px-gutter-xl pb-gutter-xl grid grid-cols-1 md:grid-cols-2 gap-gutter-md">
          <div class="border border-outline-variant rounded-lg p-gutter-lg">
            <h4 class="font-title text-title-sm text-on-surface mb-gutter-sm">Chi theo danh mục</h4>
            <div class="flex flex-col gap-gutter-sm font-body text-body-sm">
              <div class="flex items-center justify-between gap-gutter-sm">
                <span class="flex items-center gap-1 text-on-surface-variant"><span class="material-symbols-outlined text-[14px] text-warning" aria-hidden="true">science</span>Hóa chất &amp; nguyên liệu <span class="text-outline">(2)</span></span>
                <span class="font-medium tabular-nums text-on-surface">1.200.000 ₫</span>
              </div>
              <div class="h-1.5 rounded-full bg-surface-container overflow-hidden"><div class="h-full rounded-full bg-warning" style="width:82%"></div></div>
              <div class="flex items-center justify-between gap-gutter-sm">
                <span class="flex items-center gap-1 text-on-surface-variant"><span class="material-symbols-outlined text-[14px] text-warning" aria-hidden="true">local_shipping</span>Vận chuyển <span class="text-outline">(3)</span></span>
                <span class="font-medium tabular-nums text-on-surface">210.000 ₫</span>
              </div>
              <div class="h-1.5 rounded-full bg-surface-container overflow-hidden"><div class="h-full rounded-full bg-warning/70" style="width:14%"></div></div>
              <div class="flex items-center justify-between gap-gutter-sm">
                <span class="flex items-center gap-1 text-on-surface-variant"><span class="material-symbols-outlined text-[14px] text-warning" aria-hidden="true">bolt</span>Điện nước <span class="text-outline">(1)</span></span>
                <span class="font-medium tabular-nums text-on-surface">60.000 ₫</span>
              </div>
              <div class="h-1.5 rounded-full bg-surface-container overflow-hidden"><div class="h-full rounded-full bg-warning/50" style="width:4%"></div></div>
            </div>
          </div>
          <div class="border border-outline-variant rounded-lg p-gutter-lg">
            <h4 class="font-title text-title-sm text-on-surface mb-gutter-sm">Thu theo phương thức</h4>
            <div class="flex flex-col gap-gutter-sm font-body text-body-sm">
              <div class="flex items-center justify-between gap-gutter-sm">
                <span class="flex items-center gap-1 text-on-surface-variant"><span class="material-symbols-outlined text-[14px] text-success" aria-hidden="true">payments</span>Tiền mặt <span class="text-outline">(17)</span></span>
                <span class="font-medium tabular-nums text-on-surface">3.215.000 ₫</span>
              </div>
              <div class="h-1.5 rounded-full bg-surface-container overflow-hidden"><div class="h-full rounded-full bg-success" style="width:64%"></div></div>
              <div class="flex items-center justify-between gap-gutter-sm">
                <span class="flex items-center gap-1 text-on-surface-variant"><span class="material-symbols-outlined text-[14px] text-success" aria-hidden="true">account_balance</span>Chuyển khoản <span class="text-outline">(7)</span></span>
                <span class="font-medium tabular-nums text-on-surface">1.735.000 ₫</span>
              </div>
              <div class="h-1.5 rounded-full bg-surface-container overflow-hidden"><div class="h-full rounded-full bg-success/70" style="width:35%"></div></div>
              <div class="flex items-center justify-between gap-gutter-sm">
                <span class="flex items-center gap-1 text-on-surface-variant"><span class="material-symbols-outlined text-[14px] text-success" aria-hidden="true">credit_card</span>Thẻ <span class="text-outline">(1)</span></span>
                <span class="font-medium tabular-nums text-on-surface">85.000 ₫</span>
              </div>
              <div class="h-1.5 rounded-full bg-surface-container overflow-hidden"><div class="h-full rounded-full bg-success/50" style="width:2%"></div></div>
            </div>
          </div>
        </div>
      </div>

      <div class="bg-primary-container/50 border border-outline-variant rounded-lg p-gutter-md">
        <h4 class="font-label text-label-sm text-on-primary-container flex items-center gap-1 mb-1">
          <span class="material-symbols-outlined text-[15px]" aria-hidden="true">tips_and_updates</span>Ghi chú UX — Tổng quan
        </h4>
        <ul class="flex flex-col gap-1 font-body text-body-sm text-on-surface-variant list-disc pl-4">
          <li><strong>Bổ sung thanh % tỷ trọng</strong> cho "Chi theo danh mục" và "Thu theo phương thức" — nhìn biết khoản nào ăn nhiều nhất, không cần tự tính.</li>
          <li>Dòng tiền ròng là card nổi bật nhất trang (viền đậm, số lớn) — kèm luôn dòng <strong>"không phải lợi nhuận"</strong> chống hiểu nhầm.</li>
          <li>4 thẻ số liệu dùng màu ngữ nghĩa cố định: thu = xanh, chi = cam, hoàn = đỏ — đồng bộ với bảng sổ giao dịch.</li>
          <li>Đổi kỳ (Hôm nay/7 ngày/Tháng này/Tháng trước) giữ nguyên layout, chỉ đổi số — không loading trắng trang.</li>
        </ul>
      </div>
    </section>

    <!-- ===== MÀN 2: SỔ GIAO DỊCH ===== -->
    <section class="flex flex-col gap-gutter-md">
      <div class="flex items-center gap-gutter-sm">
        <span class="w-6 h-6 rounded bg-secondary text-on-secondary flex items-center justify-center font-label text-label-sm">2</span>
        <h2 class="font-headline text-headline-md text-on-surface">Sổ giao dịch thu/chi (hợp nhất)</h2>
        <span class="font-mono text-mono-sm text-on-surface-variant">/app/finance/transactions</span>
      </div>

      <div class="grid grid-cols-1 xl:grid-cols-[minmax(0,1fr)_320px] gap-gutter-md items-start">
        <div class="bg-surface-container-lowest border border-outline-variant rounded-lg frame-shadow overflow-hidden">
          <!-- Toolbar -->
          <div class="px-gutter-xl pt-gutter-lg pb-gutter-md flex flex-wrap items-center justify-between gap-gutter-sm">
            <div class="relative flex items-center w-full max-w-[320px]">
              <span class="material-symbols-outlined text-[16px] text-outline absolute left-2.5 pointer-events-none" aria-hidden="true">search</span>
              <input type="search" placeholder="Tìm mã giao dịch, nội dung, khách…" class="w-full pl-8 pr-gutter-md py-1.5 rounded bg-surface border border-outline-variant text-on-surface placeholder:text-outline font-body text-body-sm focus:border-primary focus:outline-none">
            </div>
            <div class="inline-flex items-center gap-gutter-xs p-1 rounded-md bg-surface-container-low border border-outline-variant flex-wrap" role="group" aria-label="Lọc nguồn">
              <button type="button" class="px-gutter-md py-1 rounded bg-surface-container-lowest text-on-surface font-label text-label-sm shadow-sm">Tất cả</button>
              <button type="button" class="px-gutter-md py-1 rounded text-on-surface-variant hover:text-on-surface font-label text-label-sm">Thu đơn</button>
              <button type="button" class="px-gutter-md py-1 rounded text-on-surface-variant hover:text-on-surface font-label text-label-sm">Thu khác</button>
              <button type="button" class="px-gutter-md py-1 rounded text-on-surface-variant hover:text-on-surface font-label text-label-sm">Chi</button>
              <button type="button" class="px-gutter-md py-1 rounded text-on-surface-variant hover:text-on-surface font-label text-label-sm">Hoàn tiền</button>
            </div>
          </div>

          <!-- Table -->
          <div class="border-t border-outline-variant overflow-x-auto">
            <table class="w-full text-body-sm">
              <thead>
                <tr class="bg-surface text-on-surface-variant border-b border-outline-variant">
                  <th class="text-left py-2 px-gutter-lg font-label font-medium whitespace-nowrap">Thời gian</th>
                  <th class="text-left py-2 px-gutter-md font-label font-medium">Mã</th>
                  <th class="text-left py-2 px-gutter-md font-label font-medium whitespace-nowrap">Loại</th>
                  <th class="text-left py-2 px-gutter-md font-label font-medium">Danh mục / nội dung</th>
                  <th class="text-left py-2 px-gutter-md font-label font-medium">Liên quan</th>
                  <th class="text-left py-2 px-gutter-md font-label font-medium whitespace-nowrap">Phương thức</th>
                  <th class="text-right py-2 px-gutter-md font-label font-medium whitespace-nowrap">Số tiền</th>
                  <th class="text-left py-2 px-gutter-lg font-label font-medium whitespace-nowrap">Người tạo</th>
                </tr>
              </thead>
              <tbody class="divide-y divide-outline-variant">
                <tr class="hover:bg-surface-container-low/60 transition-colors duration-state-change">
                  <td class="py-2.5 px-gutter-lg whitespace-nowrap text-on-surface-variant">03/12 09:30</td>
                  <td class="py-2.5 px-gutter-md font-medium">TH-2026-0891</td>
                  <td class="py-2.5 px-gutter-md">
                    <span class="inline-flex items-center gap-gutter-xs px-gutter-sm py-0.5 rounded-full bg-success-container text-on-success-container font-label text-label-sm whitespace-nowrap">Thu đơn</span>
                  </td>
                  <td class="py-2.5 px-gutter-md">
                    <div class="font-medium text-on-surface">Thu tiền đơn hàng</div>
                    <div class="text-on-surface-variant">Khách trả tiền tại quầy — đơn HD-2026-089</div>
                  </td>
                  <td class="py-2.5 px-gutter-md text-on-surface-variant whitespace-nowrap">Đơn HD-2026-089</td>
                  <td class="py-2.5 px-gutter-md whitespace-nowrap">Tiền mặt</td>
                  <td class="py-2.5 px-gutter-md text-right font-bold text-success tabular-nums whitespace-nowrap">+175.000 ₫</td>
                  <td class="py-2.5 px-gutter-lg text-on-surface-variant whitespace-nowrap">Trần Thu Hà</td>
                </tr>
                <tr class="hover:bg-surface-container-low/60 transition-colors duration-state-change">
                  <td class="py-2.5 px-gutter-lg whitespace-nowrap text-on-surface-variant">03/12 10:12</td>
                  <td class="py-2.5 px-gutter-md font-medium">PC-2026-0342</td>
                  <td class="py-2.5 px-gutter-md">
                    <span class="inline-flex items-center gap-gutter-xs px-gutter-sm py-0.5 rounded-full bg-warning-container text-on-warning-container font-label text-label-sm whitespace-nowrap">Chi</span>
                  </td>
                  <td class="py-2.5 px-gutter-md">
                    <div class="font-medium text-on-surface">Hóa chất &amp; nguyên liệu</div>
                    <div class="text-on-surface-variant">Mua 2 thùng nước giặt công nghiệp</div>
                  </td>
                  <td class="py-2.5 px-gutter-md text-on-surface-variant whitespace-nowrap">Cửa hàng ABC</td>
                  <td class="py-2.5 px-gutter-md whitespace-nowrap">Chuyển khoản</td>
                  <td class="py-2.5 px-gutter-md text-right font-bold text-warning tabular-nums whitespace-nowrap">−1.200.000 ₫</td>
                  <td class="py-2.5 px-gutter-lg text-on-surface-variant whitespace-nowrap">Nguyễn Văn Nam</td>
                </tr>
                <tr class="hover:bg-surface-container-low/60 transition-colors duration-state-change">
                  <td class="py-2.5 px-gutter-lg whitespace-nowrap text-on-surface-variant">03/12 11:05</td>
                  <td class="py-2.5 px-gutter-md font-medium">PT-2026-0128</td>
                  <td class="py-2.5 px-gutter-md">
                    <span class="inline-flex items-center gap-gutter-xs px-gutter-sm py-0.5 rounded-full bg-secondary-container text-on-secondary-container font-label text-label-sm whitespace-nowrap">Thu khác</span>
                  </td>
                  <td class="py-2.5 px-gutter-md">
                    <div class="font-medium text-on-surface">Bán phụ kiện</div>
                    <div class="text-on-surface-variant">Bán túi nilon đóng gói cho khách</div>
                  </td>
                  <td class="py-2.5 px-gutter-md text-on-surface-variant">Khách lẻ</td>
                  <td class="py-2.5 px-gutter-md whitespace-nowrap">Tiền mặt</td>
                  <td class="py-2.5 px-gutter-md text-right font-bold text-success tabular-nums whitespace-nowrap">+45.000 ₫</td>
                  <td class="py-2.5 px-gutter-lg text-on-surface-variant whitespace-nowrap">Trần Thu Hà</td>
                </tr>
                <tr class="hover:bg-surface-container-low/60 transition-colors duration-state-change">
                  <td class="py-2.5 px-gutter-lg whitespace-nowrap text-on-surface-variant">02/12 16:40</td>
                  <td class="py-2.5 px-gutter-md font-medium">HT-2026-0057</td>
                  <td class="py-2.5 px-gutter-md">
                    <span class="inline-flex items-center gap-gutter-xs px-gutter-sm py-0.5 rounded-full bg-error-container text-on-error-container font-label text-label-sm whitespace-nowrap">Hoàn tiền</span>
                  </td>
                  <td class="py-2.5 px-gutter-md">
                    <div class="font-medium text-on-surface">Hoàn tiền hủy dịch vụ</div>
                    <div class="text-on-surface-variant">Khách hủy gói giặt hấp — đã nhận cọc</div>
                  </td>
                  <td class="py-2.5 px-gutter-md text-on-surface-variant whitespace-nowrap">Đơn HD-2026-075</td>
                  <td class="py-2.5 px-gutter-md whitespace-nowrap">Tiền mặt</td>
                  <td class="py-2.5 px-gutter-md text-right font-bold text-error tabular-nums whitespace-nowrap">−90.000 ₫</td>
                  <td class="py-2.5 px-gutter-lg text-on-surface-variant whitespace-nowrap">Nguyễn Văn Nam</td>
                </tr>
                <tr class="opacity-50 hover:bg-surface-container-low/40 transition-colors duration-state-change">
                  <td class="py-2.5 px-gutter-lg whitespace-nowrap text-on-surface-variant">02/12 08:22</td>
                  <td class="py-2.5 px-gutter-md font-medium">PC-2026-0339</td>
                  <td class="py-2.5 px-gutter-md">
                    <span class="inline-flex items-center gap-gutter-xs px-gutter-sm py-0.5 rounded-full bg-surface-container-low text-on-surface-variant border border-outline-variant font-label text-label-sm whitespace-nowrap">Đã hủy</span>
                  </td>
                  <td class="py-2.5 px-gutter-md">
                    <div class="font-medium text-on-surface">Vận chuyển <span class="font-normal text-on-surface-variant">— lý do: ghi nhầm số tiền</span></div>
                    <div class="text-on-surface-variant line-through">Gửi đồ cho khách qua xe khách</div>
                  </td>
                  <td class="py-2.5 px-gutter-md text-on-surface-variant">Xe khách 41</td>
                  <td class="py-2.5 px-gutter-md whitespace-nowrap">Tiền mặt</td>
                  <td class="py-2.5 px-gutter-md text-right font-bold text-warning tabular-nums line-through whitespace-nowrap">−1.000.000 ₫</td>
                  <td class="py-2.5 px-gutter-lg text-on-surface-variant whitespace-nowrap">Nguyễn Văn Nam</td>
                </tr>
              </tbody>
            </table>
          </div>

          <!-- Pagination footer -->
          <div class="border-t border-outline-variant px-gutter-xl py-gutter-sm flex flex-wrap items-center justify-between gap-gutter-sm bg-surface">
            <span class="font-body text-body-sm text-on-surface-variant">1–20 / 128 giao dịch</span>
            <div class="flex items-center gap-gutter-xs">
              <button type="button" aria-label="Trang trước" class="w-7 h-7 inline-flex items-center justify-center rounded border border-outline-variant text-on-surface-variant hover:bg-surface-container-low"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">chevron_left</span></button>
              <span class="font-body text-body-sm text-on-surface px-1">Trang 1 / 7</span>
              <button type="button" aria-label="Trang sau" class="w-7 h-7 inline-flex items-center justify-center rounded border border-outline-variant text-on-surface-variant hover:bg-surface-container-low"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">chevron_right</span></button>
              <select aria-label="Số dòng mỗi trang" class="ml-1 px-gutter-sm py-1 rounded bg-white border border-outline-variant font-body text-body-sm text-on-surface">
                <option>20 / trang</option>
                <option>50 / trang</option>
              </select>
            </div>
          </div>
        </div>

        <!-- Mobile variant -->
        <div class="phone-frame bg-surface-container-lowest rounded-xl border border-outline-variant overflow-hidden w-[320px] justify-self-center xl:justify-self-end">
          <div class="px-gutter-md py-gutter-sm border-b border-outline-variant flex items-center justify-between">
            <span class="font-title text-title-sm">Thu/chi</span>
            <span class="inline-flex items-center gap-gutter-xs px-gutter-sm py-0.5 rounded-full bg-warning-container text-on-warning-container font-label text-[11px]">Chi</span>
          </div>
          <div class="flex flex-col divide-y divide-outline-variant">
            <div class="px-gutter-md py-gutter-sm flex items-start justify-between gap-gutter-sm">
              <div class="min-w-0">
                <div class="font-label text-label-sm text-on-surface truncate">Hóa chất &amp; nguyên liệu — PC-2026-0342</div>
                <div class="font-body text-body-sm text-on-surface-variant mt-0.5">03/12 10:12 · Chuyển khoản · Cửa hàng ABC</div>
              </div>
              <span class="shrink-0 font-label text-label-sm text-warning tabular-nums">−1.200.000 ₫</span>
            </div>
            <div class="px-gutter-md py-gutter-sm flex items-start justify-between gap-gutter-sm">
              <div class="min-w-0">
                <div class="font-label text-label-sm text-on-surface truncate">Thu tiền đơn hàng — TH-2026-0891</div>
                <div class="font-body text-body-sm text-on-surface-variant mt-0.5">03/12 09:30 · Tiền mặt · Đơn HD-2026-089</div>
              </div>
              <span class="shrink-0 font-label text-label-sm text-success tabular-nums">+175.000 ₫</span>
            </div>
            <div class="px-gutter-md py-gutter-sm flex items-start justify-between gap-gutter-sm">
              <div class="min-w-0">
                <div class="font-label text-label-sm text-on-surface truncate">Bán phụ kiện — PT-2026-0128</div>
                <div class="font-body text-body-sm text-on-surface-variant mt-0.5">03/12 11:05 · Tiền mặt</div>
              </div>
              <span class="shrink-0 font-label text-label-sm text-success tabular-nums">+45.000 ₫</span>
            </div>
          </div>
          <div class="px-gutter-md py-gutter-xs bg-surface font-body text-body-sm text-on-surface-variant">Dòng đầu = danh mục + mã · dòng phụ = thời gian · phương thức · liên quan</div>
        </div>
      </div>

      <div class="bg-primary-container/50 border border-outline-variant rounded-lg p-gutter-md">
        <h4 class="font-label text-label-sm text-on-primary-container flex items-center gap-1 mb-1">
          <span class="material-symbols-outlined text-[15px]" aria-hidden="true">tips_and_updates</span>Ghi chú UX — Sổ giao dịch
        </h4>
        <ul class="flex flex-col gap-1 font-body text-body-sm text-on-surface-variant list-disc pl-4">
          <li>Sổ <strong>chỉ đọc</strong> (ghi qua các màn chuyên biệt) — tránh sửa dòng sổ làm lệch quỹ.</li>
          <li>Số tiền: thu <span class="font-mono text-mono-sm text-success">+xanh</span>, chi/hoàn <span class="font-mono text-mono-sm text-error">−đỏ</span>, canh phải, chữ số tabular — quét cột 1 giây ra tổng.</li>
          <li>Dòng <strong>đã hủy mờ 50%</strong>, số tiền gạch ngang, chip "Đã hủy" kèm lý do ngay trên dòng — thấy ngay khoản nào không còn hiệu lực nhưng vẫn đối soát được.</li>
          <li>Filter nguồn dạng pill; tìm kiếm theo mã/nội dung/khách, debounce 300ms, đổi filter reset về trang 1.</li>
          <li>Mobile: thẻ 2 dòng (danh mục + mã | tiền ± màu) — số tiền không bao giờ bị cắt.</li>
        </ul>
      </div>
    </section>

    <!-- ===== MÀN 3: KHOẢN CHI ===== -->
    <section class="flex flex-col gap-gutter-md">
      <div class="flex items-center gap-gutter-sm">
        <span class="w-6 h-6 rounded bg-secondary text-on-secondary flex items-center justify-center font-label text-label-sm">3</span>
        <h2 class="font-headline text-headline-md text-on-surface">Khoản chi + modal ghi/sửa &amp; hủy</h2>
        <span class="font-mono text-mono-sm text-on-surface-variant">/app/finance/expenses</span>
      </div>

      <div class="bg-surface-container-lowest border border-outline-variant rounded-lg frame-shadow overflow-hidden">
        <div class="px-gutter-xl pt-gutter-lg pb-gutter-md flex flex-wrap items-end justify-between gap-gutter-md">
          <div>
            <h3 class="font-headline text-[20px] leading-[26px] text-on-surface">Khoản chi</h3>
            <p class="font-body text-body-sm text-on-surface-variant mt-0.5">Ghi chi phí vận hành theo danh mục — không xóa, chỉ hủy có lý do</p>
          </div>
          <button type="button" class="inline-flex items-center gap-gutter-xs px-gutter-lg py-1.5 rounded bg-primary text-on-primary font-label text-label-lg hover:bg-on-primary-container transition-colors duration-state-change">
            <span class="material-symbols-outlined text-[16px]" aria-hidden="true">add</span>
            Ghi khoản chi
          </button>
        </div>

        <div class="border-t border-outline-variant overflow-x-auto">
          <table class="w-full text-body-sm">
            <thead>
              <tr class="bg-surface text-on-surface-variant border-b border-outline-variant">
                <th class="text-left py-2 px-gutter-xl font-label font-medium whitespace-nowrap">Ngày</th>
                <th class="text-left py-2 px-gutter-md font-label font-medium">Mã</th>
                <th class="text-left py-2 px-gutter-md font-label font-medium">Danh mục</th>
                <th class="text-left py-2 px-gutter-md font-label font-medium">Người nhận</th>
                <th class="text-left py-2 px-gutter-md font-label font-medium whitespace-nowrap">Phương thức</th>
                <th class="text-right py-2 px-gutter-md font-label font-medium whitespace-nowrap">Số tiền</th>
                <th class="text-left py-2 px-gutter-md font-label font-medium whitespace-nowrap">Trạng thái</th>
                <th class="text-right py-2 pr-gutter-xl font-label font-medium whitespace-nowrap">Thao tác</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-outline-variant">
              <tr class="hover:bg-surface-container-low/60 transition-colors duration-state-change">
                <td class="py-2.5 px-gutter-xl whitespace-nowrap text-on-surface-variant">03/12/2026</td>
                <td class="py-2.5 px-gutter-md font-medium">PC-2026-0342</td>
                <td class="py-2.5 px-gutter-md">Hóa chất &amp; nguyên liệu</td>
                <td class="py-2.5 px-gutter-md text-on-surface-variant">Cửa hàng ABC</td>
                <td class="py-2.5 px-gutter-md whitespace-nowrap">Chuyển khoản</td>
                <td class="py-2.5 px-gutter-md text-right font-bold tabular-nums whitespace-nowrap">1.200.000 ₫</td>
                <td class="py-2.5 px-gutter-md">
                  <span class="inline-flex items-center gap-gutter-xs px-gutter-sm py-0.5 rounded-full bg-success-container text-on-success-container font-label text-label-sm">
                    <span class="w-1.5 h-1.5 rounded-full bg-success" aria-hidden="true"></span>Hiệu lực
                  </span>
                </td>
                <td class="py-2.5 pr-gutter-xl text-right whitespace-nowrap">
                  <button type="button" aria-label="Sửa" title="Sửa" class="w-7 h-7 inline-flex items-center justify-center rounded text-on-surface-variant hover:bg-surface-container-low"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">edit</span></button>
                  <button type="button" aria-label="Hủy khoản chi" title="Hủy khoản chi" class="w-7 h-7 inline-flex items-center justify-center rounded text-error hover:bg-error-container"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">cancel</span></button>
                </td>
              </tr>
              <tr class="hover:bg-surface-container-low/60 transition-colors duration-state-change">
                <td class="py-2.5 px-gutter-xl whitespace-nowrap text-on-surface-variant">03/12/2026</td>
                <td class="py-2.5 px-gutter-md font-medium">PC-2026-0341</td>
                <td class="py-2.5 px-gutter-md">Vận chuyển</td>
                <td class="py-2.5 px-gutter-md text-on-surface-variant">Xe khách 41</td>
                <td class="py-2.5 px-gutter-md whitespace-nowrap">Tiền mặt</td>
                <td class="py-2.5 px-gutter-md text-right font-bold tabular-nums whitespace-nowrap">90.000 ₫</td>
                <td class="py-2.5 px-gutter-md">
                  <span class="inline-flex items-center gap-gutter-xs px-gutter-sm py-0.5 rounded-full bg-success-container text-on-success-container font-label text-label-sm">
                    <span class="w-1.5 h-1.5 rounded-full bg-success" aria-hidden="true"></span>Hiệu lực
                  </span>
                </td>
                <td class="py-2.5 pr-gutter-xl text-right whitespace-nowrap">
                  <button type="button" aria-label="Sửa" title="Sửa" class="w-7 h-7 inline-flex items-center justify-center rounded text-on-surface-variant hover:bg-surface-container-low"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">edit</span></button>
                  <button type="button" aria-label="Hủy khoản chi" title="Hủy khoản chi" class="w-7 h-7 inline-flex items-center justify-center rounded text-error hover:bg-error-container"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">cancel</span></button>
                </td>
              </tr>
              <tr class="opacity-50 hover:bg-surface-container-low/40 transition-colors duration-state-change">
                <td class="py-2.5 px-gutter-xl whitespace-nowrap text-on-surface-variant">02/12/2026</td>
                <td class="py-2.5 px-gutter-md font-medium">PC-2026-0339</td>
                <td class="py-2.5 px-gutter-md">Vận chuyển</td>
                <td class="py-2.5 px-gutter-md text-on-surface-variant">Xe khách 41</td>
                <td class="py-2.5 px-gutter-md whitespace-nowrap">Tiền mặt</td>
                <td class="py-2.5 px-gutter-md text-right font-bold tabular-nums line-through whitespace-nowrap">1.000.000 ₫</td>
                <td class="py-2.5 px-gutter-md">
                  <span class="inline-flex items-center gap-gutter-xs px-gutter-sm py-0.5 rounded-full bg-error-container text-on-error-container font-label text-label-sm">
                    <span class="w-1.5 h-1.5 rounded-full bg-error" aria-hidden="true"></span>Đã hủy
                  </span>
                </td>
                <td class="py-2.5 pr-gutter-xl text-center text-on-surface-variant font-body text-body-sm">—</td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <!-- Modals -->
      <div class="grid grid-cols-1 lg:grid-cols-2 gap-gutter-md">
        <!-- Modal ghi/sửa -->
        <div class="relative bg-surface-container rounded-lg p-gutter-xl overflow-hidden">
          <div class="absolute inset-0 bg-on-surface/10" aria-hidden="true"></div>
          <div class="relative max-w-[440px] mx-auto bg-surface-container-lowest rounded-lg frame-shadow border border-outline-variant overflow-hidden">
            <div class="px-gutter-lg pt-gutter-md pb-gutter-sm border-b border-outline-variant flex items-center justify-between">
              <h3 class="font-headline text-headline-md text-on-surface">Ghi khoản chi</h3>
              <span class="material-symbols-outlined text-[18px] text-on-surface-variant" aria-hidden="true">close</span>
            </div>
            <div class="p-gutter-lg flex flex-col gap-gutter-md">
              <label class="flex flex-col gap-1">
                <span class="font-label text-label-sm text-on-surface">Số tiền (VND) <span class="text-error">*</span></span>
                <input type="text" inputmode="numeric" placeholder="vd 150000" class="w-full px-gutter-md py-1.5 rounded bg-surface border border-outline-variant font-mono text-mono-sm tabular-nums text-on-surface placeholder:text-outline focus:border-primary focus:outline-none">
              </label>
              <div class="grid grid-cols-2 gap-gutter-md">
                <label class="flex flex-col gap-1">
                  <span class="font-label text-label-sm text-on-surface">Danh mục <span class="text-error">*</span></span>
                  <select class="w-full px-gutter-md py-1.5 rounded bg-surface border border-outline-variant font-body text-body-sm text-on-surface focus:border-primary focus:outline-none">
                    <option>Hóa chất &amp; nguyên liệu</option>
                    <option>Vận chuyển</option>
                    <option>Điện nước</option>
                  </select>
                </label>
                <label class="flex flex-col gap-1">
                  <span class="font-label text-label-sm text-on-surface">Ngày chi <span class="text-error">*</span></span>
                  <input type="date" value="2026-12-03" class="w-full px-gutter-md py-1.5 rounded bg-surface border border-outline-variant font-mono text-mono-sm text-on-surface focus:border-primary focus:outline-none">
                </label>
              </div>
              <div class="grid grid-cols-2 gap-gutter-md">
                <label class="flex flex-col gap-1">
                  <span class="font-label text-label-sm text-on-surface">Phương thức chi</span>
                  <select class="w-full px-gutter-md py-1.5 rounded bg-surface border border-outline-variant font-body text-body-sm text-on-surface focus:border-primary focus:outline-none">
                    <option>Tiền mặt</option>
                    <option>Chuyển khoản</option>
                    <option>Thẻ</option>
                    <option>Khác</option>
                  </select>
                </label>
                <label class="flex flex-col gap-1">
                  <span class="font-label text-label-sm text-on-surface">Người nhận / nhà cung cấp</span>
                  <input type="text" placeholder="Tuỳ chọn" class="w-full px-gutter-md py-1.5 rounded bg-surface border border-outline-variant font-body text-body-sm text-on-surface placeholder:text-outline focus:border-primary focus:outline-none">
                </label>
              </div>
              <label class="flex flex-col gap-1">
                <span class="font-label text-label-sm text-on-surface">Ghi chú</span>
                <textarea rows="2" placeholder="Tuỳ chọn" class="w-full px-gutter-md py-1.5 rounded bg-surface border border-outline-variant font-body text-body-sm text-on-surface placeholder:text-outline focus:border-primary focus:outline-none"></textarea>
              </label>
            </div>
            <div class="px-gutter-lg py-gutter-md border-t border-outline-variant bg-surface flex justify-end gap-gutter-sm">
              <button type="button" class="px-gutter-md py-1.5 rounded font-label text-label-sm text-on-surface-variant hover:bg-surface-container-low">Hủy</button>
              <button type="button" class="px-gutter-lg py-1.5 rounded bg-primary text-on-primary font-label text-label-lg hover:bg-on-primary-container">Lưu</button>
            </div>
          </div>
        </div>

        <!-- Modal hủy lý do -->
        <div class="relative bg-surface-container rounded-lg p-gutter-xl overflow-hidden">
          <div class="absolute inset-0 bg-on-surface/10" aria-hidden="true"></div>
          <div class="relative max-w-[440px] mx-auto bg-surface-container-lowest rounded-lg frame-shadow border border-outline-variant overflow-hidden">
            <div class="px-gutter-lg pt-gutter-md pb-gutter-sm border-b border-outline-variant flex items-center justify-between">
              <h3 class="font-headline text-headline-md text-error flex items-center gap-1">
                <span class="material-symbols-outlined text-[18px]" aria-hidden="true">cancel</span>Hủy khoản chi
              </h3>
              <span class="material-symbols-outlined text-[18px] text-on-surface-variant" aria-hidden="true">close</span>
            </div>
            <div class="p-gutter-lg flex flex-col gap-gutter-md">
              <p class="font-body text-body-sm text-on-surface">
                Hủy khoản chi <strong class="font-mono text-mono-sm">[PC-2026-0342]</strong> — 1.200.000 ₫. Giao dịch được giữ lại lịch sử, không xóa.
              </p>
              <label class="flex flex-col gap-1">
                <span class="font-label text-label-sm text-on-surface">Lý do hủy <span class="text-error">*</span></span>
                <input type="text" placeholder="vd: Ghi nhầm số tiền" class="w-full px-gutter-md py-1.5 rounded bg-surface border border-outline-variant font-body text-body-sm text-on-surface placeholder:text-outline focus:border-primary focus:outline-none">
              </label>
              <p class="font-body text-body-sm text-on-surface-variant flex items-start gap-1">
                <span class="material-symbols-outlined text-[15px] text-outline mt-0.5" aria-hidden="true">info</span>
                Sau khi hủy: dòng mờ đi, số tiền gạch ngang, lý do hiển thị ngay trên dòng sổ.
              </p>
            </div>
            <div class="px-gutter-lg py-gutter-md border-t border-outline-variant bg-surface flex justify-end gap-gutter-sm">
              <button type="button" class="px-gutter-md py-1.5 rounded font-label text-label-sm text-on-surface-variant hover:bg-surface-container-low">Đóng</button>
              <button type="button" class="px-gutter-lg py-1.5 rounded bg-error text-on-error font-label text-label-lg hover:brightness-95">Hủy khoản chi</button>
            </div>
          </div>
        </div>
      </div>

      <!-- Mobile variant -->
      <div class="phone-frame bg-surface-container-lowest rounded-xl border border-outline-variant overflow-hidden w-[320px] justify-self-center lg:justify-self-start max-w-full">
        <div class="px-gutter-md py-gutter-sm border-b border-outline-variant flex items-center justify-between">
          <span class="font-title text-title-sm">Khoản chi</span>
          <span class="inline-flex items-center justify-center w-7 h-7 rounded bg-primary text-on-primary"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">add</span></span>
        </div>
        <div class="flex flex-col divide-y divide-outline-variant">
          <div class="px-gutter-md py-gutter-sm">
            <div class="flex items-center justify-between gap-gutter-sm">
              <span class="font-label text-label-sm text-on-surface truncate">Hóa chất &amp; nguyên liệu — 1.200.000 ₫</span>
              <span class="shrink-0 inline-flex items-center px-gutter-sm py-0.5 rounded-full bg-success-container text-on-success-container font-label text-[11px]">Hiệu lực</span>
            </div>
            <div class="font-body text-body-sm text-on-surface-variant mt-0.5">03/12 · PC-2026-0342 · Chuyển khoản · Cửa hàng ABC</div>
            <div class="flex gap-2 mt-2">
              <button type="button" class="flex-1 inline-flex items-center justify-center gap-1 px-2 py-1 rounded border border-outline-variant font-label text-label-sm text-on-surface"><span class="material-symbols-outlined text-[14px]" aria-hidden="true">edit</span>Sửa</button>
              <button type="button" class="flex-1 inline-flex items-center justify-center gap-1 px-2 py-1 rounded border border-error/40 text-error font-label text-label-sm"><span class="material-symbols-outlined text-[14px]" aria-hidden="true">cancel</span>Hủy</button>
            </div>
          </div>
          <div class="px-gutter-md py-gutter-sm opacity-50">
            <div class="flex items-center justify-between gap-gutter-sm">
              <span class="font-label text-label-sm text-on-surface truncate">Vận chuyển — 1.000.000 ₫</span>
              <span class="shrink-0 inline-flex items-center px-gutter-sm py-0.5 rounded-full bg-error-container text-on-error-container font-label text-[11px]">Đã hủy</span>
            </div>
            <div class="font-body text-body-sm text-on-surface-variant mt-0.5">02/12 · PC-2026-0339 · Tiền mặt</div>
          </div>
        </div>
        <div class="px-gutter-md py-gutter-xs bg-surface font-body text-body-sm text-on-surface-variant">Thẻ đã hủy: mờ, không hiện nút thao tác</div>
      </div>

      <div class="bg-primary-container/50 border border-outline-variant rounded-lg p-gutter-md">
        <h4 class="font-label text-label-sm text-on-primary-container flex items-center gap-1 mb-1">
          <span class="material-symbols-outlined text-[15px]" aria-hidden="true">tips_and_updates</span>Ghi chú UX — Khoản chi
        </h4>
        <ul class="flex flex-col gap-1 font-body text-body-sm text-on-surface-variant list-disc pl-4">
          <li>Chỉ dòng <strong>Hiệu lực</strong> có nút Sửa/Hủy; dòng đã hủy không thao tác được nữa.</li>
          <li>Số tiền nhập chỉ nhận chữ số (lọc ký tự), validate &gt; 0 và bắt buộc chọn danh mục trước khi lưu.</li>
          <li>Hủy <strong>bắt buộc nhập lý do</strong> — dữ liệu audit cho mọi khoản tiền bị rút.</li>
          <li>Mobile: 2 nút Sửa/Hủy full-width dưới thẻ, dễ bấm bằng tay một cầm máy.</li>
          <li>Phân quyền: nút ẩn theo <span class="font-mono text-mono-sm">Finance.Expense.Create / Update / Cancel</span>.</li>
        </ul>
      </div>
    </section>

    <!-- ===== MÀN 4: THU KHÁC ===== -->
    <section class="flex flex-col gap-gutter-md">
      <div class="flex items-center gap-gutter-sm">
        <span class="w-6 h-6 rounded bg-secondary text-on-secondary flex items-center justify-center font-label text-label-sm">4</span>
        <h2 class="font-headline text-headline-md text-on-surface">Thu khác + modal ghi/sửa</h2>
        <span class="font-mono text-mono-sm text-on-surface-variant">/app/finance/incomes · giống Khoản chi, đổi chi tiết</span>
      </div>

      <div class="bg-surface-container-lowest border border-outline-variant rounded-lg frame-shadow overflow-hidden">
        <div class="px-gutter-xl pt-gutter-lg pb-gutter-md flex flex-wrap items-end justify-between gap-gutter-md">
          <div>
            <h3 class="font-headline text-[20px] leading-[26px] text-on-surface">Thu khác</h3>
            <p class="font-body text-body-sm text-on-surface-variant mt-0.5">Thu ngoài đơn hàng — bán phụ kiện, cọc giữ chỗ, bồi hoàn…</p>
          </div>
          <button type="button" class="inline-flex items-center gap-gutter-xs px-gutter-lg py-1.5 rounded bg-primary text-on-primary font-label text-label-lg hover:bg-on-primary-container transition-colors duration-state-change">
            <span class="material-symbols-outlined text-[16px]" aria-hidden="true">add</span>
            Ghi thu khác
          </button>
        </div>

        <div class="border-t border-outline-variant overflow-x-auto">
          <table class="w-full text-body-sm">
            <thead>
              <tr class="bg-surface text-on-surface-variant border-b border-outline-variant">
                <th class="text-left py-2 px-gutter-xl font-label font-medium whitespace-nowrap">Ngày</th>
                <th class="text-left py-2 px-gutter-md font-label font-medium">Mã</th>
                <th class="text-left py-2 px-gutter-md font-label font-medium">Danh mục</th>
                <th class="text-left py-2 px-gutter-md font-label font-medium">Nguồn thu</th>
                <th class="text-left py-2 px-gutter-md font-label font-medium whitespace-nowrap">Phương thức</th>
                <th class="text-right py-2 px-gutter-md font-label font-medium whitespace-nowrap">Số tiền</th>
                <th class="text-left py-2 px-gutter-md font-label font-medium whitespace-nowrap">Trạng thái</th>
                <th class="text-right py-2 pr-gutter-xl font-label font-medium whitespace-nowrap">Thao tác</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-outline-variant">
              <tr class="hover:bg-surface-container-low/60 transition-colors duration-state-change">
                <td class="py-2.5 px-gutter-xl whitespace-nowrap text-on-surface-variant">03/12/2026</td>
                <td class="py-2.5 px-gutter-md font-medium">PT-2026-0128</td>
                <td class="py-2.5 px-gutter-md">Bán phụ kiện</td>
                <td class="py-2.5 px-gutter-md text-on-surface-variant">Khách lẻ</td>
                <td class="py-2.5 px-gutter-md whitespace-nowrap">Tiền mặt</td>
                <td class="py-2.5 px-gutter-md text-right font-bold tabular-nums whitespace-nowrap">45.000 ₫</td>
                <td class="py-2.5 px-gutter-md">
                  <span class="inline-flex items-center gap-gutter-xs px-gutter-sm py-0.5 rounded-full bg-success-container text-on-success-container font-label text-label-sm">
                    <span class="w-1.5 h-1.5 rounded-full bg-success" aria-hidden="true"></span>Hiệu lực
                  </span>
                </td>
                <td class="py-2.5 pr-gutter-xl text-right whitespace-nowrap">
                  <button type="button" aria-label="Sửa" title="Sửa" class="w-7 h-7 inline-flex items-center justify-center rounded text-on-surface-variant hover:bg-surface-container-low"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">edit</span></button>
                  <button type="button" aria-label="Hủy phiếu thu" title="Hủy phiếu thu" class="w-7 h-7 inline-flex items-center justify-center rounded text-error hover:bg-error-container"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">cancel</span></button>
                </td>
              </tr>
              <tr class="hover:bg-surface-container-low/60 transition-colors duration-state-change">
                <td class="py-2.5 px-gutter-xl whitespace-nowrap text-on-surface-variant">01/12/2026</td>
                <td class="py-2.5 px-gutter-md font-medium">PT-2026-0121</td>
                <td class="py-2.5 px-gutter-md">Cọc giữ đồ</td>
                <td class="py-2.5 px-gutter-md text-on-surface-variant">Nguyễn Minh Anh</td>
                <td class="py-2.5 px-gutter-md whitespace-nowrap">Chuyển khoản</td>
                <td class="py-2.5 px-gutter-md text-right font-bold tabular-nums whitespace-nowrap">200.000 ₫</td>
                <td class="py-2.5 px-gutter-md">
                  <span class="inline-flex items-center gap-gutter-xs px-gutter-sm py-0.5 rounded-full bg-success-container text-on-success-container font-label text-label-sm">
                    <span class="w-1.5 h-1.5 rounded-full bg-success" aria-hidden="true"></span>Hiệu lực
                  </span>
                </td>
                <td class="py-2.5 pr-gutter-xl text-right whitespace-nowrap">
                  <button type="button" aria-label="Sửa" title="Sửa" class="w-7 h-7 inline-flex items-center justify-center rounded text-on-surface-variant hover:bg-surface-container-low"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">edit</span></button>
                  <button type="button" aria-label="Hủy phiếu thu" title="Hủy phiếu thu" class="w-7 h-7 inline-flex items-center justify-center rounded text-error hover:bg-error-container"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">cancel</span></button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <div class="relative bg-surface-container rounded-lg p-gutter-xl overflow-hidden max-w-[520px]">
        <div class="absolute inset-0 bg-on-surface/10" aria-hidden="true"></div>
        <div class="relative bg-surface-container-lowest rounded-lg frame-shadow border border-outline-variant overflow-hidden">
          <div class="px-gutter-lg pt-gutter-md pb-gutter-sm border-b border-outline-variant flex items-center justify-between">
            <h3 class="font-headline text-headline-md text-on-surface">Ghi thu khác</h3>
            <span class="material-symbols-outlined text-[18px] text-on-surface-variant" aria-hidden="true">close</span>
          </div>
          <div class="p-gutter-lg flex flex-col gap-gutter-md">
            <label class="flex flex-col gap-1">
              <span class="font-label text-label-sm text-on-surface">Số tiền (VND) <span class="text-error">*</span></span>
              <input type="text" inputmode="numeric" placeholder="vd 45000" class="w-full px-gutter-md py-1.5 rounded bg-surface border border-outline-variant font-mono text-mono-sm tabular-nums text-on-surface placeholder:text-outline focus:border-primary focus:outline-none">
            </label>
            <div class="grid grid-cols-2 gap-gutter-md">
              <label class="flex flex-col gap-1">
                <span class="font-label text-label-sm text-on-surface">Danh mục thu <span class="text-error">*</span></span>
                <select class="w-full px-gutter-md py-1.5 rounded bg-surface border border-outline-variant font-body text-body-sm text-on-surface focus:border-primary focus:outline-none">
                  <option>Bán phụ kiện</option>
                  <option>Cọc giữ đồ</option>
                  <option>Khác</option>
                </select>
              </label>
              <label class="flex flex-col gap-1">
                <span class="font-label text-label-sm text-on-surface">Ngày thu <span class="text-error">*</span></span>
                <input type="date" value="2026-12-03" class="w-full px-gutter-md py-1.5 rounded bg-surface border border-outline-variant font-mono text-mono-sm text-on-surface focus:border-primary focus:outline-none">
              </label>
            </div>
            <div class="grid grid-cols-2 gap-gutter-md">
              <label class="flex flex-col gap-1">
                <span class="font-label text-label-sm text-on-surface">Phương thức thu</span>
                <select class="w-full px-gutter-md py-1.5 rounded bg-surface border border-outline-variant font-body text-body-sm text-on-surface focus:border-primary focus:outline-none">
                  <option>Tiền mặt</option>
                  <option>Chuyển khoản</option>
                  <option>Thẻ</option>
                  <option>Khác</option>
                </select>
              </label>
              <label class="flex flex-col gap-1">
                <span class="font-label text-label-sm text-on-surface">Nguồn thu (khách/đơn vị)</span>
                <input type="text" placeholder="Tuỳ chọn" class="w-full px-gutter-md py-1.5 rounded bg-surface border border-outline-variant font-body text-body-sm text-on-surface placeholder:text-outline focus:border-primary focus:outline-none">
              </label>
            </div>
            <label class="flex flex-col gap-1">
              <span class="font-label text-label-sm text-on-surface">Ghi chú</span>
              <textarea rows="2" placeholder="Tuỳ chọn" class="w-full px-gutter-md py-1.5 rounded bg-surface border border-outline-variant font-body text-body-sm text-on-surface placeholder:text-outline focus:border-primary focus:outline-none"></textarea>
            </label>
          </div>
          <div class="px-gutter-lg py-gutter-md border-t border-outline-variant bg-surface flex justify-end gap-gutter-sm">
            <button type="button" class="px-gutter-md py-1.5 rounded font-label text-label-sm text-on-surface-variant hover:bg-surface-container-low">Hủy</button>
            <button type="button" class="px-gutter-lg py-1.5 rounded bg-primary text-on-primary font-label text-label-lg hover:bg-on-primary-container">Lưu</button>
          </div>
        </div>
      </div>

      <div class="bg-primary-container/50 border border-outline-variant rounded-lg p-gutter-md">
        <h4 class="font-label text-label-sm text-on-primary-container flex items-center gap-1 mb-1">
          <span class="material-symbols-outlined text-[15px]" aria-hidden="true">tips_and_updates</span>Ghi chú UX — Thu khác
        </h4>
        <ul class="flex flex-col gap-1 font-body text-body-sm text-on-surface-variant list-disc pl-4">
          <li>Bố cục, trạng thái, quy tắc hủy <strong>giống hệt Khoản chi</strong> — nhân viên học một lần dùng được cả hai.</li>
          <li>Khác biệt duy nhất: field <strong>"Nguồn thu"</strong> thay "Người nhận"; danh mục dùng nhóm <span class="font-mono text-mono-sm">income</span>.</li>
          <li>Phân quyền: <span class="font-mono text-mono-sm">Finance.Income.Create / Update / Cancel</span>.</li>
        </ul>
      </div>
    </section>

    <!-- ===== MÀN 5: DANH MỤC ===== -->
    <section class="flex flex-col gap-gutter-md">
      <div class="flex items-center gap-gutter-sm">
        <span class="w-6 h-6 rounded bg-secondary text-on-secondary flex items-center justify-center font-label text-label-sm">5</span>
        <h2 class="font-headline text-headline-md text-on-surface">Danh mục thu/chi + modal thêm</h2>
        <span class="font-mono text-mono-sm text-on-surface-variant">/app/finance/categories</span>
      </div>

      <div class="bg-surface-container-lowest border border-outline-variant rounded-lg frame-shadow overflow-hidden">
        <div class="px-gutter-xl pt-gutter-lg pb-gutter-md flex flex-wrap items-end justify-between gap-gutter-md">
          <div>
            <h3 class="font-headline text-[20px] leading-[26px] text-on-surface">Danh mục thu/chi</h3>
            <p class="font-body text-body-sm text-on-surface-variant mt-0.5">Nhóm khoản để tổng quan báo cáo — tắt hoạt động thay vì xóa</p>
          </div>
          <button type="button" class="inline-flex items-center gap-gutter-xs px-gutter-lg py-1.5 rounded bg-primary text-on-primary font-label text-label-lg hover:bg-on-primary-container transition-colors duration-state-change">
            <span class="material-symbols-outlined text-[16px]" aria-hidden="true">add</span>
            Thêm danh mục
          </button>
        </div>

        <div class="border-t border-outline-variant grid grid-cols-1 md:grid-cols-2 divide-y md:divide-y-0 md:divide-x divide-outline-variant">
          <div class="p-gutter-lg">
            <h4 class="font-title text-title-sm text-warning mb-gutter-sm flex items-center gap-1">
              <span class="material-symbols-outlined text-[16px]" aria-hidden="true">north_east</span>Khoản chi
            </h4>
            <div class="flex flex-col divide-y divide-outline-variant">
              <div class="flex items-center justify-between py-gutter-sm">
                <div class="flex flex-col">
                  <span class="font-label text-label-sm text-on-surface">Hóa chất &amp; nguyên liệu</span>
                  <span class="font-body text-body-sm text-on-surface-variant">Đang dùng — 24 khoản chi tháng này</span>
                </div>
                <span class="inline-flex items-center w-9 h-5 rounded-full bg-success px-0.5 shrink-0"><span class="w-4 h-4 rounded-full bg-white ml-auto shadow" aria-hidden="true"></span></span>
              </div>
              <div class="flex items-center justify-between py-gutter-sm">
                <div class="flex flex-col">
                  <span class="font-label text-label-sm text-on-surface">Vận chuyển</span>
                  <span class="font-body text-body-sm text-on-surface-variant">Đang dùng — 11 khoản chi</span>
                </div>
                <span class="inline-flex items-center w-9 h-5 rounded-full bg-success px-0.5 shrink-0"><span class="w-4 h-4 rounded-full bg-white ml-auto shadow" aria-hidden="true"></span></span>
              </div>
              <div class="flex items-center justify-between py-gutter-sm opacity-60">
                <div class="flex flex-col">
                  <span class="font-label text-label-sm text-on-surface">Trang thiết bị <span class="font-body text-body-sm text-on-surface-variant">· tắt</span></span>
                  <span class="font-body text-body-sm text-on-surface-variant">Ẩn khỏi form ghi mới — dữ liệu cũ giữ nguyên</span>
                </div>
                <span class="inline-flex items-center w-9 h-5 rounded-full bg-surface-container-high px-0.5 shrink-0"><span class="w-4 h-4 rounded-full bg-white shadow" aria-hidden="true"></span></span>
              </div>
            </div>
          </div>
          <div class="p-gutter-lg">
            <h4 class="font-title text-title-sm text-secondary mb-gutter-sm flex items-center gap-1">
              <span class="material-symbols-outlined text-[16px]" aria-hidden="true">south_west</span>Khoản thu
            </h4>
            <div class="flex flex-col divide-y divide-outline-variant">
              <div class="flex items-center justify-between py-gutter-sm">
                <div class="flex flex-col">
                  <span class="font-label text-label-sm text-on-surface">Bán phụ kiện</span>
                  <span class="font-body text-body-sm text-on-surface-variant">Đang dùng — 5 phiếu thu tháng này</span>
                </div>
                <span class="inline-flex items-center w-9 h-5 rounded-full bg-success px-0.5 shrink-0"><span class="w-4 h-4 rounded-full bg-white ml-auto shadow" aria-hidden="true"></span></span>
              </div>
              <div class="flex items-center justify-between py-gutter-sm">
                <div class="flex flex-col">
                  <span class="font-label text-label-sm text-on-surface">Cọc giữ đồ</span>
                  <span class="font-body text-body-sm text-on-surface-variant">Đang dùng — 2 phiếu thu</span>
                </div>
                <span class="inline-flex items-center w-9 h-5 rounded-full bg-success px-0.5 shrink-0"><span class="w-4 h-4 rounded-full bg-white ml-auto shadow" aria-hidden="true"></span></span>
              </div>
            </div>
          </div>
        </div>
      </div>

      <div class="relative bg-surface-container rounded-lg p-gutter-xl overflow-hidden max-w-[480px]">
        <div class="absolute inset-0 bg-on-surface/10" aria-hidden="true"></div>
        <div class="relative bg-surface-container-lowest rounded-lg frame-shadow border border-outline-variant overflow-hidden">
          <div class="px-gutter-lg pt-gutter-md pb-gutter-sm border-b border-outline-variant flex items-center justify-between">
            <h3 class="font-headline text-headline-md text-on-surface">Thêm danh mục</h3>
            <span class="material-symbols-outlined text-[18px] text-on-surface-variant" aria-hidden="true">close</span>
          </div>
          <div class="p-gutter-lg flex flex-col gap-gutter-md">
            <label class="flex flex-col gap-1">
              <span class="font-label text-label-sm text-on-surface">Tên danh mục <span class="text-error">*</span></span>
              <input type="text" placeholder="vd: Marketing" class="w-full px-gutter-md py-1.5 rounded bg-surface border border-outline-variant font-body text-body-sm text-on-surface placeholder:text-outline focus:border-primary focus:outline-none">
            </label>
            <div class="flex flex-col gap-1">
              <span class="font-label text-label-sm text-on-surface">Loại danh mục</span>
              <div class="inline-flex items-center gap-gutter-xs p-1 rounded-md bg-surface-container-low border border-outline-variant w-fit">
                <button type="button" class="px-gutter-md py-1 rounded bg-surface-container-lowest text-on-surface font-label text-label-sm shadow-sm">Khoản chi</button>
                <button type="button" class="px-gutter-md py-1 rounded text-on-surface-variant hover:text-on-surface font-label text-label-sm">Khoản thu</button>
              </div>
            </div>
          </div>
          <div class="px-gutter-lg py-gutter-md border-t border-outline-variant bg-surface flex justify-end gap-gutter-sm">
            <button type="button" class="px-gutter-md py-1.5 rounded font-label text-label-sm text-on-surface-variant hover:bg-surface-container-low">Đóng</button>
            <button type="button" class="px-gutter-lg py-1.5 rounded bg-primary text-on-primary font-label text-label-lg hover:bg-on-primary-container">Lưu</button>
          </div>
        </div>
      </div>

      <div class="bg-primary-container/50 border border-outline-variant rounded-lg p-gutter-md">
        <h4 class="font-label text-label-sm text-on-primary-container flex items-center gap-1 mb-1">
          <span class="material-symbols-outlined text-[15px]" aria-hidden="true">tips_and_updates</span>Ghi chú UX — Danh mục
        </h4>
        <ul class="flex flex-col gap-1 font-body text-body-sm text-on-surface-variant list-disc pl-4">
          <li>Hai cột Chi / Thu tách rõ màu (cam / xanh ngọc) — khớp màu thẻ ở Tổng quan.</li>
          <li><strong>Không xóa danh mục</strong> — chỉ tắt hoạt động (switch); tắt thì ẩn khỏi form ghi mới, dữ liệu cũ và báo cáo lịch sử giữ nguyên.</li>
          <li>Mỗi dòng kèm số phát sinh tháng này — biết danh mục nào đang sống trước khi tắt.</li>
          <li>Sửa danh mục chỉ đổi tên; loại (chi/thu) không đổi được sau tạo.</li>
          <li>Phân quyền: <span class="font-mono text-mono-sm">Finance.Categories</span>.</li>
        </ul>
      </div>
    </section>

  </main>
</body></html>
