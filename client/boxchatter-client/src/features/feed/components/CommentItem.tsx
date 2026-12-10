import { useEffect, useRef, useState } from 'react';
import { ActionIcon, Button, Group, Menu, Stack, Text, TextInput } from '@mantine/core';
import { useForm } from '@mantine/form';
import { useDisclosure } from '@mantine/hooks';
import { zodResolver } from 'mantine-form-zod-resolver';
import { MoreHorizontal, Pencil, Trash2 } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { ConfirmModal } from '@/components/ui/ConfirmModal';
import { UserAvatar } from '@/components/ui/UserAvatar';
import { useCommentReplies, useDeleteComment, useUpdateComment } from '@/features/feed/hooks/useComments';
import { commentFormSchema, type CommentFormValues } from '@/features/feed/schemas/postSchemas';
import { formatFullDateTime, formatRelativeTime } from '@/features/feed/utils/dateTime';
import { useIsMobile } from '@/hooks/useResponsive';
import { useAuthStore } from '@/stores/useAuthStore';
import type { CommentItem as CommentItemType } from '@/types/post';
import classes from './PostCard.module.css';

interface CommentItemProps {
  comment: CommentItemType;
  postId: string;
  postAuthorId: string;
  onReplyClick?: (rootCommentId: string, authorName: string) => void;
  isReply?: boolean;
  highlightCommentId?: string | null;
  allowAutoExpandReplies?: boolean;
}

export function CommentItem({
  comment,
  postId,
  postAuthorId,
  onReplyClick,
  isReply = false,
  highlightCommentId = null,
  allowAutoExpandReplies = true,
}: CommentItemProps) {
  const navigate = useNavigate();
  const isMobile = useIsMobile();
  const currentUserId = useAuthStore((state) => state.user?.id);
  const commentBubbleRef = useRef<HTMLDivElement | null>(null);

  const [isEditing, setIsEditing] = useState(false);
  const [showAllReplies, setShowAllReplies] = useState(false);
  const [deleteOpened, { open: openDelete, close: closeDelete }] = useDisclosure(false);

  const isHighlighted = Boolean(highlightCommentId && comment.id === highlightCommentId);
  const shouldForceExpandReplies =
    !isReply &&
    allowAutoExpandReplies &&
    Boolean(highlightCommentId) &&
    comment.repliesCount > comment.replies.length &&
    !comment.replies.some((r) => r.id === highlightCommentId);
  const effectiveShowAllReplies = showAllReplies || shouldForceExpandReplies;

  useEffect(() => {
    if (isHighlighted && commentBubbleRef.current) {
      commentBubbleRef.current.scrollIntoView({ behavior: 'smooth', block: 'center' });
    }
  }, [isHighlighted]);

  const updateMutation = useUpdateComment(postId);
  const deleteMutation = useDeleteComment(postId);
  const repliesQuery = useCommentReplies(postId, comment.id, effectiveShowAllReplies);

  const editForm = useForm<CommentFormValues>({
    initialValues: { content: comment.content },
    validate: zodResolver(commentFormSchema),
  });

  const isCommentOwner = currentUserId === comment.author.id;
  const isPostOwner = currentUserId === postAuthorId;
  const canDelete = isCommentOwner || isPostOwner;

  const displayedReplies = effectiveShowAllReplies
    ? (repliesQuery.data?.pages.flatMap((p) => p.items) ?? comment.replies)
    : comment.replies;

  const remainingRepliesCount = Math.max(0, comment.repliesCount - displayedReplies.length);

  const handleSaveEdit = editForm.onSubmit((values) => {
    updateMutation.mutate(
      { commentId: comment.id, payload: { content: values.content.trim() } },
      { onSuccess: () => setIsEditing(false) }
    );
  });

  const handleConfirmDelete = () => {
    const deletedCount = isReply ? 1 : 1 + comment.repliesCount;
    deleteMutation.mutate(
      {
        commentId: comment.id,
        parentCommentId: comment.parentCommentId,
        deletedCount,
      },
      { onSuccess: () => closeDelete() }
    );
  };

  return (
    <Stack gap={6}>
      <Group align="flex-start" gap="xs" wrap="nowrap">
        <UserAvatar
          src={comment.author.avatarUrl}
          name={comment.author.fullName}
          size={isReply ? 26 : 32}
          onClick={() => navigate(`/profile/${comment.author.id}`)}
        />

        <Stack gap={2} style={{ flex: 1 }}>
          <div
            ref={commentBubbleRef}
            className={`${classes.commentBubble} ${isHighlighted ? classes.highlightedComment : ''}`}
          >
            <Group justify="space-between" gap="xs" wrap="nowrap">
              <Text
                size="xs"
                fw={600}
                className={classes.authorLink}
                onClick={() => navigate(`/profile/${comment.author.id}`)}
              >
                {comment.author.fullName}
              </Text>

              {(isCommentOwner || canDelete) && !isEditing && (
                <Menu position="bottom-end" withinPortal>
                  <Menu.Target>
                    <ActionIcon
                      variant="subtle"
                      size={isMobile ? 40 : 'xs'}
                      color="gray"
                      aria-label="Tùy chọn bình luận"
                    >
                      <MoreHorizontal size={14} />
                    </ActionIcon>
                  </Menu.Target>
                  <Menu.Dropdown>
                    {isCommentOwner && (
                      <Menu.Item
                        leftSection={<Pencil size={13} />}
                        onClick={() => {
                          editForm.setFieldValue('content', comment.content);
                          setIsEditing(true);
                        }}
                      >
                        Chỉnh sửa
                      </Menu.Item>
                    )}
                    {canDelete && (
                      <Menu.Item
                        color="red"
                        leftSection={<Trash2 size={13} />}
                        onClick={openDelete}
                      >
                        Xóa
                      </Menu.Item>
                    )}
                  </Menu.Dropdown>
                </Menu>
              )}
            </Group>

            {isEditing ? (
              <form onSubmit={handleSaveEdit}>
                <Stack gap={6} mt={4}>
                  <TextInput
                    id={`comment-edit-${comment.id}`}
                    name="commentEditContent"
                    size="xs"
                    {...editForm.getInputProps('content')}
                  />
                  <Group gap="xs">
                    <Button type="submit" size="compact-xs" loading={updateMutation.isPending}>
                      Lưu
                    </Button>
                    <Button
                      size="compact-xs"
                      variant="subtle"
                      onClick={() => setIsEditing(false)}
                    >
                      Hủy
                    </Button>
                  </Group>
                </Stack>
              </form>
            ) : (
              <Text size="sm" style={{ whiteSpace: 'pre-wrap' }}>
                {comment.content}
              </Text>
            )}
          </div>

          <Group gap="sm" px={4}>
            <Text size="xs" c="dimmed" title={formatFullDateTime(comment.createdAt)}>
              {formatRelativeTime(comment.createdAt)}
              {comment.updatedAt ? ' · Đã chỉnh sửa' : ''}
            </Text>

            {onReplyClick && (
              <Text
                size="xs"
                fw={600}
                c="dimmed"
                style={{ cursor: 'pointer' }}
                onClick={() =>
                  onReplyClick(comment.parentCommentId ?? comment.id, comment.author.fullName)
                }
              >
                Trả lời
              </Text>
            )}
          </Group>
        </Stack>
      </Group>

      {!isReply && displayedReplies.length > 0 && (
        <Stack gap="xs" pl={38}>
          {displayedReplies.map((reply) => (
            <CommentItem
              key={reply.id}
              comment={reply}
              postId={postId}
              postAuthorId={postAuthorId}
              onReplyClick={onReplyClick}
              isReply
              highlightCommentId={highlightCommentId}
            />
          ))}

          {!effectiveShowAllReplies && remainingRepliesCount > 0 && (
            <Button
              variant="subtle"
              size="compact-xs"
              w="fit-content"
              onClick={() => setShowAllReplies(true)}
            >
              Xem thêm {remainingRepliesCount} phản hồi
            </Button>
          )}

          {effectiveShowAllReplies && repliesQuery.hasNextPage && (
            <Button
              variant="subtle"
              size="compact-xs"
              w="fit-content"
              loading={repliesQuery.isFetchingNextPage}
              onClick={() => void repliesQuery.fetchNextPage()}
            >
              Tải thêm phản hồi
            </Button>
          )}
        </Stack>
      )}

      <ConfirmModal
        opened={deleteOpened}
        onClose={closeDelete}
        title="Xóa bình luận"
        message={
          !isReply && comment.repliesCount > 0
            ? `Bạn có chắc chắn muốn xóa bình luận này? Toàn bộ ${comment.repliesCount} phản hồi bên dưới cũng sẽ bị xóa.`
            : 'Bạn có chắc chắn muốn xóa bình luận này?'
        }
        confirmLabel="Xóa"
        confirmColor="red"
        loading={deleteMutation.isPending}
        onConfirm={handleConfirmDelete}
      />
    </Stack>
  );
}
