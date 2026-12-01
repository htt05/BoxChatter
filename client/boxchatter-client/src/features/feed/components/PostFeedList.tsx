import { useEffect } from 'react';
import type { ReactNode } from 'react';
import { Card, Skeleton, Stack, Text } from '@mantine/core';
import { useIntersection } from '@mantine/hooks';
import type { InfiniteData, UseInfiniteQueryResult } from '@tanstack/react-query';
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
  const { ref, entry } = useIntersection({ threshold: 0.2 });
  const { data, isLoading, isFetchingNextPage, hasNextPage, fetchNextPage } = query;

  useEffect(() => {
    if (entry?.isIntersecting && hasNextPage && !isFetchingNextPage) {
      void fetchNextPage();
    }
  }, [entry?.isIntersecting, hasNextPage, isFetchingNextPage, fetchNextPage]);

  if (isLoading) {
    return (
      <Stack gap="md">
        <PostSkeleton />
        <PostSkeleton />
      </Stack>
    );
  }

  const posts = data?.pages.flatMap((page) => page.items) ?? [];

  if (posts.length === 0) {
    return <>{emptyState}</>;
  }

  return (
    <Stack gap="md">
      {posts.map((post) => (
        <PostCard key={post.id} post={post} />
      ))}

      <div ref={ref} style={{ height: 1 }} />

      {isFetchingNextPage && <PostSkeleton />}

      {!hasNextPage && (
        <Text ta="center" size="xs" c="dimmed" py="sm">
          Bạn đã xem hết tất cả bài viết.
        </Text>
      )}
    </Stack>
  );
}
