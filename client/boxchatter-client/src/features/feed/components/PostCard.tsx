import { memo, useState } from 'react';
import {
  ActionIcon,
  Anchor,
  Badge,
  Button,
  Card,
  Collapse,
  Divider,
  Group,
  Menu,
  Stack,
  Text,
  Tooltip,
} from '@mantine/core';
import { useDisclosure } from '@mantine/hooks';
import {
  ExternalLink,
  Globe,
  Heart,
  Lock,
  MessageCircle,
  MoreHorizontal,
  Pencil,
  Trash2,
  Users,
} from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { ConfirmModal } from '@/components/ui/ConfirmModal';
import { UserAvatar } from '@/components/ui/UserAvatar';
import { useDeletePost, useTogglePostLike } from '@/features/feed/hooks/usePosts';
import { formatFullDateTime, formatRelativeTime } from '@/features/feed/utils/dateTime';
import { ImageLightboxModal } from '@/features/profile/components/ImageLightboxModal';
import { useAuthStore } from '@/stores/useAuthStore';
import type { PostItem, PostPrivacy } from '@/types/post';
import { CommentSection } from './CommentSection';
import { CreatePostModal } from './CreatePostModal';
import classes from './PostCard.module.css';
import { PostMediaGrid } from './PostMediaGrid';

const CONTENT_COLLAPSE_LIMIT = 300;

interface PostCardProps {
  post: PostItem;
  initialCommentsOpened?: boolean;
  highlightCommentId?: string | null;
  isMobile?: boolean;
  onDeleted?: () => void;
}

function renderPrivacyBadge(privacy: PostPrivacy) {
  switch (privacy) {
    case 'Friends':
      return (
        <Tooltip label="Bạn bè">
          <Users size={13} />
        </Tooltip>
      );
    case 'OnlyMe':
      return (
        <Tooltip label="Chỉ mình tôi">
          <Lock size={13} />
        </Tooltip>
      );
    default:
      return (
        <Tooltip label="Công khai">
          <Globe size={13} />
        </Tooltip>
      );
  }
}

export const PostCard = memo(function PostCard({
  post,
  initialCommentsOpened = false,
  highlightCommentId = null,
  isMobile = false,
  onDeleted,
}: PostCardProps) {
  const navigate = useNavigate();
  const currentUserId = useAuthStore((state) => state.user?.id);

  const [expandedText, setExpandedText] = useState(false);
  const [commentsOpened, { toggle: toggleComments }] = useDisclosure(initialCommentsOpened);
  const [editOpened, { open: openEdit, close: closeEdit }] = useDisclosure(false);
  const [deleteOpened, { open: openDelete, close: closeDelete }] = useDisclosure(false);
  const [lightboxIndex, setLightboxIndex] = useState<number | null>(null);

  const toggleLikeMutation = useTogglePostLike();
  const deleteMutation = useDeletePost();

  const isOwner = currentUserId === post.author.id;
  const isExternalPost = Boolean(post.externalSource);
  const safeExternalUrl =
    post.externalUrl &&
    (post.externalUrl.startsWith('https://') || post.externalUrl.startsWith('http://'))
      ? post.externalUrl
      : null;
  const contentText = post.content ?? '';
  const shouldTruncate = contentText.length > CONTENT_COLLAPSE_LIMIT && !expandedText;
  const displayedContent = shouldTruncate
    ? `${contentText.slice(0, CONTENT_COLLAPSE_LIMIT)}...`
    : contentText;

  const lightboxImages = post.mediaItems.map((m, idx) => ({
    url: m.url,
    title: `${post.author.fullName} · Ảnh ${idx + 1}`,
  }));

  return (
    <>
      <Card p={{ base: 'sm', sm: 'md' }}>
        <Stack gap="sm">
          <Group justify="space-between" align="flex-start" wrap="nowrap">
            <Group gap="sm" wrap="nowrap" style={{ minWidth: 0 }}>
              <UserAvatar
                src={post.author.avatarUrl}
                name={post.author.fullName}
                size={40}
                onClick={() => navigate(`/profile/${post.author.id}`)}
              />
              <Stack gap={2} style={{ minWidth: 0 }}>
                <Text
                  fw={600}
                  size="sm"
                  truncate
                  className={classes.authorLink}
                  onClick={() => navigate(`/profile/${post.author.id}`)}
                >
                  {post.author.fullName}
                </Text>
                <Group gap={6} c="dimmed">
                  <Tooltip label={formatFullDateTime(post.createdAt)}>
                    <Text size="xs">{formatRelativeTime(post.createdAt)}</Text>
                  </Tooltip>
                  <Text size="xs">·</Text>
                  {renderPrivacyBadge(post.privacy)}
                  {isExternalPost && (
                    <Badge size="xs" variant="light" color="blue">
                      {post.externalSourceName ?? post.externalSource}
                    </Badge>
                  )}
                </Group>
              </Stack>
            </Group>

            {isOwner && (
              <Menu position="bottom-end" withinPortal>
                <Menu.Target>
                  <ActionIcon
                    variant="subtle"
                    color="gray"
                    size={isMobile ? 40 : 'lg'}
                    aria-label="Tùy chọn bài viết"
                  >
                    <MoreHorizontal size={18} />
                  </ActionIcon>
                </Menu.Target>
                <Menu.Dropdown>
                  {!isExternalPost && (
                    <Menu.Item leftSection={<Pencil size={14} />} onClick={openEdit}>
                      Chỉnh sửa bài viết
                    </Menu.Item>
                  )}
                  <Menu.Item color="red" leftSection={<Trash2 size={14} />} onClick={openDelete}>
                    Xóa bài viết
                  </Menu.Item>
                </Menu.Dropdown>
              </Menu>
            )}
          </Group>

          {contentText && (
            <Stack gap={4}>
              <Text size="sm" style={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>
                {displayedContent}
              </Text>
              {contentText.length > CONTENT_COLLAPSE_LIMIT && (
                <Text
                  size="xs"
                  fw={600}
                  c="blue"
                  style={{ cursor: 'pointer' }}
                  onClick={() => setExpandedText((prev) => !prev)}
                >
                  {expandedText ? 'Thu gọn' : 'Xem thêm'}
                </Text>
              )}
            </Stack>
          )}

          {safeExternalUrl && (
            <Anchor
              href={safeExternalUrl}
              target="_blank"
              rel="noopener noreferrer"
              size="xs"
              fw={600}
              style={{ display: 'inline-flex', alignItems: 'center', gap: 4, width: 'fit-content' }}
            >
              <span>Đọc bài gốc</span>
              <ExternalLink size={12} />
            </Anchor>
          )}

          <PostMediaGrid
            mediaItems={post.mediaItems}
            onImageClick={(idx) => setLightboxIndex(idx)}
          />

          {(post.likesCount > 0 || post.commentsCount > 0) && (
            <Group justify="space-between" px={4}>
              <Text size="xs" c="dimmed">
                {post.likesCount > 0 ? `${post.likesCount} lượt thích` : ''}
              </Text>
              <Text
                size="xs"
                c="dimmed"
                style={{ cursor: 'pointer' }}
                onClick={toggleComments}
              >
                {post.commentsCount > 0 ? `${post.commentsCount} bình luận` : ''}
              </Text>
            </Group>
          )}

          <Divider />

          <Group grow gap="xs">
            <Button
              variant={post.isLiked ? 'light' : 'subtle'}
              color={post.isLiked ? 'red' : 'gray'}
              size="xs"
              mih={{ base: 40, md: 32 }}
              leftSection={
                <Heart
                  size={16}
                  fill={post.isLiked ? 'currentColor' : 'none'}
                />
              }
              onClick={() => {
                if (!toggleLikeMutation.isPending) {
                  toggleLikeMutation.mutate(post.id);
                }
              }}
            >
              Thích
            </Button>

            <Button
              variant="subtle"
              color="gray"
              size="xs"
              mih={{ base: 40, md: 32 }}
              leftSection={<MessageCircle size={16} />}
              onClick={toggleComments}
            >
              Bình luận
            </Button>
          </Group>

          <Collapse in={commentsOpened}>
            <Divider mb="xs" />
            {commentsOpened && (
              <CommentSection
                postId={post.id}
                postAuthorId={post.author.id}
                highlightCommentId={highlightCommentId}
              />
            )}
          </Collapse>
        </Stack>
      </Card>

      {editOpened && (
        <CreatePostModal opened={editOpened} onClose={closeEdit} editingPost={post} />
      )}

      {deleteOpened && (
        <ConfirmModal
          opened={deleteOpened}
          onClose={closeDelete}
          title="Xóa bài viết"
          message="Bạn có chắc chắn muốn xóa bài viết này? Hành động này không thể hoàn tác."
          confirmLabel="Xóa bài viết"
          confirmColor="red"
          loading={deleteMutation.isPending}
          onConfirm={() => {
            deleteMutation.mutate(post.id, {
              onSuccess: () => {
                closeDelete();
                onDeleted?.();
              },
            });
          }}
        />
      )}

      {lightboxIndex !== null && (
        <ImageLightboxModal
          opened
          onClose={() => setLightboxIndex(null)}
          images={lightboxImages}
          initialIndex={lightboxIndex}
        />
      )}
    </>
  );
});
