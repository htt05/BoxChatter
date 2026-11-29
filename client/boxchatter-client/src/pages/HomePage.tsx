import { Button, Group, Stack } from '@mantine/core';
import { Newspaper, User, Users } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { EmptyState } from '@/components/ui/EmptyState';
import { useAuthStore } from '@/stores/useAuthStore';

export function HomePage() {
  const user = useAuthStore((state) => state.user);
  const navigate = useNavigate();

  return (
    <Stack gap="md" maw={680} mx="auto">
      <EmptyState
        icon={<Newspaper size={26} />}
        title="Bảng tin BoxChatter"
        description="News Feed và đăng bài viết nhiều ảnh sẽ được triển khai ở Phase 3. Hiện tại bạn có thể khám phá Trang cá nhân và kết nối Bạn bè!"
        action={
          <Group gap="sm" mt="xs">
            {user && (
              <Button
                variant="light"
                leftSection={<User size={15} />}
                onClick={() => navigate(`/profile/${user.id}`)}
              >
                Trang cá nhân
              </Button>
            )}
            <Button leftSection={<Users size={15} />} onClick={() => navigate('/friends')}>
              Tìm bạn bè
            </Button>
          </Group>
        }
      />
    </Stack>
  );
}
