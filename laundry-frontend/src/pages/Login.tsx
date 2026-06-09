import React, { useState } from "react";
import {
  Badge,
  Box,
  Button,
  Card,
  CardBody,
  FormControl,
  FormLabel,
  Heading,
  Input,
  InputGroup,
  InputLeftElement,
  Spinner,
  Stack,
  useToast,
} from "@chakra-ui/react";
import { loginApi, getSessionInfoApi } from "../api/auth";
import { useAuthStore } from "../store/auth";
import { useLocation, useNavigate } from "react-router-dom";
import { useErrorHandler } from "../hooks/useErrorHandler";
import logo from "../assets/images/logo-vip-main.png";
import { UnlockIcon } from "@chakra-ui/icons";
import { FaUser, FaLock } from "react-icons/fa";
import { http } from "@/api/http";

const Login: React.FC = () => {
  const [userName, setUserName] = useState("");
  const [password, setPassword] = useState("");
  const [loading, setLoading] = useState(false);
  const [evnValue, setEvnValue] = useState<string | null>(null);
  const [evnLoading, setEvnLoading] = useState(false);
  const setToken = useAuthStore((s) => s.setToken);
  const setUserInfo = useAuthStore((s) => s.setUserInfo);
  const toast = useToast();
  const navigate = useNavigate();
  const location = useLocation() as any;
  const { handleError } = useErrorHandler();

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);
    try {
      const res = await loginApi({ userName, password });
      if (res.succeeded) {
        setToken(res.token);
        // Fetch session info ngay sau khi login thành công
        try {
          const sessionInfo = await getSessionInfoApi();
          setUserInfo({
            userId: sessionInfo.userId,
            userName: sessionInfo.userName,
            email: sessionInfo.email,
            companyId: sessionInfo.companyId || null,
            companyName: sessionInfo.companyName,
            isSuperAdmin: sessionInfo.isSuperAdmin,
            roles: sessionInfo.roles || [],
            permissions: sessionInfo.permissions || [],
          });
        } catch (sessionErr) {
          // Fallback: sử dụng roles và permissions từ login response nếu không load được session
          setUserInfo({
            userId: '',
            userName: userName,
            email: '',
            companyId: null,
            companyName: '',
            isSuperAdmin: false,
            roles: res.roles || [],
            permissions: res.permissions || [],
          });
          handleError(sessionErr, { title: "Cảnh báo", showToast: false });
        }
        const redirectTo = location.state?.from?.pathname || "/";
        navigate(redirectTo, { replace: true });
      } else {
        toast({
          status: "error",
          title: "Đăng nhập thất bại",
          description: res.message,
          duration: 5000,
          isClosable: true,
        });
      }
    } catch (err: unknown) {
      // Sử dụng error handler để parse và hiển thị lỗi
      handleError(err, { title: "Đăng nhập thất bại" });
    } finally {
      setLoading(false);
    }
  };

  const handleTestGetEvn = async () => {
    setEvnLoading(true);
    setEvnValue(null);
    try {
      const res = await http.post<any>('/testkafka/test-get-evn', {});
      setEvnValue(res.data.featureManagement_RuleApplicationUserOnRole ?? "null");
    } catch (err) {
      handleError(err, { title: "Lỗi khi test get evn" });
    } finally {
      setEvnLoading(false);
    }
  };

  return (
    <Box
      minH="100vh"
      bg="gray.50"
      display="flex"
      justifyContent="center"
      alignItems="center"
      p={4}
    >
      <Card w="full" maxW="400px" shadow="md">
        <CardBody>
          <Heading size="md" mb={6} textAlign="center">
            <div className="flex items-center justify-center">
              <img src={logo} alt="logo" width={100} height={100} />
              <div className="flex flex-col">
                <div>KLaundry</div>
                <div>Phần mềm quản lý giặt ủi</div>
              </div>
            </div>
          </Heading>
          <Box display="flex" alignItems="center" gap={3} mb={4}>
            {/* <Button size="sm" variant="outline" onClick={handleTestGetEvn} isLoading={evnLoading}>
              Test Get Evn
            </Button> */}
            {evnLoading && <Spinner size="sm" />}
            {!evnLoading && evnValue !== null && (
              <Badge
                colorScheme={
                  evnValue === "true" ? "green" : evnValue === "false" ? "red" : "gray"
                }
                fontSize="0.85em"
                px={2}
                py={1}
                borderRadius="md"
              >
                RuleApplicationUserOnRole: {evnValue}
              </Badge>
            )}
          </Box>
          <Box as="form" onSubmit={handleSubmit}>
            <Stack spacing={4}>
              <FormControl isRequired>
                <FormLabel>Tên đăng nhập</FormLabel>
                <InputGroup>
                  <InputLeftElement pointerEvents="none">
                    <FaUser color="gray.300" />
                  </InputLeftElement>
                  <Input
                    value={userName}
                    onChange={(e: React.ChangeEvent<HTMLInputElement>) =>
                      setUserName(e.target.value)
                    }
                    placeholder="Tên đăng nhập"
                  />
                </InputGroup>
              </FormControl>
              <FormControl isRequired>
                <FormLabel>Mật khẩu</FormLabel>
                <InputGroup>
                  <InputLeftElement pointerEvents="none">
                    <FaLock color="gray.300" />
                  </InputLeftElement>
                  <Input
                    type="password"
                    value={password}
                    onChange={(e: React.ChangeEvent<HTMLInputElement>) =>
                      setPassword(e.target.value)
                    }
                    placeholder="Mật khẩu"
                  />
                </InputGroup>
              </FormControl>
              <Button type="submit" colorScheme="blue" isLoading={loading}>
                Đăng nhập
              </Button>
            </Stack>
          </Box>
        </CardBody>
      </Card>
    </Box>
  );
};

export default Login;
