import giacchangoi from '../assets/images/image-service/giacchangoi.png';
import giacquanao from '../assets/images/image-service/giacquanao.png';
import giairemcua from '../assets/images/image-service/giairemcua.png';
import giatgiay from '../assets/images/image-service/giatgiay.png';
import giattuixachbaki from '../assets/images/image-service/giattuixachbaki.png';

/** Ảnh preset đi kèm app. BE lưu `ImageName` = name, FE tự resolve ra src. */
export const SERVICE_IMAGES = [
	{ name: 'giacchangoi', label: 'Chăn gối', src: giacchangoi },
	{ name: 'giacquanao', label: 'Quần áo', src: giacquanao },
	{ name: 'giairemcua', label: 'Rèm cửa', src: giairemcua },
	{ name: 'giatgiay', label: 'Giày dép', src: giatgiay },
	{ name: 'giattuixachbaki', label: 'Túi xách, ba lô', src: giattuixachbaki },
];

export const getServiceImageSrc = (name?: string | null) =>
	SERVICE_IMAGES.find((img) => img.name === name)?.src;
