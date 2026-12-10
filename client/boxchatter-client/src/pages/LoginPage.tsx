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
import { extractAuthErrorMessage, useLogin } from '@/features/auth/hooks/useAuth';
import { loginSchema, type LoginFormValues } from '@/features/auth/schemas/authSchemas';
import { useIsMobile } from '@/hooks/useResponsive';

export function LoginPage() {
  const loginMutation = useLogin();
  const isMobile = useIsMobile();

  const form = useForm<LoginFormValues>({
    mode: 'uncontrolled',
    initialValues: {
      identifier: '',
      password: '',
    },
    validate: zodResolver(loginSchema),
  });

  const handleSubmit = (values: LoginFormValues) => {
    loginMutation.mutate({
      identifier: values.identifier.trim(),
      password: values.password,
    });
  };

  return (
    <Center mih="100dvh" bg="var(--mantine-color-body)" px={{ base: 'md', sm: 'xl' }} py="md">
      <Container size="md" w="100%" px={0}>
        <Grid gutter="xl" align="center">
          <Grid.Col span={{ base: 12, sm: 6 }} visibleFrom="sm">
            <Stack gap="md">
              <BrandLogo size="xl" heading="h1" />
              <Text size="lg" c="dimmed">
                Kết nối với bạn bè, chia sẻ khoảnh khắc trên bảng tin và trò chuyện thời gian thực.
              </Text>
              <Text size="sm" c="dimmed">
                Nhắn tin nhanh chóng, bảo mật và cập nhật mạng xã hội cho mọi cuộc trò chuyện hằng ngày.
              </Text>
            </Stack>
          </Grid.Col>

          <Grid.Col span={{ base: 12, sm: 6 }}>
            <Box w={{ base: '100%', sm: '100%' }} maw={420} mx="auto">
              <Group justify="center" mb="md" hiddenFrom="sm">
                <BrandLogo size="lg" />
              </Group>

              <Paper withBorder shadow="sm" p={{ base: 'md', sm: 'xl' }} radius="md">
                <form onSubmit={form.onSubmit(handleSubmit)}>
                  <Stack gap="md">
                    <div>
                      <Title order={2}>Đăng nhập</Title>
                      <Text size="sm" c="dimmed" mt={4}>
                        Nhập email hoặc tên đăng nhập để tiếp tục.
                      </Text>
                    </div>

                    {loginMutation.isError && (
                      <Alert color="red" variant="light" icon={<AlertCircle size={16} />}>
                        {extractAuthErrorMessage(
                          loginMutation.error,
                          'Email/tên đăng nhập hoặc mật khẩu không chính xác.',
                        )}
                      </Alert>
                    )}

                    <TextInput
                      id="login-identifier"
                      name="identifier"
                      autoComplete="username"
                      size={isMobile ? 'md' : 'sm'}
                      label="Email hoặc Tên đăng nhập"
                      placeholder="ban@example.com hoặc username"
                      key={form.key('identifier')}
                      {...form.getInputProps('identifier')}
                    />

                    <PasswordInput
                      id="login-password"
                      name="password"
                      autoComplete="current-password"
                      size={isMobile ? 'md' : 'sm'}
                      label="Mật khẩu"
                      placeholder="Nhập mật khẩu của bạn"
                      key={form.key('password')}
                      {...form.getInputProps('password')}
                    />

                    <Button
                      type="submit"
                      fullWidth
                      size={isMobile ? 'md' : 'sm'}
                      loading={loginMutation.isPending}
                      mt="xs"
                    >
                      Đăng nhập
                    </Button>

                    <Text size="sm" ta="center" c="dimmed">
                      Chưa có tài khoản?{' '}
                      <Anchor component={Link} to="/register" fw={500}>
                        Tạo tài khoản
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
