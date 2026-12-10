import {
  ActionIcon,
  Alert,
  Badge,
  Button,
  Card,
  Center,
  Container,
  Divider,
  Group,
  Loader,
  Stack,
  Text,
  ThemeIcon,
  Title,
  useComputedColorScheme,
  useMantineColorScheme,
} from '@mantine/core';
import { useDisclosure } from '@mantine/hooks';
import {
  Activity,
  AlertCircle,
  Clock,
  Database,
  KeyRound,
  LogOut,
  Moon,
  RefreshCw,
  Server,
  Sun,
  UserCheck,
} from 'lucide-react';
import { ChangePasswordModal } from '@/features/auth/components/ChangePasswordModal';
import { useLogout } from '@/features/auth/hooks/useAuth';
import { useHealthCheck } from '@/hooks/useHealthCheck';
import { useAuthStore } from '@/stores/useAuthStore';

export function SystemCheckPage() {
  const { data, isLoading, isFetching, isError, error, refetch } = useHealthCheck();
  const { toggleColorScheme } = useMantineColorScheme();
  const computedColorScheme = useComputedColorScheme('light');
  const user = useAuthStore((state) => state.user);
  const logoutMutation = useLogout();
  const [changePasswordOpened, { open: openChangePassword, close: closeChangePassword }] =
    useDisclosure(false);

  const isHealthy = !isError && data?.status === 'Healthy';
  const isDbConnected = !isError && data?.database === 'Connected';

  const apiLabel = isError ? 'Error' : (data?.status ?? 'Checking...');
  const dbLabel = isError ? 'Disconnected' : (data?.database ?? 'Checking...');

  return (
    <Center mih="100vh" bg="var(--mantine-color-body)" p="md">
      <Container size="sm" w="100%">
        <Card p="xl">
          <Stack gap="lg">
            <Group justify="space-between" align="flex-start" wrap="nowrap">
              <Group gap="sm">
                <ThemeIcon size="lg" variant="light" color="blue">
                  <Activity size={20} />
                </ThemeIcon>
                <div>
                  <Title order={3}>BOXCHATTER System Check</Title>
                  <Text size="sm" c="dimmed">
                    Phase 1 — Authenticated Session &amp; Infrastructure Check
                  </Text>
                </div>
              </Group>

              <ActionIcon
                variant="default"
                size="lg"
                onClick={toggleColorScheme}
                aria-label="Toggle color scheme"
                title={computedColorScheme === 'dark' ? 'Switch to Light Mode' : 'Switch to Dark Mode'}
              >
                {computedColorScheme === 'dark' ? <Sun size={18} /> : <Moon size={18} />}
              </ActionIcon>
            </Group>

            {user && (
              <Group justify="space-between" wrap="wrap" gap="sm">
                <Group gap="xs">
                  <UserCheck size={16} />
                  <Text size="sm" fw={500}>
                    {user.fullName}
                  </Text>
                  <Text size="sm" c="dimmed">
                    (@{user.username})
                  </Text>
                </Group>

                <Group gap="xs">
                  <Button
                    variant="light"
                    size="xs"
                    leftSection={<KeyRound size={14} />}
                    onClick={openChangePassword}
                  >
                    Change Password
                  </Button>
                  <Button
                    variant="light"
                    color="red"
                    size="xs"
                    leftSection={<LogOut size={14} />}
                    loading={logoutMutation.isPending}
                    onClick={() => logoutMutation.mutate()}
                  >
                    Logout
                  </Button>
                </Group>
              </Group>
            )}

            <Divider />

            {isLoading ? (
              <Group justify="center" py="xl">
                <Loader size="sm" />
                <Text size="sm" c="dimmed">
                  Đang kiểm tra kết nối tới Backend API...
                </Text>
              </Group>
            ) : (
              <Stack gap="sm">
                <Group justify="space-between">
                  <Group gap="xs">
                    <Server size={16} />
                    <Text size="sm" fw={500}>
                      Backend API
                    </Text>
                  </Group>
                  <Badge color={isHealthy ? 'green' : 'red'} variant="light" size="lg">
                    {apiLabel}
                  </Badge>
                </Group>

                <Group justify="space-between">
                  <Group gap="xs">
                    <Database size={16} />
                    <Text size="sm" fw={500}>
                      SQL Server
                    </Text>
                  </Group>
                  <Badge color={isDbConnected ? 'green' : 'red'} variant="light" size="lg">
                    {dbLabel}
                  </Badge>
                </Group>

                <Group justify="space-between">
                  <Text size="sm" c="dimmed">
                    Environment
                  </Text>
                  <Text size="sm" fw={500}>
                    {data?.environment ?? 'Unavailable'}
                  </Text>
                </Group>

                <Group justify="space-between">
                  <Group gap="xs">
                    <Clock size={14} />
                    <Text size="sm" c="dimmed">
                      Timestamp (UTC)
                    </Text>
                  </Group>
                  <Text size="sm" fw={500}>
                    {data?.timestampUtc ?? '—'}
                  </Text>
                </Group>
              </Stack>
            )}

            {isError && (
              <Alert
                color="red"
                variant="light"
                icon={<AlertCircle size={16} />}
                title="Không thể kết nối Backend API"
              >
                {error instanceof Error
                  ? error.message
                  : 'Vui lòng kiểm tra Backend server đang chạy và cấu hình CORS.'}
              </Alert>
            )}

            <Group justify="flex-end">
              <Button
                leftSection={<RefreshCw size={16} />}
                onClick={() => {
                  void refetch();
                }}
                loading={isFetching}
              >
                Kiểm tra lại
              </Button>
            </Group>
          </Stack>
        </Card>
      </Container>

      <ChangePasswordModal opened={changePasswordOpened} onClose={closeChangePassword} />
    </Center>
  );
}
