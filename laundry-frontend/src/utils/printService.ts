/**
 * PrintService dùng chung — in HTML đã render ở backend.
 * Tạo iframe ẩn, chờ nội dung sẵn sàng rồi gọi window.print(), cleanup sau khi in.
 * Frontend KHÔNG tự render template / xử lý Scriban.
 */
export function printHtml(html: string): Promise<void> {
	return new Promise((resolve, reject) => {
		const iframe = document.createElement('iframe');
		iframe.setAttribute('aria-hidden', 'true');
		iframe.style.position = 'fixed';
		iframe.style.right = '0';
		iframe.style.bottom = '0';
		iframe.style.width = '0';
		iframe.style.height = '0';
		iframe.style.border = '0';
		document.body.appendChild(iframe);

		let cleaned = false;
		const cleanup = () => {
			if (cleaned) return;
			cleaned = true;
			// Đợi print dialog đóng hẳn rồi mới remove (Safari/Firefox cần).
			window.setTimeout(() => iframe.remove(), 1000);
		};

		const frameWindow = iframe.contentWindow;
		const frameDocument = frameWindow?.document;
		if (!frameWindow || !frameDocument) {
			iframe.remove();
			reject(new Error('Không tạo được khung in.'));
			return;
		}

		frameWindow.addEventListener('afterprint', cleanup, { once: true });

		// document.write đồng bộ → cả onload lẫn check readyState đều hẹn giờ được;
		// guard để print() chỉ chạy đúng 1 lần (trước đây dialog mở 2 lần).
		let started = false;
		const startPrint = () => {
			if (started) return;
			started = true;
			try {
				frameWindow.focus();
				frameWindow.print();
				resolve();
			} catch (err) {
				reject(err);
			} finally {
				cleanup();
			}
		};

		iframe.onload = () => window.setTimeout(startPrint, 250);
		frameDocument.open();
		frameDocument.write(html);
		frameDocument.close();

		// Trường hợp trình duyệt không bắn onload (document.write đồng bộ).
		if (frameDocument.readyState === 'complete') {
			window.setTimeout(startPrint, 250);
		}
	});
}
