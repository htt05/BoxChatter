import { useEffect, useRef, useState } from 'react';
import { ActionIcon, Button, Group, Loader, Stack, Text, TextInput } from '@mantine/core';
import { useForm } from '@mantine/form';
import { zodResolver } from 'mantine-form-zod-resolver';
import { Send, X } from 'lucide-react';
import { EmojiPickerButton } from '@/components/ui/EmojiPickerButton';
import { UserAvatar } from '@/components/ui/UserAvatar';
import { useCreateComment, usePostComments } from '@/features/feed/hooks/useComments';
import { commentFormSchema, type CommentFormValues } from '@/features/feed/schemas/postSchemas';
import { useIsMobile } from '@/hooks/useResponsive';
import { useAuthStore } from '@/stores/useAuthStore';
import { insertTextAtCursor } from '@/utils/cursorText';
import { CommentItem } from './CommentItem';

interface CommentSectionProps {
  postId: string;
  postAuthorId: string;
  highlightCommentId?: string | null;
}

export function CommentSection({
  postId,
  postAuthorId,
  highlightCommentId = null,
}: CommentSectionProps) {
  const user = useAuthStore((state) => state.user);
  const isMobile = useIsMobile();
  const [replyTarget, setReplyTarget] = useState<{ parentId: string; authorName: string } | null>(
    null
  );
  const inputRef = useRef<HTMLInputElement | null>(null);
  const selectionRef = useRef<{ start: number; end: number }>({ start: 0, end: 0 });

  const commentsQuery = usePostComments(postId, true);
  const createMutation = useCreateComment(postId);

  const form = useForm<CommentFormValues>({
    initialValues: { content: '' },
    validate: zodResolver(commentFormSchema),
  });

  const syncSelection = () => {
    const el = inputRef.current;
    if (el) {
      selectionRef.current = {
        start: el.selectionStart ?? form.values.content.length,
        end: el.selectionEnd ?? form.values.content.length,
      };
    }
  };

  const handleSelectEmoji = (emoji: string) => {
    const currentValue = form.values.content ?? '';
    const el = inputRef.current;
    const start = el?.selectionStart ?? selectionRef.current.start ?? currentValue.length;
    const end = el?.selectionEnd ?? selectionRef.current.end ?? start;
    const { nextValue, nextCursor } = insertTextAtCursor(currentValue, emoji, start, end);
    form.setFieldValue('content', nextValue);
    selectionRef.current = { start: nextCursor, end: nextCursor };

    window.requestAnimationFrame(() => {
      if (inputRef.current) {
        inputRef.current.focus();
        inputRef.current.setSelectionRange(nextCursor, nextCursor);
      }
    });
  };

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
  const isHighlightLoaded = Boolean(
    highlightCommentId &&
      rootComments.some(
        (c) =>
          c.id === highlightCommentId ||
          c.replies.some((r) => r.id === highlightCommentId),
      ),
  );

  const autoLoadCountRef = useRef(0);
  useEffect(() => {
    autoLoadCountRef.current = 0;
  }, [postId, highlightCommentId]);

  const { isLoading, hasNextPage, isFetchingNextPage, fetchNextPage } = commentsQuery;
  useEffect(() => {
    if (
      highlightCommentId &&
      !isHighlightLoaded &&
      !isLoading &&
      hasNextPage &&
      !isFetchingNextPage &&
      autoLoadCountRef.current < 5
    ) {
      autoLoadCountRef.current += 1;
      void fetchNextPage();
    }
  }, [
    highlightCommentId,
    isHighlightLoaded,
    isLoading,
    hasNextPage,
    isFetchingNextPage,
    fetchNextPage,
  ]);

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
                  size={isMobile ? 40 : 'xs'}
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
                ref={inputRef}
                id={`comment-input-${postId}`}
                name="commentContent"
                size={isMobile ? 'md' : 'sm'}
                style={{ flex: 1 }}
                placeholder={
                  replyTarget
                    ? `Trả lời ${replyTarget.authorName}...`
                    : 'Viết bình luận...'
                }
                onSelect={syncSelection}
                onClick={syncSelection}
                onKeyUp={syncSelection}
                onBlur={syncSelection}
                rightSectionWidth={isMobile ? 86 : 68}
                rightSection={
                  <Group gap={2} wrap="nowrap" pr={4}>
                    <EmojiPickerButton
                      size={isMobile ? 40 : 'sm'}
                      iconSize={isMobile ? 18 : 15}
                      position="top-end"
                      onSelectEmoji={handleSelectEmoji}
                    />
                    <ActionIcon
                      type="submit"
                      variant="subtle"
                      color="blue"
                      size={isMobile ? 40 : 'md'}
                      loading={createMutation.isPending}
                      aria-label="Gửi bình luận"
                    >
                      <Send size={isMobile ? 18 : 15} />
                    </ActionIcon>
                  </Group>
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
              highlightCommentId={highlightCommentId}
              allowAutoExpandReplies={Boolean(highlightCommentId) && !isHighlightLoaded}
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
