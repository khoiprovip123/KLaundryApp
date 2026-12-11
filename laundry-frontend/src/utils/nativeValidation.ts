// Chặn bubble validation native của browser ("Please fill out this field")
// và thay bằng dòng chữ đỏ 12px dưới field. Áp dụng toàn project qua 1 listener.
const MSG_CLS = 'kv-invalid-msg';

function messageFor(el: HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement): string {
	const v = el.validity;
	if (v.valueMissing) return 'Vui lòng nhập thông tin này';
	if (v.typeMismatch) return el.type === 'email' ? 'Email không hợp lệ' : 'Định dạng không hợp lệ';
	if (v.patternMismatch) return 'Định dạng không hợp lệ';
	const inp = el as HTMLInputElement;
	if (v.tooShort) return `Tối thiểu ${inp.minLength} ký tự`;
	if (v.tooLong) return `Tối đa ${inp.maxLength} ký tự`;
	if (v.rangeUnderflow) return `Giá trị tối thiểu là ${inp.min}`;
	if (v.rangeOverflow) return `Giá trị tối đa là ${inp.max}`;
	if (v.stepMismatch) return 'Giá trị không hợp lệ';
	return 'Dữ liệu không hợp lệ';
}

function controlOf(el: Element): HTMLElement {
	// InputGroup / Select wrapper / NumberInput bọc control trong 1 div -> chèn sau div đó
	const wrap = el.closest('.chakra-input__group, .chakra-select__wrapper, .chakra-number-input');
	return (wrap as HTMLElement) ?? (el as HTMLElement);
}

const messages = new WeakMap<Element, HTMLElement>();

function clearFor(el: Element) {
	const msg = messages.get(el);
	if (msg) {
		msg.remove();
		el.removeAttribute('aria-invalid');
		el.classList.remove('kv-invalid-field');
		messages.delete(el);
	}
}

function showFor(el: HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement) {
	clearFor(el);
	const msg = document.createElement('div');
	msg.className = MSG_CLS;
	msg.textContent = messageFor(el);
	controlOf(el).after(msg);
	el.setAttribute('aria-invalid', 'true');
	el.classList.add('kv-invalid-field');
	messages.set(el, msg);
}

export function installNativeValidationMessages() {
	// capture: sự kiện invalid không bubble
	document.addEventListener('invalid', (e) => {
		const el = e.target as HTMLInputElement;
		e.preventDefault();
		showFor(el);
		if (document.activeElement === document.body) el.focus();
	}, true);

	const clear = (e: Event) => {
		if (e.target instanceof Element) clearFor(e.target);
	};
	document.addEventListener('input', clear, true);
	document.addEventListener('change', clear, true);
}
