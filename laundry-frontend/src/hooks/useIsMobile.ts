import { useBreakpointValue } from '@chakra-ui/react';

/**
 * true trên viewport < md (768px) — dùng để render layout mobile riêng
 * thay vì chỉ thu nhỏ layout desktop. false trên desktop/tablet ngang.
 */
const useIsMobile = () => useBreakpointValue({ base: true, md: false }) ?? false;

export default useIsMobile;
