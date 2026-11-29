import {
  Alert,
  Anchor,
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
import { extractAuthErrorMessage, useRegister } from '@/features/auth/hooks/useAuth';
import { registerSchema, type RegisterFormValues } from '@/features/auth/schemas/authSchemas';

export function RegisterPage() {
  const registerMutation = useRegister();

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
    <Center mih="100vh" bg="var(--mantine-color-body)" p="md">
      <Container size="md" w="100%">
        <Grid gutter="xl" align="center">
          <Grid.Col span={{ base: 12, md: 5 }}>
            <Stack gap="md">
              <Group gap="sm">
                <ThemeIcon size={44} radius="md" variant="filled" color="blue">
                  <MessageSquare size={24} />
                </ThemeIcon>
                <Title order={1}>BoxChatter</Title>
              </Group>
              <Text size="lg" c="dimmed">
                Create your account and join the conversation in seconds.
              </Text>
            </Stack>
          </Grid.Col>

          <Grid.Col span={{ base: 12, md: 7 }}>
            <Paper withBorder shadow="sm" p="xl" radius="md">
              <form onSubmit={form.onSubmit(handleSubmit)}>
                <Stack gap="md">
                  <div>
                    <Title order={2}>Create account</Title>
                    <Text size="sm" c="dimmed" mt={4}>
                      Fill in your details to get started.
                    </Text>
                  </div>

                  {registerMutation.isError && (
                    <Alert color="red" variant="light" icon={<AlertCircle size={16} />}>
                      {extractAuthErrorMessage(
                        registerMutation.error,
                        'Registration failed. Please check your information.',
                      )}
                    </Alert>
                  )}

                  <TextInput
                    label="Full Name"
                    placeholder="John Doe"
                    key={form.key('fullName')}
                    {...form.getInputProps('fullName')}
                  />

                  <TextInput
                    label="Username"
                    placeholder="john_doe"
                    description="3-30 characters: letters, numbers, and underscores only"
                    key={form.key('username')}
                    {...form.getInputProps('username')}
                  />

                  <TextInput
                    label="Email"
                    placeholder="you@example.com"
                    key={form.key('email')}
                    {...form.getInputProps('email')}
                  />

                  <PasswordInput
                    label="Password"
                    placeholder="Minimum 8 chars, upper, lower, digit"
                    key={form.key('password')}
                    {...form.getInputProps('password')}
                  />

                  <PasswordInput
                    label="Confirm Password"
                    placeholder="Re-enter your password"
                    key={form.key('confirmPassword')}
                    {...form.getInputProps('confirmPassword')}
                  />

                  <Button type="submit" fullWidth loading={registerMutation.isPending} mt="xs">
                    Create account
                  </Button>

                  <Text size="sm" ta="center" c="dimmed">
                    Already have an account?{' '}
                    <Anchor component={Link} to="/login" fw={500}>
                      Sign in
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
