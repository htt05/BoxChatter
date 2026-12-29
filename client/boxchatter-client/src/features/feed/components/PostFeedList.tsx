import { useEffect } from 'react';
import type { ReactNode } from 'react';
import { Button, Card, Group, Skeleton, Stack, Text } from '@mantine/core';
import { useIntersection } from '@mantine/hooks';
import type { InfiniteData, UseInfiniteQueryResult } from '@tanstack/react-query';
import { AlertCircle, RefreshCw } from 'lucide-react';
import { EmptyState } from '@/components/ui/EmptyState';
import { useIsMobile } from '@/hooks/useResponsive';
import type { CursorPagedResponse, PostItem } from '@/types/post';
import { PostCard } from './PostCard';

interface PostFeedListProps {
  query: UseInfiniteQueryResult<InfiniteData<CursorPagedResponse<PostItem>>, Error>;
  emptyState: ReactNode;
}

function PostSkeleton() {
  return (
    <Card p="md">
      <Stack gap="sm">
        <Skeleton height={40} circle />
        <Skeleton height={14} width="60%" />
        <Skeleton height={14} width="90%" />
        <Skeleton height={180} radius="md" />
      </Stack>
    </Card>
  );
}

export function PostFeedList({ query, emptyState }: PostFeedListProps) {
  const isMobile = useIsMobile();
  const { ref, entry } = useIntersection({ threshold: 0.2 });
  const {
    data,
    isLoading,
    isError,
    isFetchingNextPage,
    isFetchNextPageError,
    hasNextPage,
  } = query;

  useEffect(() => {
    if (entry?.isIntersecting && hasNextPage && !isFetchingNextPage && !isFetchNextPageError) {
      void query.fetchNextPage();
    }
  }, [
    entry?.isIntersecting,
    hasNextPage,
    isFetchingNextPage,
    isFetchNextPageError,
    query,
  ]);

  if (isLoading) {
    return (
      <Stack gap="md">
        <PostSkeleton />
        <PostSkeleton />
      </Stack>
    );
  }

  const posts = data?.pages.flatMap((page) => page.items) ?? [];

  if (isError && posts.length === 0) {
    return (
      <EmptyState
        icon={<AlertCircle size={26} />}
        title="Không thể tải bài viết"
        description="Đã xảy ra lỗi khi kết nối máy chủ. Vui lòng kiểm tra mạng và thử lại."
        action={
          <Button
            variant="light"
            leftSection={<RefreshCw size={15} />}
            onClick={() => void query.refetch()}
          >
            Thử lại
          </Button>
        }
      />
    );
  }

  if (posts.length === 0) {
    return <>{emptyState}</>;
  }

  return (
    <Stack gap="md">
      {posts.map((post) => (
        <PostCard key={post.id} post={post} isMobile={isMobile} />
      ))}

      <div ref={ref} style={{ height: 1 }} />

      {isFetchingNextPage && <PostSkeleton />}

      {isFetchNextPageError && (
        <Group justify="center" py="sm">
          <Button
            variant="subtle"
            size="xs"
            leftSection={<RefreshCw size={14} />}
            onClick={() => void query.fetchNextPage()}
          >
            Không thể tải thêm bài viết. Thử lại
          </Button>
        </Group>
      )}

      {!hasNextPage && !isFetchNextPageError && (
        <Text ta="center" size="xs" c="dimmed" py="sm">
          Bạn đã xem hết tất cả bài viết.
        </Text>
      )}
    </Stack>
  );
}
