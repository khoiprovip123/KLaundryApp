import {
    AlertDialog,
    AlertDialogBody,
    AlertDialogContent,
    AlertDialogFooter,
    AlertDialogHeader,
    AlertDialogOverlay,
    Badge,
    Box,
    Button,
    ButtonGroup,
    Flex,
    IconButton,
    Select,
    Text,
    useToast,
} from "@chakra-ui/react";
import React, { useEffect, useMemo, useState } from "react";
import { FiChevronLeft, FiChevronRight, FiPlus } from 'react-icons/fi';
import { useNavigate } from "react-router-dom";
import type { CompanyDto } from "../../api/companies";
import { deleteCompany, getCompanies } from "../../api/companies";
import CompanyEditModal from "../../components/CompanyEditModal";
import { ProtectedButton } from "../../components/ProtectedButton";
import DataTable from "../../components/ui/DataTable";
import EmptyState from "../../components/ui/EmptyState";
import PageHeader from "../../components/ui/PageHeader";
import { Permissions } from "../../constants/permissions";
import { useAuth } from "../../hooks/useAuth";

const CompaniesList: React.FC = () => {
  const [items, setItems] = useState<CompanyDto[]>([]);
  const [totalItems, setTotalItems] = useState(0);
  const [offset, setOffset] = useState(0);
  const [pageSize, setPageSize] = useState(10);
  const [loading, setLoading] = useState(false);
  const [deletingId, setDeletingId] = useState<string | null>(null);
  const [editingId, setEditingId] = useState<string | null>(null);
  const toast = useToast();
  const navigate = useNavigate();
  const { hasPermission } = useAuth();

  const load = async () => {
    setLoading(true);
    try {
      const res = await getCompanies({ limit: pageSize, offset });
      setItems(res.items || []);
      setTotalItems(res.totalItems || 0);
    } catch (err: any) {
      // Toast error đã được xử lý tự động bởi http wrapper
      setItems([]);
      setTotalItems(0);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void load();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [offset, pageSize]);

  // Tính toán phân trang
  const currentPage = Math.floor(offset / pageSize) + 1;
  const totalPages = Math.ceil(totalItems / pageSize);
  const canPrev = offset > 0;
  const canNext = useMemo(
    () => offset + pageSize < totalItems,
    [offset, pageSize, totalItems]
  );

  // Tạo danh sách số trang để hiển thị
  const getPageNumbers = () => {
    const pages: (number | string)[] = [];
    const maxVisible = 5; // Số trang tối đa hiển thị
    
    if (totalPages <= maxVisible) {
      // Nếu tổng số trang <= maxVisible, hiển thị tất cả
      for (let i = 1; i <= totalPages; i++) {
        pages.push(i);
      }
    } else {
      // Logic hiển thị trang với ellipsis
      if (currentPage <= 3) {
        // Trang đầu
        for (let i = 1; i <= 4; i++) pages.push(i);
        pages.push('...');
        pages.push(totalPages);
      } else if (currentPage >= totalPages - 2) {
        // Trang cuối
        pages.push(1);
        pages.push('...');
        for (let i = totalPages - 3; i <= totalPages; i++) pages.push(i);
      } else {
        // Trang giữa
        pages.push(1);
        pages.push('...');
        for (let i = currentPage - 1; i <= currentPage + 1; i++) pages.push(i);
        pages.push('...');
        pages.push(totalPages);
      }
    }
    return pages;
  };

  const goToPage = (page: number) => {
    const newOffset = (page - 1) * pageSize;
    setOffset(newOffset);
  };

  const handlePageSizeChange = (newSize: number) => {
    setPageSize(newSize);
    setOffset(0); // Reset về trang đầu khi đổi page size
  };

  const onConfirmDelete = async () => {
    if (!deletingId) return;
    try {
      await deleteCompany(deletingId);
      toast({ status: "success", title: "Đã xóa thành công" });
      setDeletingId(null);
      void load();
    } catch (err: any) {
      // Toast error đã được xử lý tự động bởi http wrapper
    }
  };

  const cancelRef = React.useRef<HTMLButtonElement>(null);

  return (
    <Box className="flex flex-col h-full w-full">
      <PageHeader
        title="Cửa hàng"
        description="Danh sách cửa hàng trên hệ thống"
        actions={
          <ProtectedButton
            permission={Permissions.Companies_Create}
            leftIcon={<FiPlus />}
            colorScheme="blue"
            onClick={() => navigate('/admin/companies/new')}
          >
            Thêm cửa hàng
          </ProtectedButton>
        }
      />

      <div className="flex-1 w-full overflow-hidden flex flex-col">
        <div className="bg-white w-full h-full rounded-lg border border-gray-200 flex flex-col overflow-hidden">
              <DataTable
                items={items}
                rowKey={(c) => c.id}
                loading={loading}
                skeletonRows={6}
                columns={[
                  { key: 'name', header: 'Tên cửa hàng', render: (c) => <Text fontSize="sm" fontWeight={500}>{c.companyName}</Text> },
                  { key: 'owner', header: 'Chủ sở hữu', render: (c) => <Text fontSize="sm">{c.ownerName}</Text> },
                  { key: 'phone', header: 'Điện thoại', render: (c) => <Text fontSize="sm" color="gray.600">{c.phone}</Text> },
                  { key: 'active', header: 'Hoạt động', render: (c) => <Badge colorScheme={c.active ? 'green' : 'gray'}>{c.active ? 'Đang hoạt động' : 'Ngừng'}</Badge> },
                  { key: 'start', header: 'Ngày bắt đầu', render: (c) => <Text fontSize="sm" color="gray.600" whiteSpace="nowrap">{new Date(c.subscriptionStartDate).toLocaleDateString()}</Text> },
                  { key: 'lock', header: 'Khóa kỳ', render: (c) => <Text fontSize="sm" color="gray.600">{c.periodLockDate ? new Date(c.periodLockDate).toLocaleDateString() : '—'}</Text> },
                  {
                    key: 'actions',
                    header: 'Hành động',
                    isActions: true,
                    render: (c) => (
                      <ButtonGroup size="sm" variant="outline">
                        {hasPermission(Permissions.Companies_Update) && (
                          <Button colorScheme="blue" onClick={() => setEditingId(c.id)}>
                            Sửa
                          </Button>
                        )}
                        {hasPermission(Permissions.Companies_Delete) && (
                          <Button colorScheme="red" onClick={() => setDeletingId(c.id)}>
                            Xóa
                          </Button>
                        )}
                      </ButtonGroup>
                    ),
                  },
                ]}
                empty={<EmptyState title="Không có dữ liệu" description="Chưa có cửa hàng nào trên hệ thống." />}
              />


              <Flex justify="space-between" mt={4} mb={2} px={2} align="center" flexWrap="wrap" gap={4} flexShrink={0}>
                <Flex align="center" gap={2}>
                  <Box fontSize="sm" color="gray.600" whiteSpace="nowrap">
                    Hiển thị
                  </Box>
                  <Select
                    value={pageSize}
                    onChange={(e) => handlePageSizeChange(Number(e.target.value))}
                    size="sm"
                    w="80px"
                    _focus={{ boxShadow: 'none', outline: 'none', borderColor: 'blue.500' }}
                  >
                    <option value={10}>10</option>
                    <option value={20}>20</option>
                    <option value={50}>50</option>
                    <option value={100}>100</option>
                  </Select>
                  <Box fontSize="sm" color="gray.600" whiteSpace="nowrap">
                    / trang
                  </Box>
                </Flex>

                <Flex align="center" gap={2}>
                  <Button
                    onClick={() => goToPage(1)}
                    isDisabled={!canPrev || currentPage === 1}
                    size="sm"
                    variant="outline"
                    leftIcon={<FiChevronLeft />}
                    _focus={{ boxShadow: 'none', outline: 'none' }}
                  >
                    Đầu
                  </Button>
                  <IconButton
                    aria-label="Trang trước"
                    icon={<FiChevronLeft />}
                    onClick={() => goToPage(currentPage - 1)}
                    isDisabled={!canPrev}
                    size="sm"
                    variant="outline"
                    _focus={{ boxShadow: 'none', outline: 'none' }}
                  />
                  
                  <Flex gap={1}>
                    {getPageNumbers().map((page, idx) => {
                      if (page === '...') {
                        return (
                          <Box key={`ellipsis-${idx}`} px={2} py={1} fontSize="sm" color="gray.500">
                            ...
                          </Box>
                        );
                      }
                      const pageNum = page as number;
                      const isActive = pageNum === currentPage;
                      return (
                        <Button
                          key={pageNum}
                          size="sm"
                          variant={isActive ? 'solid' : 'outline'}
                          colorScheme={isActive ? 'blue' : 'gray'}
                          onClick={() => goToPage(pageNum)}
                          minW="40px"
                          _focus={{ boxShadow: 'none', outline: 'none' }}
                        >
                          {pageNum}
                        </Button>
                      );
                    })}
                  </Flex>

                  <IconButton
                    aria-label="Trang sau"
                    icon={<FiChevronRight />}
                    onClick={() => goToPage(currentPage + 1)}
                    isDisabled={!canNext}
                    size="sm"
                    variant="outline"
                    _focus={{ boxShadow: 'none', outline: 'none' }}
                  />
                  <Button
                    onClick={() => goToPage(totalPages)}
                    isDisabled={!canNext || currentPage === totalPages}
                    size="sm"
                    variant="outline"
                    rightIcon={<FiChevronRight />}
                    _focus={{ boxShadow: 'none', outline: 'none' }}
                  >
                    Cuối
                  </Button>
                </Flex>

                <Box fontSize="sm" color="gray.600" whiteSpace="nowrap">
                  {Math.min(offset + 1, totalItems)}-{Math.min(offset + pageSize, totalItems)} / {totalItems}
                </Box>
              </Flex>
        </div>
      </div>
		<AlertDialog
         isOpen={!!deletingId}
         onClose={() => setDeletingId(null)}
		 leastDestructiveRef={cancelRef}
       >
        <AlertDialogOverlay>
          <AlertDialogContent>
            <AlertDialogHeader>Xác nhận xóa</AlertDialogHeader>
            <AlertDialogBody>
              Bạn có chắc muốn xóa cửa hàng này?
            </AlertDialogBody>
            <AlertDialogFooter>
              <Button 
                ref={cancelRef} 
                onClick={() => setDeletingId(null)} 
                mr={3}
                _focus={{ boxShadow: 'none', outline: 'none' }}
              >
                Hủy
              </Button>
              <Button 
                colorScheme="red" 
                onClick={onConfirmDelete}
                _focus={{ boxShadow: 'none', outline: 'none' }}
              >
                Xóa
              </Button>
            </AlertDialogFooter>
          </AlertDialogContent>
        </AlertDialogOverlay>
      </AlertDialog>

      {editingId && (
        <CompanyEditModal
          isOpen={!!editingId}
          onClose={() => setEditingId(null)}
          companyId={editingId}
          onSuccess={() => {
            setEditingId(null);
            void load();
          }}
        />
      )}
    </Box>
  );
};

export default CompaniesList;
