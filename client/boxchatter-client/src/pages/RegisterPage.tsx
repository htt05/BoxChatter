import {
  Alert,
  Anchor,
  Box,
  Button,
  Center,
  Container,
  Grid,
  Group,
  Paper,
  PasswordInput,
  Stack,
  Text,
  TextInput,
  Title,
} from '@mantine/core';
import { useForm } from '@mantine/form';
import { AlertCircle } from 'lucide-react';
import { zodResolver } from 'mantine-form-zod-resolver';
import { Link } from 'react-router-dom';
import { BrandLogo } from '@/components/ui/BrandLogo';
import { extractAuthErrorMessage, useRegister } from '@/features/auth/hooks/useAuth';
import { registerSchema, type RegisterFormValues } from '@/features/auth/schemas/authSchemas';
import { useIsMobile } from '@/hooks/useResponsive';

export function RegisterPage() {
  const registerMutation = useRegister();
  const isMobile = useIsMobile();

  const form = useForm<RegisterFormValues>({
    mode: 'uncontrolled',
    initialValues: {
      fullName: '',
      username: '',
      email: '',
      password: '',
      confirmPassword: '',
    },
    validate: zodResolver(registerSchema),
  });

  const handleSubmit = (values: RegisterFormValues) => {
    registerMutation.mutate({
      fullName: values.fullName.trim(),
      username: values.username.trim(),
      email: values.email.trim(),
      password: values.password,
    });
  };

  return (
    <Center mih="100dvh" bg="var(--mantine-color-body)" px={{ base: 'md', sm: 'xl' }} py="md">
      <Container size="md" w="100%" px={0}>
        <Grid gutter="xl" align="center">
          <Grid.Col span={{ base: 12, sm: 5 }} visibleFrom="sm">
            <Stack gap="md">
              <BrandLogo size="xl" heading="h1" />
              <Text size="lg" c="dimmed">
                Tạo tài khoản và tham gia trò chuyện chỉ trong vài giây.
              </Text>
            </Stack>
          </Grid.Col>

          <Grid.Col span={{ base: 12, sm: 7 }}>
            <Box w="100%" maw={420} mx="auto">
              <Group justify="center" mb="md" hiddenFrom="sm">
                <BrandLogo size="lg" />
              </Group>

              <Paper withBorder shadow="sm" p={{ base: 'md', sm: 'xl' }} radius="md">
                <form onSubmit={form.onSubmit(handleSubmit)}>
                  <Stack gap="md">
                    <div>
                      <Title order={2}>Tạo tài khoản</Title>
                      <Text size="sm" c="dimmed" mt={4}>
                        Điền thông tin của bạn để bắt đầu.
                      </Text>
                    </div>

                    {registerMutation.isError && (
                      <Alert color="red" variant="light" icon={<AlertCircle size={16} />}>
                        {extractAuthErrorMessage(
                          registerMutation.error,
                          'Đăng ký thất bại. Vui lòng kiểm tra lại thông tin.',
                        )}
                      </Alert>
                    )}

                    <TextInput
                      id="register-fullname"
                      name="fullName"
                      autoComplete="name"
                      size={isMobile ? 'md' : 'sm'}
                      label="Họ và tên"
                      placeholder="Nguyễn Văn A"
                      key={form.key('fullName')}
                      {...form.getInputProps('fullName')}
                    />

                    <TextInput
                      id="register-username"
                      name="username"
                      autoComplete="username"
                      size={isMobile ? 'md' : 'sm'}
                      label="Tên đăng nhập"
                      placeholder="nguyenvana"
                      description="3–30 ký tự: chỉ gồm chữ cái, số và dấu gạch dưới (_)"
                      key={form.key('username')}
                      {...form.getInputProps('username')}
                    />

                    <TextInput
                      id="register-email"
                      name="email"
                      autoComplete="email"
                      size={isMobile ? 'md' : 'sm'}
                      label="Email"
                      placeholder="ban@example.com"
                      key={form.key('email')}
                      {...form.getInputProps('email')}
                    />

                    <PasswordInput
                      id="register-password"
                      name="password"
                      autoComplete="new-password"
                      size={isMobile ? 'md' : 'sm'}
                      label="Mật khẩu"
                      placeholder="Tối thiểu 8 ký tự, chữ hoa, thường và số"
                      key={form.key('password')}
                      {...form.getInputProps('password')}
                    />

                    <PasswordInput
                      id="register-confirm-password"
                      name="confirmPassword"
                      autoComplete="new-password"
                      size={isMobile ? 'md' : 'sm'}
                      label="Xác nhận mật khẩu"
                      placeholder="Nhập lại mật khẩu"
                      key={form.key('confirmPassword')}
                      {...form.getInputProps('confirmPassword')}
                    />

                    <Button
                      type="submit"
                      fullWidth
                      size={isMobile ? 'md' : 'sm'}
                      loading={registerMutation.isPending}
                      mt="xs"
                    >
                      Đăng ký
                    </Button>

                    <Text size="sm" ta="center" c="dimmed">
                      Đã có tài khoản?{' '}
                      <Anchor component={Link} to="/login" fw={500}>
                        Đăng nhập
                      </Anchor>
                    </Text>
                  </Stack>
                </form>
              </Paper>
            </Box>
          </Grid.Col>
        </Grid>
      </Container>
    </Center>
  );
}
