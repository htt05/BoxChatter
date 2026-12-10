import { Button, Card, Group, Skeleton, Stack } from '@mantine/core';
import { ArrowLeft, FileX } from 'lucide-react';
import { useNavigate, useParams, useSearchParams } from 'react-router-dom';
import { EmptyState } from '@/components/ui/EmptyState';
import { PostCard } from '@/features/feed/components/PostCard';
import { usePostDetail } from '@/features/feed/hooks/usePosts';

export function PostDetailPage() {
  const { postId = '' } = useParams<{ postId: string }>();
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();

  const highlightCommentId = searchParams.get('commentId');
  const { data: post, isLoading, isError } = usePostDetail(postId);

  return (
    <Stack gap="md" maw={680} mx="auto">
      <Group>
        <Button
          variant="subtle"
          size="xs"
          mih={{ base: 40, sm: 30 }}
          leftSection={<ArrowLeft size={15} />}
          onClick={() => navigate(-1)}
        >
          Quay lại
        </Button>
      </Group>

      {isLoading ? (
        <Card p="md">
          <Stack gap="sm">
            <Skeleton height={40} circle />
            <Skeleton height={14} width="55%" />
            <Skeleton height={14} width="90%" />
            <Skeleton height={220} radius="md" />
          </Stack>
        </Card>
      ) : isError || !post ? (
        <EmptyState
          icon={<FileX size={26} />}
          title="Bài viết không khả dụng"
          description="Bài viết có thể đã bị xóa hoặc bạn không có quyền xem nội dung này."
          action={
            <Button variant="light" onClick={() => navigate('/')}>
              Quay về Bảng tin
            </Button>
          }
        />
      ) : (
        <PostCard
          post={post}
          initialCommentsOpened
          highlightCommentId={highlightCommentId}
          onDeleted={() => navigate('/', { replace: true })}
        />
      )}
    </Stack>
  );
}
