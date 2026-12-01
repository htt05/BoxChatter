import { Button, Stack } from '@mantine/core';
import { Newspaper, Users } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { EmptyState } from '@/components/ui/EmptyState';
import { CreatePostBox } from '@/features/feed/components/CreatePostBox';
import { PostFeedList } from '@/features/feed/components/PostFeedList';
import { useFeedPosts } from '@/features/feed/hooks/usePosts';

export function HomePage() {
  const navigate = useNavigate();
  const feedQuery = useFeedPosts();

  return (
    <Stack gap="md" maw={680} mx="auto">
      <CreatePostBox />

      <PostFeedList
        query={feedQuery}
        emptyState={
          <EmptyState
            icon={<Newspaper size={26} />}
            title="Bảng tin của bạn đang trống"
            description="Hãy đăng bài viết đầu tiên hoặc kết nối thêm bạn bè để xem những khoảnh khắc mới nhất."
            action={
              <Button leftSection={<Users size={15} />} onClick={() => navigate('/friends')}>
                Tìm bạn bè
              </Button>
            }
          />
        }
      />
    </Stack>
  );
}
