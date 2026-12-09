import React, { useState } from 'react';
import {
	Box,
	Button,
	Flex,
	Icon,
	Image,
	Modal,
	ModalBody,
	ModalCloseButton,
	ModalContent,
	ModalFooter,
	ModalHeader,
	ModalOverlay,
	SimpleGrid,
	Text,
} from '@chakra-ui/react';
import { FiImage } from 'react-icons/fi';
// @ts-ignore
import { FaTshirt } from 'react-icons/fa';
import { SERVICE_IMAGES, getServiceImageSrc } from '../constants/serviceImages';

type Props = {
	value: string | null;
	onChange: (name: string | null) => void;
};

/** Icon tròn ở header modal: bấm vào để mở modal chọn ảnh preset của app. */
const ServiceImagePicker: React.FC<Props> = ({ value, onChange }) => {
	const [isOpen, setIsOpen] = useState(false);
	const src = getServiceImageSrc(value);

	return (
		<>
			<Flex
				as="button"
				type="button"
				onClick={() => setIsOpen(true)}
				title="Chọn ảnh dịch vụ"
				aria-label="Chọn ảnh dịch vụ"
				w={12}
				h={12}
				borderRadius="xl"
				bg="blue.50"
				align="center"
				justify="center"
				flexShrink={0}
				overflow="hidden"
				cursor="pointer"
				borderWidth="1px"
				borderColor="transparent"
				_hover={{ borderColor: 'blue.400' }}
				_focus={{ boxShadow: 'none', outline: 'none' }}
			>
				{src ? (
					<Image src={src} alt="Ảnh dịch vụ" w="100%" h="100%" objectFit="cover" />
				) : (
					<Icon as={FaTshirt} color="blue.500" boxSize={6} />
				)}
			</Flex>

			<Modal isOpen={isOpen} onClose={() => setIsOpen(false)} size="md" isCentered>
				<ModalOverlay />
				<ModalContent>
					<ModalHeader>Chọn ảnh dịch vụ</ModalHeader>
					<ModalCloseButton />
					<ModalBody>
						<SimpleGrid columns={3} spacing={3}>
							{SERVICE_IMAGES.map((img) => {
								const selected = img.name === value;
								return (
									<Box
										as="button"
										type="button"
										key={img.name}
										onClick={() => {
											onChange(img.name);
											setIsOpen(false);
										}}
										borderWidth={selected ? '2px' : '1px'}
										borderColor={selected ? 'blue.500' : 'gray.200'}
										borderRadius="md"
										overflow="hidden"
										cursor="pointer"
										_focus={{ boxShadow: 'none', outline: 'none' }}
										title={img.label}
									>
										<Image src={img.src} alt={img.label} w="100%" aspectRatio={1} objectFit="cover" />
										<Text fontSize="xs" fontWeight={600} py={1.5} color="gray.700">
											{img.label}
										</Text>
									</Box>
								);
							})}
						</SimpleGrid>
					</ModalBody>
					<ModalFooter gap={3}>
						<Button
							variant="ghost"
							leftIcon={<FiImage />}
							onClick={() => {
								onChange(null);
								setIsOpen(false);
							}}
						>
							Không dùng ảnh
						</Button>
						<Button variant="outline" onClick={() => setIsOpen(false)}>
							Hủy
						</Button>
					</ModalFooter>
				</ModalContent>
			</Modal>
		</>
	);
};

export default ServiceImagePicker;
