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
  ThemeIcon,
  Title,
} from '@mantine/core';
import { useForm } from '@mantine/form';
import { AlertCircle, MessageSquare } from 'lucide-react';
import { zodResolver } from 'mantine-form-zod-resolver';
import { Link } from 'react-router-dom';
import { extractAuthErrorMessage, useLogin } from '@/features/auth/hooks/useAuth';
import { loginSchema, type LoginFormValues } from '@/features/auth/schemas/authSchemas';

export function LoginPage() {
  const loginMutation = useLogin();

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
    <Center mih="100vh" bg="var(--mantine-color-body)" p="md">
      <Container size="md" w="100%">
        <Grid gutter="xl" align="center">
          <Grid.Col span={{ base: 12, md: 6 }}>
            <Stack gap="md">
              <Group gap="sm">
                <ThemeIcon size={44} radius="md" variant="filled" color="blue">
                  <MessageSquare size={24} />
                </ThemeIcon>
                <Title order={1}>BoxChatter</Title>
              </Group>
              <Text size="lg" c="dimmed">
                Connect with friends, share moments on your feed, and chat in real time.
              </Text>
              <Box visibleFrom="md">
                <Text size="sm" c="dimmed">
                  Fast, secure messaging and social updates built for everyday conversations.
                </Text>
              </Box>
            </Stack>
          </Grid.Col>

          <Grid.Col span={{ base: 12, md: 6 }}>
            <Paper withBorder shadow="sm" p="xl" radius="md">
              <form onSubmit={form.onSubmit(handleSubmit)}>
                <Stack gap="md">
                  <div>
                    <Title order={2}>Sign in</Title>
                    <Text size="sm" c="dimmed" mt={4}>
                      Enter your email or username to continue.
                    </Text>
                  </div>

                  {loginMutation.isError && (
                    <Alert color="red" variant="light" icon={<AlertCircle size={16} />}>
                      {extractAuthErrorMessage(
                        loginMutation.error,
                        'Invalid email/username or password.',
                      )}
                    </Alert>
                  )}

                  <TextInput
                    id="login-identifier"
                    name="identifier"
                    autoComplete="username"
                    label="Email or Username"
                    placeholder="you@example.com or username"
                    key={form.key('identifier')}
                    {...form.getInputProps('identifier')}
                  />

                  <PasswordInput
                    id="login-password"
                    name="password"
                    autoComplete="current-password"
                    label="Password"
                    placeholder="Enter your password"
                    key={form.key('password')}
                    {...form.getInputProps('password')}
                  />

                  <Button type="submit" fullWidth loading={loginMutation.isPending} mt="xs">
                    Sign in
                  </Button>

                  <Text size="sm" ta="center" c="dimmed">
                    Don&apos;t have an account?{' '}
                    <Anchor component={Link} to="/register" fw={500}>
                      Create an account
                    </Anchor>
                  </Text>
                </Stack>
              </form>
            </Paper>
          </Grid.Col>
        </Grid>
      </Container>
    </Center>
  );
}
