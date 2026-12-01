import { useState } from 'react';
import { ActionIcon, Button, Group, Loader, Stack, Text, TextInput } from '@mantine/core';
import { useForm } from '@mantine/form';
import { zodResolver } from 'mantine-form-zod-resolver';
import { Send, X } from 'lucide-react';
import { UserAvatar } from '@/components/ui/UserAvatar';
import { useCreateComment, usePostComments } from '@/features/feed/hooks/useComments';
import { commentFormSchema, type CommentFormValues } from '@/features/feed/schemas/postSchemas';
import { useAuthStore } from '@/stores/useAuthStore';
import { CommentItem } from './CommentItem';

interface CommentSectionProps {
  postId: string;
  postAuthorId: string;
}

export function CommentSection({ postId, postAuthorId }: CommentSectionProps) {
  const user = useAuthStore((state) => state.user);
  const [replyTarget, setReplyTarget] = useState<{ parentId: string; authorName: string } | null>(
    null
  );

  const commentsQuery = usePostComments(postId, true);
  const createMutation = useCreateComment(postId);

  const form = useForm<CommentFormValues>({
    initialValues: { content: '' },
    validate: zodResolver(commentFormSchema),
  });

  const handleSubmit = form.onSubmit((values) => {
    createMutation.mutate(
      {
        content: values.content.trim(),
        parentCommentId: replyTarget?.parentId ?? null,
      },
      {
        onSuccess: () => {
          form.reset();
          setReplyTarget(null);
        },
      }
    );
  });

  const rootComments = commentsQuery.data?.pages.flatMap((p) => p.items) ?? [];

  return (
    <Stack gap="sm" pt="xs">
      {user && (
        <form onSubmit={handleSubmit}>
          <Stack gap={4}>
            {replyTarget && (
              <Group gap="xs" justify="space-between" px={4}>
                <Text size="xs" c="dimmed">
                  Đang trả lời <Text span fw={600}>{replyTarget.authorName}</Text>
                </Text>
                <ActionIcon
                  size="xs"
                  variant="subtle"
                  color="gray"
                  onClick={() => setReplyTarget(null)}
                  aria-label="Hủy trả lời"
                >
                  <X size={12} />
                </ActionIcon>
              </Group>
            )}

            <Group gap="xs" align="flex-start">
              <UserAvatar src={user.avatarUrl} name={user.fullName} size={32} />
              <TextInput
                id={`comment-input-${postId}`}
                name="commentContent"
                style={{ flex: 1 }}
                placeholder={
                  replyTarget
                    ? `Trả lời ${replyTarget.authorName}...`
                    : 'Viết bình luận...'
                }
                rightSection={
                  <ActionIcon
                    type="submit"
                    variant="subtle"
                    color="blue"
                    loading={createMutation.isPending}
                    aria-label="Gửi bình luận"
                  >
                    <Send size={15} />
                  </ActionIcon>
                }
                {...form.getInputProps('content')}
              />
            </Group>
          </Stack>
        </form>
      )}

      {commentsQuery.isLoading ? (
        <Group justify="center" py="xs">
          <Loader size="xs" />
        </Group>
      ) : (
        <Stack gap="sm">
          {rootComments.map((comment) => (
            <CommentItem
              key={comment.id}
              comment={comment}
              postId={postId}
              postAuthorId={postAuthorId}
              onReplyClick={(parentId, authorName) => setReplyTarget({ parentId, authorName })}
            />
          ))}

          {commentsQuery.hasNextPage && (
            <Button
              variant="subtle"
              size="compact-xs"
              w="fit-content"
              loading={commentsQuery.isFetchingNextPage}
              onClick={() => void commentsQuery.fetchNextPage()}
            >
              Xem thêm bình luận
            </Button>
          )}
        </Stack>
      )}
    </Stack>
  );
}
