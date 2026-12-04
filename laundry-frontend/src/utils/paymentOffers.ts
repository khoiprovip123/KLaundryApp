import type { ApplicableOfferDto } from '../api/orders';

/** Khóa chọn ưu đãi: reward và promotion có thể trùng Guid. */
export const offerKey = (offer: ApplicableOfferDto) => `${offer.kind}:${offer.id}`;

/**
 * Số phải trả sau khi trừ ưu đãi đã chọn.
 * Mô phỏng đúng thứ tự server áp dụng: voucher trước, promotion sau; mỗi ưu đãi
 * chỉ giảm tối đa bằng phần còn phải trả tại thời điểm đó.
 */
export const computePayable = (remaining: number, selected: ApplicableOfferDto[]): number => {
	let left = remaining;
	const ordered = [
		...selected.filter((o) => o.kind === 'reward'),
		...selected.filter((o) => o.kind === 'promotion'),
	];
	for (const offer of ordered) {
		left -= Math.min(offer.discountAmount, left);
	}
	return Math.max(0, left);
};
