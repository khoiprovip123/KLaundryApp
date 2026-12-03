import React, { useEffect, useState } from 'react';
import { Button, FormControl, FormLabel, Input, Modal, ModalBody, ModalCloseButton, ModalContent, ModalFooter, ModalHeader, ModalOverlay, NumberIncrementStepper,
	NumberDecrementStepper, NumberInput, NumberInputField, NumberInputStepper, Switch, Text, VStack } from '@chakra-ui/react';
import { getLoyaltyProgram, updateLoyaltyProgram } from '../../api/loyalty';
import { useToast } from '../../hooks/useToast';

/** Cấu hình chương trình tích điểm của cửa hàng (một chương trình active). */
const LoyaltyProgramModal: React.FC<{ isOpen: boolean; onClose: () => void }> = ({ isOpen, onClose }) => {
	const toast = useToast();
	const [name, setName] = useState('Tích điểm khách hàng');
	const [active, setActive] = useState(true);
	const [pointsPerUnit, setPointsPerUnit] = useState(10000);
	const [pointValue, setPointValue] = useState(1000);
	const [awardOn, setAwardOn] = useState('delivered');
	const [saving, setSaving] = useState(false);

	useEffect(() => {
		if (isOpen) {
			void getLoyaltyProgram().then((p) => {
				if (p) {
					setName(p.name);
					setActive(p.active);
					setPointsPerUnit(p.pointsPerUnit);
					setPointValue(p.pointValue);
					setAwardOn(p.awardOn);
				}
			});
		}
	}, [isOpen]);

	const submit = async () => {
		setSaving(true);
		try {
			await updateLoyaltyProgram({ name, active, pointsPerUnit, pointValue, awardOn });
			toast({ status: 'success', title: 'Đã lưu cấu hình tích điểm' });
			onClose();
		} catch {
			// handled
		} finally {
			setSaving(false);
		}
	};

	return (
		<Modal isOpen={isOpen} onClose={onClose} size="md">
			<ModalOverlay />
			<ModalContent>
				<ModalHeader>Chương trình tích điểm</ModalHeader>
				<ModalCloseButton />
				<ModalBody>
					<VStack spacing={4} align="stretch">
						<FormControl isRequired>
							<FormLabel>Tên chương trình</FormLabel>
							<Input value={name} onChange={(e) => setName(e.target.value)} />
						</FormControl>
						<FormControl display="flex" alignItems="center" justifyContent="space-between">
							<FormLabel mb={0}>Kích hoạt tích điểm</FormLabel>
							<Switch isChecked={active} onChange={(e) => setActive(e.target.checked)} />
						</FormControl>
						<FormControl isRequired>
							<FormLabel>Số tiền thực thu để được 1 điểm (VND)</FormLabel>
							<NumberInput value={pointsPerUnit} min={1} onChange={(_, v) => setPointsPerUnit(v || 1)}>
								<NumberInputField />
								<NumberInputStepper>
									<NumberIncrementStepper />
										<NumberDecrementStepper />
								</NumberInputStepper>
							</NumberInput>
						</FormControl>
						<FormControl isRequired>
							<FormLabel>Giá trị 1 điểm khi đổi thưởng (VND)</FormLabel>
							<NumberInput value={pointValue} min={1} onChange={(_, v) => setPointValue(v || 1)}>
								<NumberInputField />
								<NumberIncrementStepper />
										<NumberDecrementStepper />
							</NumberInput>
						</FormControl>
						<FormControl>
							<FormLabel>Thời điểm cộng điểm</FormLabel>
							<Button size="sm" variant={awardOn === 'delivered' ? 'solid' : 'outline'} colorScheme={awardOn === 'delivered' ? 'blue' : 'gray'} mr={2} onClick={() => setAwardOn('delivered')}>
								Khi giao đơn
							</Button>
							<Button size="sm" variant={awardOn === 'paid_full' ? 'solid' : 'outline'} colorScheme={awardOn === 'paid_full' ? 'blue' : 'gray'} onClick={() => setAwardOn('paid_full')}>
								Khi thanh toán đủ
							</Button>
						</FormControl>
						<Text fontSize="xs" color="gray.500">
							Mỗi đơn hoàn thành = 1 lượt giặt. Điểm tính trên giá trị đơn sau giảm giá. Tắt kích hoạt để ngưng tích lũy mới (lịch sử giữ nguyên).
						</Text>
					</VStack>
				</ModalBody>
				<ModalFooter>
					<Button variant="ghost" mr={3} onClick={onClose}>
						Đóng
					</Button>
					<Button colorScheme="blue" onClick={submit} isLoading={saving}>
						Lưu
					</Button>
				</ModalFooter>
			</ModalContent>
		</Modal>
	);
};

export default LoyaltyProgramModal;
