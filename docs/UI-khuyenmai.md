<!DOCTYPE html><html lang="vi"><head>
  <meta charset="UTF-8">
  <meta name="viewport" content="width=device-width, initial-scale=1.0">
  <title>KLaundryApp — Khuyến mãi &amp; Tích điểm · Đặc tả UX/UI</title>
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
  </style>
</head>
<body class="bg-surface text-on-surface font-body min-h-screen flex flex-col">
  <!-- Doc header -->
  <header class="bg-surface-container-lowest border-b border-outline-variant px-gutter-lg py-gutter-md sticky top-0 z-20">
    <div class="flex flex-wrap items-center justify-between gap-gutter-md">
      <div class="flex items-center gap-gutter-sm">
        <div class="w-8 h-8 rounded bg-tertiary text-on-tertiary flex items-center justify-center">
          <span class="material-symbols-outlined text-[18px]" aria-hidden="true">loyalty</span>
        </div>
        <div class="flex flex-col">
          <span class="font-title text-title-sm text-on-surface leading-none">KLaundryApp — Khuyến mãi &amp; Tích điểm</span>
          <span class="font-label text-label-sm text-on-surface-variant">Đặc tả UX/UI · 4 màn hình + 1 modal · cập nhật 03/12/2026</span>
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
        <span class="px-gutter-md py-1 rounded-full bg-surface-container-low border border-outline-variant">Danh sách</span>
        <span class="material-symbols-outlined text-[16px] text-outline" aria-hidden="true">arrow_forward</span>
        <span class="px-gutter-md py-1 rounded-full bg-surface-container-low border border-outline-variant">Tạo/Sửa (5 bước)</span>
        <span class="material-symbols-outlined text-[16px] text-outline" aria-hidden="true">arrow_forward</span>
        <span class="px-gutter-md py-1 rounded-full bg-success-container text-on-success-container">Kích hoạt → Đang chạy</span>
        <span class="material-symbols-outlined text-[16px] text-outline" aria-hidden="true">arrow_forward</span>
        <span class="px-gutter-md py-1 rounded-full bg-surface-container-low border border-outline-variant">Đơn thỏa điều kiện → tự cấp thưởng</span>
        <span class="material-symbols-outlined text-[16px] text-outline" aria-hidden="true">arrow_forward</span>
        <span class="px-gutter-md py-1 rounded-full bg-tertiary-container text-on-tertiary-container">Khách nhận thưởng (có hạn dùng)</span>
      </div>
      <ul class="mt-gutter-md flex flex-col gap-1 font-body text-body-sm text-on-surface-variant list-disc pl-4">
        <li>Một đơn chỉ nhận <strong>một</strong> chương trình giảm giá tốt nhất; cộng dồn chỉ khi bật "stackable".</li>
        <li>"Tạm dừng" không cấp thưởng mới; thưởng đã cấp vẫn dùng theo hạn.</li>
        <li>Chỉ xoá được chương trình <strong>nháp</strong> chưa phát sinh dữ liệu.</li>
        <li>Kích hoạt thất bại nếu cấu hình thiếu (tên, điều kiện, phần thưởng) — báo lỗi cụ thể từng bước.</li>
      </ul>
    </section>
    <!-- ===== MÀN 1: DANH SÁCH ===== -->
    <section class="flex flex-col gap-gutter-md">
      <div class="flex items-center gap-gutter-sm">
        <span class="w-6 h-6 rounded bg-primary text-on-primary flex items-center justify-center font-label text-label-sm">1</span>
        <h2 class="font-headline text-headline-md text-on-surface">Danh sách chương trình</h2>
        <span class="font-mono text-mono-sm text-on-surface-variant">/app/promotions</span>
      </div>
      <div class="bg-surface-container-lowest border border-outline-variant rounded-lg frame-shadow overflow-hidden">
        <!-- Page header -->
        <div class="px-gutter-xl pt-gutter-lg pb-gutter-md flex flex-wrap items-end justify-between gap-gutter-md">
          <div>
            <h3 class="font-headline text-[20px] leading-[26px] text-on-surface">Khuyến mãi</h3>
            <p class="font-body text-body-sm text-on-surface-variant mt-0.5">Chương trình khuyến mãi và phần thưởng khách hàng</p>
          </div>
          <div class="flex items-center gap-gutter-sm">
            <button type="button" class="inline-flex items-center gap-gutter-xs px-gutter-md py-1.5 rounded bg-surface-container-lowest text-on-surface border border-outline-variant font-label text-label-sm hover:bg-surface-container-low transition-colors duration-state-change">
              <span class="material-symbols-outlined text-[16px] text-on-surface-variant" aria-hidden="true">settings</span>
              Tích điểm
            </button>
            <button type="button" class="inline-flex items-center gap-gutter-xs px-gutter-lg py-1.5 rounded bg-primary text-on-primary font-label text-label-lg hover:bg-on-primary-container transition-colors duration-state-change">
              <span class="material-symbols-outlined text-[16px]" aria-hidden="true">add</span>
              Tạo chương trình
            </button>
          </div>
        </div>
        <!-- Stat tiles -->
        <div class="px-gutter-xl pb-gutter-md grid grid-cols-2 md:grid-cols-4 gap-gutter-sm">
          <div class="flex items-center gap-gutter-sm rounded-md border border-outline-variant bg-surface px-gutter-md py-gutter-sm">
            <span class="material-symbols-outlined text-[20px] text-success" aria-hidden="true">play_circle</span>
            <div class="flex flex-col">
              <span class="font-headline text-headline-md text-on-surface leading-none">2</span>
              <span class="font-label text-label-sm text-on-surface-variant">Đang chạy</span>
            </div>
          </div>
          <div class="flex items-center gap-gutter-sm rounded-md border border-warning/30 bg-warning-container/40 px-gutter-md py-gutter-sm">
            <span class="material-symbols-outlined text-[20px] text-warning" aria-hidden="true">schedule</span>
            <div class="flex flex-col">
              <span class="font-headline text-headline-md text-on-surface leading-none">1</span>
              <span class="font-label text-label-sm text-on-surface-variant">Sắp kết thúc ≤ 7 ngày</span>
            </div>
          </div>
          <div class="flex items-center gap-gutter-sm rounded-md border border-outline-variant bg-surface px-gutter-md py-gutter-sm">
            <span class="material-symbols-outlined text-[20px] text-on-surface-variant" aria-hidden="true">edit_note</span>
            <div class="flex flex-col">
              <span class="font-headline text-headline-md text-on-surface leading-none">1</span>
              <span class="font-label text-label-sm text-on-surface-variant">Bản nháp</span>
            </div>
          </div>
          <div class="flex items-center gap-gutter-sm rounded-md border border-tertiary/30 bg-tertiary-container/40 px-gutter-md py-gutter-sm">
            <span class="material-symbols-outlined text-[20px] text-tertiary" aria-hidden="true">stars</span>
            <div class="flex flex-col">
              <span class="font-headline text-headline-md text-on-surface leading-none">312</span>
              <span class="font-label text-label-sm text-on-surface-variant">Điểm đã cấp (tháng)</span>
            </div>
          </div>
        </div>
        <!-- Toolbar: search + filter -->
        <div class="px-gutter-xl pb-gutter-md flex flex-wrap items-center justify-between gap-gutter-sm">
          <div class="relative flex items-center w-full max-w-[320px]">
            <span class="material-symbols-outlined text-[16px] text-outline absolute left-2.5 pointer-events-none" aria-hidden="true">search</span>
            <input type="search" placeholder="Tìm tên chương trình…" class="w-full pl-8 pr-gutter-md py-1.5 rounded bg-surface border border-outline-variant text-on-surface placeholder:text-outline font-body text-body-sm focus:border-primary focus:outline-none">
          </div>
          <div class="inline-flex items-center gap-gutter-xs p-1 rounded-md bg-surface-container-low border border-outline-variant" role="group" aria-label="Lọc trạng thái">
            <button type="button" class="px-gutter-md py-1 rounded bg-surface-container-lowest text-on-surface font-label text-label-sm shadow-sm">Tất cả</button>
            <button type="button" class="px-gutter-md py-1 rounded text-on-surface-variant hover:text-on-surface font-label text-label-sm">Nháp</button>
            <button type="button" class="px-gutter-md py-1 rounded text-on-surface-variant hover:text-on-surface font-label text-label-sm">Đang chạy</button>
            <button type="button" class="px-gutter-md py-1 rounded text-on-surface-variant hover:text-on-surface font-label text-label-sm">Tạm dừng</button>
          </div>
        </div>
        <!-- Table -->
        <div class="border-t border-outline-variant overflow-x-auto">
          <table class="w-full text-body-sm">
            <thead>
              <tr class="bg-surface text-on-surface-variant border-b border-outline-variant">
                <th class="text-left py-2 px-gutter-xl font-label font-medium whitespace-nowrap">Chương trình</th>
                <th class="text-left py-2 px-gutter-md font-label font-medium">Điều kiện → Thưởng</th>
                <th class="text-left py-2 px-gutter-md font-label font-medium whitespace-nowrap">Thời hạn</th>
                <th class="text-left py-2 px-gutter-md font-label font-medium whitespace-nowrap">Trạng thái</th>
                <th class="text-right py-2 pr-gutter-xl font-label font-medium whitespace-nowrap">Thao tác</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-outline-variant">
              <tr class="hover:bg-surface-container-low/60 transition-colors duration-state-change cursor-pointer">
                <td class="py-2.5 px-gutter-xl">
                  <div class="font-label text-label-lg text-on-surface">Giặt 10 lần tặng 1 lần</div>
                  <div class="font-body text-body-sm text-on-surface-variant mt-0.5">Khách mới · tự áp dụng</div>
                </td>
                <td class="py-2.5 px-gutter-md">
                  <div class="flex flex-col gap-0.5">
                    <span class="inline-flex items-center gap-1 text-on-surface-variant"><span class="material-symbols-outlined text-[14px]" aria-hidden="true">repeat</span>Số lượt giặt (10)</span>
                    <span class="inline-flex items-center gap-1 text-on-surface"><span class="material-symbols-outlined text-[14px] text-success" aria-hidden="true">card_giftcard</span>Miễn phí 1 lượt giặt sấy ≤ 6 kg</span>
                  </div>
                </td>
                <td class="py-2.5 px-gutter-md whitespace-nowrap text-on-surface-variant">01/12 → 31/12/2026<br><span class="font-mono text-mono-sm text-success">còn 28 ngày</span></td>
                <td class="py-2.5 px-gutter-md">
                  <span class="inline-flex items-center gap-gutter-xs px-gutter-sm py-0.5 rounded-full bg-success-container text-on-success-container font-label text-label-sm">
                    <span class="w-1.5 h-1.5 rounded-full bg-success" aria-hidden="true"></span>Đang chạy
                  </span>
                </td>
                <td class="py-2.5 pr-gutter-xl text-right whitespace-nowrap">
                  <button type="button" aria-label="Sửa" class="w-7 h-7 inline-flex items-center justify-center rounded text-on-surface-variant hover:bg-surface-container-low"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">edit</span></button>
                  <button type="button" aria-label="Tạm dừng" class="w-7 h-7 inline-flex items-center justify-center rounded text-warning hover:bg-warning-container"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">pause_circle</span></button>
                </td>
              </tr>
              <tr class="hover:bg-surface-container-low/60 transition-colors duration-state-change cursor-pointer">
                <td class="py-2.5 px-gutter-xl">
                  <div class="font-label text-label-lg text-on-surface">Sinh nhật giảm 15%</div>
                  <div class="font-body text-body-sm text-on-surface-variant mt-0.5">Tự áp dụng trong tháng sinh nhật</div>
                </td>
                <td class="py-2.5 px-gutter-md">
                  <div class="flex flex-col gap-0.5">
                    <span class="inline-flex items-center gap-1 text-on-surface-variant"><span class="material-symbols-outlined text-[14px]" aria-hidden="true">cake</span>Tháng sinh nhật</span>
                    <span class="inline-flex items-center gap-1 text-on-surface"><span class="material-symbols-outlined text-[14px] text-success" aria-hidden="true">percent</span>Giảm 15% · tối đa 50.000 ₫</span>
                  </div>
                </td>
                <td class="py-2.5 px-gutter-md whitespace-nowrap text-on-surface-variant">Không giới hạn</td>
                <td class="py-2.5 px-gutter-md">
                  <span class="inline-flex items-center gap-gutter-xs px-gutter-sm py-0.5 rounded-full bg-success-container text-on-success-container font-label text-label-sm">
                    <span class="w-1.5 h-1.5 rounded-full bg-success" aria-hidden="true"></span>Đang chạy
                  </span>
                </td>
                <td class="py-2.5 pr-gutter-xl text-right whitespace-nowrap">
                  <button type="button" aria-label="Sửa" class="w-7 h-7 inline-flex items-center justify-center rounded text-on-surface-variant hover:bg-surface-container-low"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">edit</span></button>
                  <button type="button" aria-label="Tạm dừng" class="w-7 h-7 inline-flex items-center justify-center rounded text-warning hover:bg-warning-container"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">pause_circle</span></button>
                </td>
              </tr>
              <tr class="hover:bg-surface-container-low/60 transition-colors duration-state-change cursor-pointer">
                <td class="py-2.5 px-gutter-xl">
                  <div class="font-label text-label-lg text-on-surface">Thứ 4 giá hời giảm 20%</div>
                  <div class="font-body text-body-sm text-on-surface-variant mt-0.5">Chọn thủ công khi tạo đơn</div>
                </td>
                <td class="py-2.5 px-gutter-md">
                  <div class="flex flex-col gap-0.5">
                    <span class="inline-flex items-center gap-1 text-on-surface-variant"><span class="material-symbols-outlined text-[14px]" aria-hidden="true">date_range</span>Ngày trong tuần (T4)</span>
                    <span class="inline-flex items-center gap-1 text-on-surface"><span class="material-symbols-outlined text-[14px] text-success" aria-hidden="true">percent</span>Giảm 20%</span>
                  </div>
                </td>
                <td class="py-2.5 px-gutter-md whitespace-nowrap text-on-surface-variant">04/12 → 07/12/2026<br><span class="font-mono text-mono-sm text-warning">còn 4 ngày</span></td>
                <td class="py-2.5 px-gutter-md">
                  <span class="inline-flex items-center gap-gutter-xs px-gutter-sm py-0.5 rounded-full bg-success-container text-on-success-container font-label text-label-sm">
                    <span class="w-1.5 h-1.5 rounded-full bg-success" aria-hidden="true"></span>Đang chạy
                  </span>
                  <span class="inline-flex items-center px-gutter-sm py-0.5 rounded-full bg-warning-container text-on-warning-container font-label text-label-sm ml-1">Sắp hết</span>
                </td>
                <td class="py-2.5 pr-gutter-xl text-right whitespace-nowrap">
                  <button type="button" aria-label="Sửa" class="w-7 h-7 inline-flex items-center justify-center rounded text-on-surface-variant hover:bg-surface-container-low"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">edit</span></button>
                  <button type="button" aria-label="Tạm dừng" class="w-7 h-7 inline-flex items-center justify-center rounded text-warning hover:bg-warning-container"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">pause_circle</span></button>
                </td>
              </tr>
              <tr class="hover:bg-surface-container-low/60 transition-colors duration-state-change cursor-pointer">
                <td class="py-2.5 px-gutter-xl">
                  <div class="font-label text-label-lg text-on-surface">Khách mới giảm 30.000₫</div>
                  <div class="font-body text-body-sm text-on-surface-variant mt-0.5">Đơn đầu tiên · đơn từ 100.000₫</div>
                </td>
                <td class="py-2.5 px-gutter-md">
                  <div class="flex flex-col gap-0.5">
                    <span class="inline-flex items-center gap-1 text-on-surface-variant"><span class="material-symbols-outlined text-[14px]" aria-hidden="true">person_add</span>Khách mới</span>
                    <span class="inline-flex items-center gap-1 text-on-surface"><span class="material-symbols-outlined text-[14px] text-success" aria-hidden="true">payments</span>Giảm tiền cố định 30.000 ₫</span>
                  </div>
                </td>
                <td class="py-2.5 px-gutter-md whitespace-nowrap text-on-surface-variant">Chưa đặt</td>
                <td class="py-2.5 px-gutter-md">
                  <span class="inline-flex items-center gap-gutter-xs px-gutter-sm py-0.5 rounded-full bg-surface-container-low text-on-surface-variant font-label text-label-sm border border-outline-variant">
                    <span class="w-1.5 h-1.5 rounded-full bg-outline" aria-hidden="true"></span>Nháp
                  </span>
                </td>
                <td class="py-2.5 pr-gutter-xl text-right whitespace-nowrap">
                  <button type="button" aria-label="Sửa" class="w-7 h-7 inline-flex items-center justify-center rounded text-on-surface-variant hover:bg-surface-container-low"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">edit</span></button>
                  <button type="button" aria-label="Kích hoạt" class="w-7 h-7 inline-flex items-center justify-center rounded text-success hover:bg-success-container"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">play_arrow</span></button>
                  <button type="button" aria-label="Xóa" class="w-7 h-7 inline-flex items-center justify-center rounded text-error hover:bg-error-container"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">delete</span></button>
                </td>
              </tr>
              <tr class="hover:bg-surface-container-low/60 transition-colors duration-state-change cursor-pointer">
                <td class="py-2.5 px-gutter-xl">
                  <div class="font-label text-label-lg text-on-surface">Tích điểm đổi quà</div>
                  <div class="font-body text-body-sm text-on-surface-variant mt-0.5">Ngưng cấp thưởng mới, thưởng cũ còn hạn</div>
                </td>
                <td class="py-2.5 px-gutter-md">
                  <div class="flex flex-col gap-0.5">
                    <span class="inline-flex items-center gap-1 text-on-surface-variant"><span class="material-symbols-outlined text-[14px]" aria-hidden="true">savings</span>Chi tiêu 1.000.000 ₫ / 90 ngày</span>
                    <span class="inline-flex items-center gap-1 text-on-surface"><span class="material-symbols-outlined text-[14px] text-tertiary" aria-hidden="true">stars</span>Tặng 100 điểm</span>
                  </div>
                </td>
                <td class="py-2.5 px-gutter-md whitespace-nowrap text-on-surface-variant">01/11 → 30/11/2026</td>
                <td class="py-2.5 px-gutter-md">
                  <span class="inline-flex items-center gap-gutter-xs px-gutter-sm py-0.5 rounded-full bg-warning-container text-on-warning-container font-label text-label-sm">
                    <span class="w-1.5 h-1.5 rounded-full bg-warning" aria-hidden="true"></span>Tạm dừng
                  </span>
                </td>
                <td class="py-2.5 pr-gutter-xl text-right whitespace-nowrap">
                  <button type="button" aria-label="Sửa" class="w-7 h-7 inline-flex items-center justify-center rounded text-on-surface-variant hover:bg-surface-container-low"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">edit</span></button>
                  <button type="button" aria-label="Kích hoạt" class="w-7 h-7 inline-flex items-center justify-center rounded text-success hover:bg-success-container"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">play_arrow</span></button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>
      <!-- Ghi chú UX màn 1 + mobile -->
      <div class="grid grid-cols-1 lg:grid-cols-[1fr_340px] gap-gutter-md items-start">
        <div class="bg-primary-container/50 border border-outline-variant rounded-lg p-gutter-md">
          <h4 class="font-label text-label-sm text-on-primary-container flex items-center gap-1 mb-1">
            <span class="material-symbols-outlined text-[15px]" aria-hidden="true">tips_and_updates</span>Ghi chú UX — Danh sách
          </h4>
          <ul class="flex flex-col gap-1 font-body text-body-sm text-on-surface-variant list-disc pl-4">
            <li><strong>Bổ sung dải số liệu</strong> (đang chạy / sắp kết thúc / nháp / điểm đã cấp) — chủ tiệm nhìn 1 giây biết tình hình, không phải đọc từng dòng.</li>
            <li>Cột "Điều kiện → Thưởng" gộp 2 cột cũ thành 1 dòng có icon — đọc như một câu tự nhiên.</li>
            <li>Thời hạn hiển thị <strong>"còn x ngày"</strong> (màu success/warning) thay vì chỉ ngày — quyết định gia hạn nhanh hơn.</li>
            <li>Thao tác theo trạng thái: nháp = Sửa/Kích hoạt/Xoá; đang chạy = Sửa/Tạm dừng; tạm dừng = Sửa/Kích hoạt. Icon có tooltip.</li>
            <li>Bấm dòng → trang Chi tiết; icon thao tác không kích hoạt điều hướng (stopPropagation).</li>
            <li>Phân quyền: ẩn nút theo <span class="font-mono text-mono-sm">Promotions_Create/Update/Delete</span>, <span class="font-mono text-mono-sm">Loyalty_Adjust</span>.</li>
          </ul>
        </div>
        <!-- Mobile variant -->
        <div class="phone-frame bg-surface-container-lowest rounded-xl border border-outline-variant overflow-hidden w-[320px] justify-self-center lg:justify-self-end">
          <div class="bg-surface-container-lowest px-gutter-md py-gutter-sm border-b border-outline-variant flex items-center justify-between">
            <span class="font-title text-title-sm">Khuyến mãi</span>
            <span class="inline-flex items-center justify-center w-7 h-7 rounded bg-primary text-on-primary"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">add</span></span>
          </div>
          <div class="flex flex-col divide-y divide-outline-variant">
            <div class="px-gutter-md py-gutter-sm">
              <div class="flex items-center justify-between gap-gutter-sm">
                <span class="font-label text-label-sm text-on-surface">Giặt 10 lần tặng 1 lần</span>
                <span class="shrink-0 inline-flex items-center px-gutter-sm py-0.5 rounded-full bg-success-container text-on-success-container font-label text-[11px]">Đang chạy</span>
              </div>
              <div class="font-body text-body-sm text-on-surface-variant mt-1">Số lượt giặt → Miễn phí 1 lượt ≤ 6 kg · còn 28 ngày</div>
            </div>
            <div class="px-gutter-md py-gutter-sm">
              <div class="flex items-center justify-between gap-gutter-sm">
                <span class="font-label text-label-sm text-on-surface">Thứ 4 giá hời giảm 20%</span>
                <span class="shrink-0 inline-flex items-center px-gutter-sm py-0.5 rounded-full bg-warning-container text-on-warning-container font-label text-[11px]">Còn 4 ngày</span>
              </div>
              <div class="font-body text-body-sm text-on-surface-variant mt-1">Ngày trong tuần (T4) → Giảm 20%</div>
            </div>
            <div class="px-gutter-md py-gutter-sm">
              <div class="flex items-center justify-between gap-gutter-sm">
                <span class="font-label text-label-sm text-on-surface">Khách mới giảm 30.000₫</span>
                <span class="shrink-0 inline-flex items-center px-gutter-sm py-0.5 rounded-full bg-surface-container-low text-on-surface-variant border border-outline-variant font-label text-[11px]">Nháp</span>
              </div>
              <div class="font-body text-body-sm text-on-surface-variant mt-1">Khách mới → Giảm 30.000 ₫</div>
            </div>
          </div>
          <div class="px-gutter-md py-gutter-xs bg-surface font-body text-body-sm text-on-surface-variant">Thẻ bấm mở Chi tiết · thao tác nằm trong màn Chi tiết</div>
        </div>
      </div>
    </section>
    <!-- ===== MÀN 2: WIZARD — BƯỚC 2 ĐIỀU KIỆN ===== -->
    <section class="flex flex-col gap-gutter-md">
      <div class="flex items-center gap-gutter-sm">
        <span class="w-6 h-6 rounded bg-primary text-on-primary flex items-center justify-center font-label text-label-sm">2</span>
        <h2 class="font-headline text-headline-md text-on-surface">Tạo/Sửa — Wizard 5 bước (vd: bước Điều kiện)</h2>
        <span class="font-mono text-mono-sm text-on-surface-variant">/app/promotions/new · /app/promotions/:id/edit</span>
      </div>
      <div class="bg-surface-container-lowest border border-outline-variant rounded-lg frame-shadow overflow-hidden">
        <!-- Wizard header -->
        <div class="px-gutter-xl pt-gutter-lg pb-gutter-sm flex flex-wrap items-center justify-between gap-gutter-md border-b border-outline-variant">
          <div class="flex items-center gap-gutter-sm">
            <span class="material-symbols-outlined text-[18px] text-on-surface-variant" aria-hidden="true">arrow_back</span>
            <div class="flex flex-col">
              <span class="font-headline text-headline-md text-on-surface">Tạo chương trình khuyến mãi</span>
              <span class="font-body text-body-sm text-on-surface-variant">Bước 2/5 — Điều kiện</span>
            </div>
          </div>
          <div class="flex items-center gap-gutter-sm">
            <button type="button" class="px-gutter-md py-1.5 rounded border border-outline-variant bg-surface-container-lowest text-on-surface font-label text-label-sm hover:bg-surface-container-low">Huỷ</button>
            <button type="button" class="px-gutter-md py-1.5 rounded border border-outline-variant bg-surface-container-lowest text-on-surface font-label text-label-sm hover:bg-surface-container-low">← Trước</button>
            <button type="button" class="px-gutter-lg py-1.5 rounded bg-primary text-on-primary font-label text-label-lg hover:bg-on-primary-container">Tiếp →</button>
          </div>
        </div>
        <!-- Stepper -->
        <div class="px-gutter-xl py-gutter-md border-b border-outline-variant bg-surface">
          <ol class="flex items-center w-full">
            <li class="flex items-center gap-gutter-xs">
              <span class="w-6 h-6 rounded-full bg-success-container text-on-success-container flex items-center justify-center"><span class="material-symbols-outlined text-[14px]" aria-hidden="true">check</span></span>
              <span class="font-label text-label-sm text-on-surface-variant">Thông tin</span>
            </li>
            <li class="flex-1 h-px bg-outline-variant mx-gutter-sm" aria-hidden="true"></li>
            <li class="flex items-center gap-gutter-xs">
              <span class="w-6 h-6 rounded-full bg-primary text-on-primary flex items-center justify-center font-mono text-mono-sm">2</span>
              <span class="font-label text-label-sm text-on-primary-container">Điều kiện</span>
            </li>
            <li class="flex-1 h-px bg-outline-variant mx-gutter-sm" aria-hidden="true"></li>
            <li class="flex items-center gap-gutter-xs">
              <span class="w-6 h-6 rounded-full border border-outline-variant bg-surface-container-lowest text-on-surface-variant flex items-center justify-center font-mono text-mono-sm">3</span>
              <span class="font-label text-label-sm text-on-surface-variant">Phần thưởng</span>
            </li>
            <li class="flex-1 h-px bg-outline-variant mx-gutter-sm" aria-hidden="true"></li>
            <li class="flex items-center gap-gutter-xs">
              <span class="w-6 h-6 rounded-full border border-outline-variant bg-surface-container-lowest text-on-surface-variant flex items-center justify-center font-mono text-mono-sm">4</span>
              <span class="font-label text-label-sm text-on-surface-variant">Quy tắc</span>
            </li>
            <li class="flex-1 h-px bg-outline-variant mx-gutter-sm" aria-hidden="true"></li>
            <li class="flex items-center gap-gutter-xs">
              <span class="w-6 h-6 rounded-full border border-outline-variant bg-surface-container-lowest text-on-surface-variant flex items-center justify-center font-mono text-mono-sm">5</span>
              <span class="font-label text-label-sm text-on-surface-variant">Xem trước</span>
            </li>
          </ol>
        </div>
        <!-- Body: form + live preview -->
        <div class="grid grid-cols-1 lg:grid-cols-[minmax(0,1fr)_380px] divide-y lg:divide-y-0 lg:divide-x divide-outline-variant">
          <!-- Form -->
          <div class="p-gutter-xl flex flex-col gap-gutter-md">
            <h3 class="font-title text-title-sm text-on-surface">Chọn loại điều kiện</h3>
            <div class="grid grid-cols-2 md:grid-cols-3 gap-gutter-sm">
              <button type="button" class="flex flex-col items-start gap-1 p-gutter-md rounded-md border-2 border-primary bg-primary-container text-left transition-colors duration-state-change">
                <span class="material-symbols-outlined text-[20px] text-on-primary-container" aria-hidden="true">repeat</span>
                <span class="font-label text-label-sm text-on-primary-container">Số lượt giặt</span>
                <span class="font-body text-body-sm text-on-surface-variant">Hoàn thành N đơn</span>
              </button>
              <button type="button" class="flex flex-col items-start gap-1 p-gutter-md rounded-md border border-outline-variant bg-surface text-left hover:border-primary transition-colors duration-state-change">
                <span class="material-symbols-outlined text-[20px] text-on-surface-variant" aria-hidden="true">local_laundry_service</span>
                <span class="font-label text-label-sm text-on-surface">Số lần dùng dịch vụ</span>
                <span class="font-body text-body-sm text-on-surface-variant">Dùng 1 dịch vụ N lần</span>
              </button>
              <button type="button" class="flex flex-col items-start gap-1 p-gutter-md rounded-md border border-outline-variant bg-surface text-left hover:border-primary transition-colors duration-state-change">
                <span class="material-symbols-outlined text-[20px] text-on-surface-variant" aria-hidden="true">savings</span>
                <span class="font-label text-label-sm text-on-surface">Chi tiêu tích lũy</span>
                <span class="font-body text-body-sm text-on-surface-variant">Đủ X ₫ trong N ngày</span>
              </button>
              <button type="button" class="flex flex-col items-start gap-1 p-gutter-md rounded-md border border-outline-variant bg-surface text-left hover:border-primary transition-colors duration-state-change">
                <span class="material-symbols-outlined text-[20px] text-on-surface-variant" aria-hidden="true">person_add</span>
                <span class="font-label text-label-sm text-on-surface">Khách mới</span>
                <span class="font-body text-body-sm text-on-surface-variant">Đơn đầu tiên</span>
              </button>
              <button type="button" class="flex flex-col items-start gap-1 p-gutter-md rounded-md border border-outline-variant bg-surface text-left hover:border-primary transition-colors duration-state-change">
                <span class="material-symbols-outlined text-[20px] text-on-surface-variant" aria-hidden="true">receipt_long</span>
                <span class="font-label text-label-sm text-on-surface">Đơn tối thiểu</span>
                <span class="font-body text-body-sm text-on-surface-variant">Đơn từ X ₫</span>
              </button>
              <button type="button" class="flex flex-col items-start gap-1 p-gutter-md rounded-md border border-outline-variant bg-surface text-left hover:border-primary transition-colors duration-state-change">
                <span class="material-symbols-outlined text-[20px] text-on-surface-variant" aria-hidden="true">date_range</span>
                <span class="font-label text-label-sm text-on-surface">Ngày trong tuần</span>
                <span class="font-body text-body-sm text-on-surface-variant">Chọn T2…CN</span>
              </button>
              <button type="button" class="flex flex-col items-start gap-1 p-gutter-md rounded-md border border-outline-variant bg-surface text-left hover:border-primary transition-colors duration-state-change">
                <span class="material-symbols-outlined text-[20px] text-on-surface-variant" aria-hidden="true">cake</span>
                <span class="font-label text-label-sm text-on-surface">Tháng sinh nhật</span>
                <span class="font-body text-body-sm text-on-surface-variant">Theo tháng của khách</span>
              </button>
            </div>
            <!-- Selected condition detail -->
            <div class="rounded-md border border-outline-variant bg-surface p-gutter-lg flex flex-col gap-gutter-md">
              <h4 class="font-label text-label-sm text-on-surface-variant">Cấu hình "Số lượt giặt"</h4>
              <div class="grid grid-cols-1 md:grid-cols-2 gap-gutter-md">
                <label class="flex flex-col gap-1">
                  <span class="font-label text-label-sm text-on-surface">Số đơn cần hoàn thành <span class="text-error">*</span></span>
                  <input type="number" value="10" class="w-full px-gutter-md py-1.5 rounded bg-surface-container-lowest border border-outline-variant font-mono text-mono-sm text-on-surface focus:border-primary focus:outline-none">
                </label>
                <label class="flex flex-col gap-1">
                  <span class="font-label text-label-sm text-on-surface">Chỉ tính đơn có dịch vụ (tuỳ chọn)</span>
                  <select class="w-full px-gutter-md py-1.5 rounded bg-surface-container-lowest border border-outline-variant font-body text-body-sm text-on-surface focus:border-primary focus:outline-none">
                    <option>— Tất cả dịch vụ —</option>
                    <option>Giặt sấy quần áo</option>
                    <option>Giặt hấp áo vest</option>
                  </select>
                </label>
                <label class="flex flex-col gap-1 md:col-span-2">
                  <span class="font-label text-label-sm text-on-surface">Khối lượng đơn tối thiểu (kg, tuỳ chọn)</span>
                  <input type="number" placeholder="Bỏ trống nếu không giới hạn" class="w-full px-gutter-md py-1.5 rounded bg-surface-container-lowest border border-outline-variant font-mono text-mono-sm text-on-surface placeholder:text-outline focus:border-primary focus:outline-none">
                </label>
              </div>
            </div>
          </div>
          <!-- Live preview (sticky) -->
          <aside class="bg-surface p-gutter-lg flex flex-col gap-gutter-sm">
            <div class="flex items-center gap-1 font-label text-label-sm text-on-surface-variant">
              <span class="material-symbols-outlined text-[16px] text-secondary" aria-hidden="true">visibility</span>
              Xem trước — cập nhật realtime mọi bước
            </div>
            <div class="bg-surface-container-lowest border border-outline-variant rounded-md p-gutter-md font-body text-body-md text-on-surface leading-relaxed">
              Khách hoàn thành <span class="inline-flex items-center px-1.5 py-0.5 mx-0.5 rounded bg-primary-container text-on-primary-container font-mono text-mono-sm">10 đơn</span>
              sẽ được <strong>1 lượt miễn phí dịch vụ Giặt sấy quần áo</strong> (tối đa 6 kg).
              Phần thưởng có hạn dùng <span class="inline-flex items-center px-1.5 py-0.5 mx-0.5 rounded bg-primary-container text-on-primary-container font-mono text-mono-sm">60 ngày</span>.
              Sau khi nhận thưởng, tiếp tục tích lũy chu kỳ mới.
            </div>
            <div class="flex items-start gap-1 font-body text-body-sm text-on-surface-variant">
              <span class="material-symbols-outlined text-[15px] text-outline mt-0.5" aria-hidden="true">info</span>
              Câu xem trước sinh trực tiếp từ form — đọc được như lời nhân viên giải thích cho khách.
            </div>
          </aside>
        </div>
      </div>
      <div class="bg-primary-container/50 border border-outline-variant rounded-lg p-gutter-md">
        <h4 class="font-label text-label-sm text-on-primary-container flex items-center gap-1 mb-1">
          <span class="material-symbols-outlined text-[15px]" aria-hidden="true">tips_and_updates</span>Ghi chú UX — Wizard
        </h4>
        <ul class="flex flex-col gap-1 font-body text-body-sm text-on-surface-variant list-disc pl-4">
          <li><strong>Stepper hiển thị luôn</strong> (hiện chỉ có chữ "Bước x/5") — biết mình đang ở đâu, bước nào đã xong, bấm nhảy về bước trước được.</li>
          <li>Loại điều kiện / phần thưởng chọn bằng <strong>thẻ icon + mô tả</strong> thay dropdown — không cần đoán nghĩa thuật ngữ.</li>
          <li>Chỉ hiện input của loại đang chọn; các input chung (kg tối thiểu) đặt cuối bước.</li>
          <li><strong>Khung xem trước sticky cột phải, hiện từ bước 2</strong> thay vì chỉ bước 5 — sửa xong thấy ngay câu mô tả.</li>
          <li>Nút "Tiếp" tự validate bước hiện tại (tên thiếu → quay bước 1 và báo lỗi).</li>
          <li>Mobile: stepper thu thành chấm tiến độ + số bước; preview nằm cuối trang trước nút Tiếp.</li>
        </ul>
      </div>
    </section>
    <!-- ===== MÀN 3: WIZARD — BƯỚC 3 PHẦN THƯỞNG ===== -->
    <section class="flex flex-col gap-gutter-md">
      <div class="flex items-center gap-gutter-sm">
        <span class="w-6 h-6 rounded bg-primary text-on-primary flex items-center justify-center font-label text-label-sm">3</span>
        <h2 class="font-headline text-headline-md text-on-surface">Wizard — bước Phần thưởng</h2>
      </div>
      <div class="bg-surface-container-lowest border border-outline-variant rounded-lg frame-shadow p-gutter-xl flex flex-col gap-gutter-md">
        <h3 class="font-title text-title-sm text-on-surface">Chọn loại phần thưởng</h3>
        <div class="grid grid-cols-2 md:grid-cols-5 gap-gutter-sm">
          <button type="button" class="flex flex-col items-start gap-1 p-gutter-md rounded-md border border-outline-variant bg-surface text-left hover:border-primary transition-colors duration-state-change">
            <span class="material-symbols-outlined text-[20px] text-on-surface-variant" aria-hidden="true">percent</span>
            <span class="font-label text-label-sm text-on-surface">Giảm %</span>
            <span class="font-body text-body-sm text-on-surface-variant">Có trần tối đa</span>
          </button>
          <button type="button" class="flex flex-col items-start gap-1 p-gutter-md rounded-md border border-outline-variant bg-surface text-left hover:border-primary transition-colors duration-state-change">
            <span class="material-symbols-outlined text-[20px] text-on-surface-variant" aria-hidden="true">payments</span>
            <span class="font-label text-label-sm text-on-surface">Giảm tiền</span>
            <span class="font-body text-body-sm text-on-surface-variant">Số ₫ cố định</span>
          </button>
          <button type="button" class="flex flex-col items-start gap-1 p-gutter-md rounded-md border-2 border-primary bg-primary-container text-left transition-colors duration-state-change">
            <span class="material-symbols-outlined text-[20px] text-on-primary-container" aria-hidden="true">local_laundry_service</span>
            <span class="font-label text-label-sm text-on-primary-container">Miễn phí dịch vụ</span>
            <span class="font-body text-body-sm text-on-surface-variant">1 lượt, giới hạn kg</span>
          </button>
          <button type="button" class="flex flex-col items-start gap-1 p-gutter-md rounded-md border border-outline-variant bg-surface text-left hover:border-primary transition-colors duration-state-change">
            <span class="material-symbols-outlined text-[20px] text-tertiary" aria-hidden="true">stars</span>
            <span class="font-label text-label-sm text-on-surface">Tặng điểm</span>
            <span class="font-body text-body-sm text-on-surface-variant">Điểm đổi được quà</span>
          </button>
          <button type="button" class="flex flex-col items-start gap-1 p-gutter-md rounded-md border border-outline-variant bg-surface text-left hover:border-primary transition-colors duration-state-change">
            <span class="material-symbols-outlined text-[20px] text-on-surface-variant" aria-hidden="true">redeem</span>
            <span class="font-label text-label-sm text-on-surface">Voucher</span>
            <span class="font-body text-body-sm text-on-surface-variant">Dùng cho đơn sau</span>
          </button>
        </div>
        <div class="rounded-md border border-outline-variant bg-surface p-gutter-lg grid grid-cols-1 md:grid-cols-3 gap-gutter-md">
          <label class="flex flex-col gap-1 md:col-span-1">
            <span class="font-label text-label-sm text-on-surface">Dịch vụ được miễn phí <span class="text-error">*</span></span>
            <select class="w-full px-gutter-md py-1.5 rounded bg-surface-container-lowest border border-outline-variant font-body text-body-sm text-on-surface focus:border-primary focus:outline-none">
              <option>Giặt sấy quần áo</option>
              <option>Giặt hấp áo vest</option>
            </select>
          </label>
          <label class="flex flex-col gap-1">
            <span class="font-label text-label-sm text-on-surface">Giới hạn khối lượng (kg)</span>
            <input type="number" value="6" class="w-full px-gutter-md py-1.5 rounded bg-surface-container-lowest border border-outline-variant font-mono text-mono-sm text-on-surface focus:border-primary focus:outline-none">
            <span class="font-body text-body-sm text-on-surface-variant">Phần vượt quá tính theo giá hiện hành</span>
          </label>
          <label class="flex flex-col gap-1">
            <span class="font-label text-label-sm text-on-surface">Hạn dùng phần thưởng (ngày)</span>
            <input type="number" value="60" class="w-full px-gutter-md py-1.5 rounded bg-surface-container-lowest border border-outline-variant font-mono text-mono-sm text-on-surface focus:border-primary focus:outline-none">
            <label class="inline-flex items-center gap-gutter-xs font-body text-body-sm text-on-surface mt-auto">
              <input type="checkbox" checked class="rounded border-outline"> Lặp lại chu kỳ sau khi nhận thưởng
            </label>
          </label>
        </div>
      </div>
    </section>
    <!-- ===== MÀN 4: WIZARD — BƯỚC 5 XEM TRƯỚC ===== -->
    <section class="flex flex-col gap-gutter-md">
      <div class="flex items-center gap-gutter-sm">
        <span class="w-6 h-6 rounded bg-primary text-on-primary flex items-center justify-center font-label text-label-sm">4</span>
        <h2 class="font-headline text-headline-md text-on-surface">Wizard — bước Xem trước &amp; lưu</h2>
      </div>
      <div class="bg-surface-container-lowest border border-outline-variant rounded-lg frame-shadow p-gutter-xl flex flex-col gap-gutter-md">
        <div class="flex items-center gap-gutter-sm">
          <span class="material-symbols-outlined text-[18px] text-secondary" aria-hidden="true">fact_check</span>
          <h3 class="font-title text-title-sm text-on-surface">Kiểm tra lại trước khi chạy</h3>
        </div>
        <div class="rounded-lg border border-outline-variant overflow-hidden">
          <div class="bg-primary-container/60 px-gutter-lg py-gutter-md border-b border-outline-variant">
            <div class="font-headline text-headline-md text-on-surface">Giặt 10 lần tặng 1 lần</div>
            <div class="flex flex-wrap gap-gutter-xs mt-1.5">
              <span class="inline-flex items-center gap-1 px-2 py-0.5 rounded-full bg-surface-container-lowest border border-outline-variant font-label text-label-sm text-on-surface-variant"><span class="material-symbols-outlined text-[13px]" aria-hidden="true">repeat</span>10 đơn → miễn phí 1 lượt</span>
              <span class="inline-flex items-center gap-1 px-2 py-0.5 rounded-full bg-surface-container-lowest border border-outline-variant font-label text-label-sm text-on-surface-variant"><span class="material-symbols-outlined text-[13px]" aria-hidden="true">event_available</span>01/12 → 31/12</span>
              <span class="inline-flex items-center gap-1 px-2 py-0.5 rounded-full bg-surface-container-lowest border border-outline-variant font-label text-label-sm text-on-surface-variant"><span class="material-symbols-outlined text-[13px]" aria-hidden="true">bolt</span>Tự áp dụng</span>
              <span class="inline-flex items-center gap-1 px-2 py-0.5 rounded-full bg-surface-container-lowest border border-outline-variant font-label text-label-sm text-on-surface-variant"><span class="material-symbols-outlined text-[13px]" aria-hidden="true">block</span>Không cộng dồn</span>
            </div>
          </div>
          <div class="grid grid-cols-1 md:grid-cols-3 divide-y md:divide-y-0 md:divide-x divide-outline-variant font-body text-body-sm">
            <div class="p-gutter-lg flex flex-col gap-1">
              <span class="font-label text-label-sm text-success">Điều kiện</span>
              <span class="text-on-surface">Khách hoàn thành 10 đơn (tất cả dịch vụ)</span>
              <span class="text-on-surface-variant">Khách mới · không giới hạn kg</span>
            </div>
            <div class="p-gutter-lg flex flex-col gap-1">
              <span class="font-label text-label-sm text-tertiary">Phần thưởng</span>
              <span class="text-on-surface">1 lượt miễn phí Giặt sấy quần áo ≤ 6 kg</span>
              <span class="text-on-surface-variant">Hạn dùng 60 ngày · lặp lại chu kỳ</span>
            </div>
            <div class="p-gutter-lg flex flex-col gap-1">
              <span class="font-label text-label-sm text-secondary">Quy tắc</span>
              <span class="text-on-surface">Tự áp dụng · không cộng dồn</span>
              <span class="text-on-surface-variant">Không giới hạn số lần nhận / khách</span>
            </div>
          </div>
        </div>
        <div class="flex flex-wrap items-center gap-gutter-sm">
          <button type="button" class="px-gutter-lg py-1.5 rounded border border-outline-variant bg-surface-container-lowest text-on-surface font-label text-label-lg hover:bg-surface-container-low">Lưu nháp</button>
          <button type="button" class="px-gutter-lg py-1.5 rounded bg-primary text-on-primary font-label text-label-lg hover:bg-on-primary-container">
            <span class="inline-flex items-center gap-1"><span class="material-symbols-outlined text-[16px]" aria-hidden="true">play_arrow</span>Kích hoạt ngay</span>
          </button>
          <span class="font-body text-body-sm text-on-surface-variant">Kích hoạt thất bại nếu cấu hình thiếu — hệ thống báo lỗi cụ thể.</span>
        </div>
      </div>
    </section>
    <!-- ===== MÀN 5: CHI TIẾT ===== -->
    <section class="flex flex-col gap-gutter-md">
      <div class="flex items-center gap-gutter-sm">
        <span class="w-6 h-6 rounded bg-primary text-on-primary flex items-center justify-center font-label text-label-sm">5</span>
        <h2 class="font-headline text-headline-md text-on-surface">Chi tiết chương trình</h2>
        <span class="font-mono text-mono-sm text-on-surface-variant">/app/promotions/:id</span>
      </div>
      <div class="bg-surface-container-lowest border border-outline-variant rounded-lg frame-shadow overflow-hidden">
        <div class="px-gutter-xl pt-gutter-lg pb-gutter-md border-b border-outline-variant flex flex-wrap items-start justify-between gap-gutter-md">
          <div>
            <div class="flex items-center gap-gutter-sm">
              <h3 class="font-headline text-headline-lg text-on-surface">Giặt 10 lần tặng 1 lần</h3>
              <span class="inline-flex items-center gap-gutter-xs px-gutter-sm py-0.5 rounded-full bg-success-container text-on-success-container font-label text-label-sm">
                <span class="w-1.5 h-1.5 rounded-full bg-success" aria-hidden="true"></span>Đang chạy
              </span>
            </div>
            <p class="font-body text-body-sm text-on-surface-variant mt-1">Khách mới hoàn thành 10 đơn → nhận 1 lượt giặt miễn phí (≤ 6 kg)</p>
          </div>
          <div class="flex items-center gap-gutter-sm">
            <button type="button" class="px-gutter-md py-1.5 rounded border border-outline-variant bg-surface-container-lowest text-on-surface font-label text-label-sm hover:bg-surface-container-low">← Danh sách</button>
            <button type="button" class="px-gutter-md py-1.5 rounded border border-outline-variant bg-surface-container-lowest text-on-surface font-label text-label-sm hover:bg-surface-container-low">Sửa</button>
            <button type="button" class="inline-flex items-center gap-1 px-gutter-md py-1.5 rounded bg-warning-container text-on-warning-container font-label text-label-sm hover:brightness-95">
              <span class="material-symbols-outlined text-[16px]" aria-hidden="true">pause_circle</span>Tạm dừng
            </button>
          </div>
        </div>
        <div class="grid grid-cols-1 md:grid-cols-3 divide-y md:divide-y-0 md:divide-x divide-outline-variant">
          <div class="p-gutter-lg flex flex-col gap-1.5 font-body text-body-sm">
            <span class="font-label text-label-sm text-on-surface-variant flex items-center gap-1"><span class="material-symbols-outlined text-[15px] text-success" aria-hidden="true">repeat</span>Điều kiện</span>
            <div class="flex justify-between"><span class="text-on-surface-variant">Loại</span><span class="text-on-surface font-medium">Số lượt giặt</span></div>
            <div class="flex justify-between"><span class="text-on-surface-variant">Số lượt</span><span class="text-on-surface font-medium">10</span></div>
            <div class="flex justify-between"><span class="text-on-surface-variant">Dịch vụ điều kiện</span><span class="text-on-surface font-medium">Tất cả</span></div>
            <div class="flex justify-between"><span class="text-on-surface-variant">Khách mới</span><span class="text-on-surface font-medium">Có</span></div>
          </div>
          <div class="p-gutter-lg flex flex-col gap-1.5 font-body text-body-sm">
            <span class="font-label text-label-sm text-on-surface-variant flex items-center gap-1"><span class="material-symbols-outlined text-[15px] text-tertiary" aria-hidden="true">card_giftcard</span>Phần thưởng</span>
            <div class="flex justify-between"><span class="text-on-surface-variant">Loại</span><span class="text-on-surface font-medium">Miễn phí dịch vụ</span></div>
            <div class="flex justify-between"><span class="text-on-surface-variant">Giá trị</span><span class="text-on-surface font-medium">Giặt sấy ≤ 6 kg</span></div>
            <div class="flex justify-between"><span class="text-on-surface-variant">Hạn dùng</span><span class="text-on-surface font-medium">60 ngày</span></div>
            <div class="flex justify-between"><span class="text-on-surface-variant">Lặp lại chu kỳ</span><span class="text-on-surface font-medium">Có</span></div>
          </div>
          <div class="p-gutter-lg flex flex-col gap-1.5 font-body text-body-sm">
            <span class="font-label text-label-sm text-on-surface-variant flex items-center gap-1"><span class="material-symbols-outlined text-[15px] text-secondary" aria-hidden="true">rule</span>Quy tắc &amp; thời hạn</span>
            <div class="flex justify-between"><span class="text-on-surface-variant">Bắt đầu</span><span class="text-on-surface font-medium">01/12/2026</span></div>
            <div class="flex justify-between"><span class="text-on-surface-variant">Kết thúc</span><span class="text-on-surface font-medium">31/12/2026</span></div>
            <div class="flex justify-between"><span class="text-on-surface-variant">Tự áp dụng</span><span class="text-on-surface font-medium">Có</span></div>
            <div class="flex justify-between"><span class="text-on-surface-variant">Cộng dồn</span><span class="text-on-surface font-medium">Không</span></div>
          </div>
        </div>
        <div class="px-gutter-xl py-gutter-sm bg-surface border-t border-outline-variant flex items-center gap-1 font-body text-body-sm text-on-surface-variant">
          <span class="material-symbols-outlined text-[15px] text-outline" aria-hidden="true">info</span>
          Tạm dừng: không cấp thưởng mới — phần thưởng đã cấp vẫn dùng theo hạn còn lại.
        </div>
      </div>
    </section>
    <!-- ===== MODAL: TÍCH ĐIỂM ===== -->
    <section class="flex flex-col gap-gutter-md">
      <div class="flex items-center gap-gutter-sm">
        <span class="w-6 h-6 rounded bg-tertiary text-on-tertiary flex items-center justify-center font-label text-label-sm">6</span>
        <h2 class="font-headline text-headline-md text-on-surface">Modal — Chương trình tích điểm</h2>
        <span class="font-mono text-mono-sm text-on-surface-variant">nút "Tích điểm" ở Danh sách</span>
      </div>
      <div class="relative bg-surface-container rounded-lg p-gutter-xl overflow-hidden">
        <div class="absolute inset-0 bg-on-surface/20" aria-hidden="true"></div>
        <div class="relative max-w-[480px] mx-auto bg-surface-container-lowest rounded-lg frame-shadow border border-outline-variant overflow-hidden">
          <div class="px-gutter-lg pt-gutter-md pb-gutter-sm border-b border-outline-variant flex items-center justify-between">
            <h3 class="font-headline text-headline-md text-on-surface">Chương trình tích điểm</h3>
            <span class="material-symbols-outlined text-[18px] text-on-surface-variant" aria-hidden="true">close</span>
          </div>
          <div class="p-gutter-lg flex flex-col gap-gutter-md">
            <label class="flex flex-col gap-1">
              <span class="font-label text-label-sm text-on-surface">Tên chương trình <span class="text-error">*</span></span>
              <input type="text" value="Tích điểm khách hàng" class="w-full px-gutter-md py-1.5 rounded bg-surface border border-outline-variant font-body text-body-sm text-on-surface focus:border-primary focus:outline-none">
            </label>
            <div class="flex items-center justify-between">
              <span class="font-label text-label-sm text-on-surface">Kích hoạt tích điểm</span>
              <span class="inline-flex items-center w-9 h-5 rounded-full bg-success px-0.5"><span class="w-4 h-4 rounded-full bg-white ml-auto shadow" aria-hidden="true"></span></span>
            </div>
            <div class="grid grid-cols-2 gap-gutter-md">
              <label class="flex flex-col gap-1">
                <span class="font-label text-label-sm text-on-surface">Tiền thực thu / 1 điểm <span class="text-error">*</span></span>
                <input type="number" value="10000" class="w-full px-gutter-md py-1.5 rounded bg-surface border border-outline-variant font-mono text-mono-sm text-on-surface focus:border-primary focus:outline-none">
              </label>
              <label class="flex flex-col gap-1">
                <span class="font-label text-label-sm text-on-surface">Giá trị 1 điểm (₫) <span class="text-error">*</span></span>
                <input type="number" value="1000" class="w-full px-gutter-md py-1.5 rounded bg-surface border border-outline-variant font-mono text-mono-sm text-on-surface focus:border-primary focus:outline-none">
              </label>
            </div>
            <div class="flex flex-col gap-1">
              <span class="font-label text-label-sm text-on-surface">Thời điểm cộng điểm</span>
              <div class="inline-flex items-center gap-gutter-xs p-1 rounded-md bg-surface-container-low border border-outline-variant w-fit">
                <button type="button" class="px-gutter-md py-1 rounded bg-surface-container-lowest text-on-surface font-label text-label-sm shadow-sm">Khi giao đơn</button>
                <button type="button" class="px-gutter-md py-1 rounded text-on-surface-variant hover:text-on-surface font-label text-label-sm">Khi thanh toán đủ</button>
              </div>
            </div>
            <p class="font-body text-body-sm text-on-surface-variant">
              10.000 ₫ = 1 điểm · 1 điểm = 1.000 ₫ khi đổi. Điểm tính trên giá trị đơn sau giảm giá.
              Tắt kích hoạt để ngưng tích lũy mới — lịch sử giữ nguyên.
            </p>
          </div>
          <div class="px-gutter-lg py-gutter-md border-t border-outline-variant bg-surface flex justify-end gap-gutter-sm">
            <button type="button" class="px-gutter-md py-1.5 rounded font-label text-label-sm text-on-surface-variant hover:bg-surface-container-low">Đóng</button>
            <button type="button" class="px-gutter-lg py-1.5 rounded bg-primary text-on-primary font-label text-label-lg hover:bg-on-primary-container">Lưu</button>
          </div>
        </div>
      </div>
      <div class="bg-primary-container/50 border border-outline-variant rounded-lg p-gutter-md">
        <h4 class="font-label text-label-sm text-on-primary-container flex items-center gap-1 mb-1">
          <span class="material-symbols-outlined text-[15px]" aria-hidden="true">tips_and_updates</span>Ghi chú UX — Tích điểm
        </h4>
        <ul class="flex flex-col gap-1 font-body text-body-sm text-on-surface-variant list-disc pl-4">
          <li>Thêm <strong>câu ví dụ quy đổi</strong> (10.000₫ = 1 điểm, 1 điểm = 1.000₫) ngay trong modal — chủ tiệm hiểu ngay tác động.</li>
          <li>"Thời điểm cộng điểm" là segmented control thay 2 nút rời — rõ là một lựa chọn duy nhất.</li>
          <li>Cảnh báo nhẹ khi tắt kích hoạt nhưng số dư điểm khách &gt; 0 (nói rõ điểm cũ vẫn đổi được).</li>
        </ul>
      </div>
    </section>
  </main>
</body></html>
 thiếu kế UX UI cho chuẩn