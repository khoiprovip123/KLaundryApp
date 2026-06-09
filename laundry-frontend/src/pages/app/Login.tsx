import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Box, Button, Container, FormControl, FormLabel, Heading, Input, Text, useToast } from '@chakra-ui/react';
import { useAuthStore } from '../../store/auth';

export const AppLogin = () => {
  const navigate = useNavigate();
  const toast = useToast();
  const login = useAuthStore((state) => state.login);

  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [isLoading, setIsLoading] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setIsLoading(true);

    try {
      await login(email, password, 'app');
      navigate('/app/dashboard');
    } catch (error: any) {
      if (error.response?.status === 403) {
        toast({
          title: 'Access Denied',
          description: 'Please use your company account. SuperAdmin should use Admin login.',
          status: 'error',
          duration: 5000,
        });
      } else {
        toast({
          title: 'Login Failed',
          description: error.response?.data?.message || 'Invalid credentials',
          status: 'error',
          duration: 5000,
        });
      }
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <Container maxW="md" py="12">
      <Box p="8" boxShadow="lg" borderRadius="lg">
        <Heading mb="6" textAlign="center">
          App Login
        </Heading>
        <Text mb="6" textAlign="center" color="gray.500">
          Company Admin & Employee access
        </Text>

        <form onSubmit={handleSubmit}>
          <FormControl mb="4" isRequired>
            <FormLabel>Email</FormLabel>
            <Input
              type="email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
            />
          </FormControl>

          <FormControl mb="6" isRequired>
            <FormLabel>Password</FormLabel>
            <Input
              type="password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
            />
          </FormControl>

          <Button
            type="submit"
            colorScheme="blue"
            width="full"
            isLoading={isLoading}
          >
            Login
          </Button>
        </form>
      </Box>
    </Container>
  );
};
