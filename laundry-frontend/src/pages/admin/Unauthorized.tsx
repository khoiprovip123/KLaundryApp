import { Button, Container, Heading, Text } from '@chakra-ui/react';
import { useNavigate } from 'react-router-dom';

export const AdminUnauthorized = () => {
  const navigate = useNavigate();

  return (
    <Container maxW="md" py="12" centerContent>
      <Heading mb="4">Access Denied</Heading>
      <Text mb="6">You don't have permission to access this Admin page.</Text>
      <Button colorScheme="blue" onClick={() => navigate('/admin/companies')}>
        Go to Dashboard
      </Button>
    </Container>
  );
};

export default AdminUnauthorized;
