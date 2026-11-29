import { useState } from 'react';
import {
  ActionIcon,
  Alert,
  Box,
  Button,
  Card,
  FileButton,
  Group,
  Menu,
  Stack,
  Text,
  Title,
} from '@mantine/core';
import { useDisclosure } from '@mantine/hooks';
import {
  Ban,
  Camera,
  Check,
  MessageCircle,
  MoreHorizontal,
  Pencil,
  ShieldOff,
  UserCheck,
  UserMinus,
  UserPlus,
  X,
} from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { ConfirmModal } from '@/components/ui/ConfirmModal';
import { UserAvatar } from '@/components/ui/UserAvatar';
import {
  useAcceptFriendRequest,
  useBlockUser,
  useCancelFriendRequest,
  useDeclineFriendRequest,
  useSendFriendRequest,
  useUnblockUser,
  useUnfriend,
} from '@/features/friends/hooks/useFriends';
import { useUpdateProfile, useUploadMedia } from '@/features/profile/hooks/useProfile';
import classes from '@/features/profile/components/Profile.module.css';
import type { UserProfile } from '@/types/user';

interface ProfileHeaderProps {
  profile: UserProfile;
  onOpenEditModal: () => void;
  onPreviewImage: (url: string, title: string) => void;
}

export function ProfileHeader({
  profile,
  onOpenEditModal,
  onPreviewImage,
}: ProfileHeaderProps) {
  const navigate = useNavigate();
  const [confirmUnfriendOpened, { open: openUnfriend, close: closeUnfriend }] = useDisclosure(false);
  const [confirmBlockOpened, { open: openBlock, close: closeBlock }] = useDisclosure(false);
  const [quickUploading, setQuickUploading] = useState<'avatar' | 'cover' | null>(null);

  const uploadMedia = useUploadMedia();
  const updateProfile = useUpdateProfile(profile.id);
  const sendRequest = useSendFriendRequest();
  const cancelRequest = useCancelFriendRequest();
  const acceptRequest = useAcceptFriendRequest();
  const declineRequest = useDeclineFriendRequest();
  const unfriend = useUnfriend();
  const blockUser = useBlockUser();
  const unblockUser = useUnblockUser();

  const handleQuickImageUpload = async (file: File | null, target: 'avatar' | 'cover') => {
    if (!file) {
      return;
    }
    setQuickUploading(target);
    try {
      const uploaded = await uploadMedia.mutateAsync({ file, category: target });
      await updateProfile.mutateAsync({
        fullName: profile.fullName,
        bio: profile.bio ?? null,
        avatarUrl: target === 'avatar' ? uploaded.url : (profile.avatarUrl ?? null),
        avatarPublicId: target === 'avatar' ? uploaded.publicId : undefined,
        coverUrl: target === 'cover' ? uploaded.url : (profile.coverUrl ?? null),
        coverPublicId: target === 'cover' ? uploaded.publicId : undefined,
      });
    } finally {
      setQuickUploading(null);
    }
  };

  const isSelf = profile.relationshipStatus === 'Self';

  return (
    <Card p={0} style={{ overflow: 'visible' }}>
      <Box className={classes.coverWrapper}>
        {profile.coverUrl && (
          <img
            src={profile.coverUrl}
            alt="Ảnh bìa"
            className={classes.coverImage}
            onClick={() => onPreviewImage(profile.coverUrl!, 'Ảnh bìa')}
          />
        )}

        {isSelf && (
          <FileButton
            onChange={(file) => void handleQuickImageUpload(file, 'cover')}
            accept="image/png,image/jpeg,image/webp,image/gif"
          >
            {(props) => (
              <Button
                {...props}
                size="xs"
                variant="default"
                leftSection={<Camera size={14} />}
                loading={quickUploading === 'cover'}
                className={classes.coverEditBtn}
              >
                Đổi ảnh bìa
              </Button>
            )}
          </FileButton>
        )}
      </Box>

      <Stack gap="md" p="lg" pt={0}>
        <Group justify="space-between" align="flex-end" wrap="wrap" gap="md">
          <Group align="flex-end" gap="md" wrap="wrap">
            <Box className={classes.avatarOverlap}>
              <UserAvatar
                src={profile.avatarUrl}
                name={profile.fullName}
                size={120}
                onClick={
                  profile.avatarUrl
                    ? () => onPreviewImage(profile.avatarUrl!, profile.fullName)
                    : undefined
                }
              />
              {isSelf && (
                <FileButton
                  onChange={(file) => void handleQuickImageUpload(file, 'avatar')}
                  accept="image/png,image/jpeg,image/webp,image/gif"
                >
                  {(props) => (
                    <ActionIcon
                      {...props}
                      size="md"
                      radius="xl"
                      variant="default"
                      loading={quickUploading === 'avatar'}
                      className={classes.avatarCameraBtn}
                      aria-label="Đổi ảnh đại diện"
                    >
                      <Camera size={14} />
                    </ActionIcon>
                  )}
                </FileButton>
              )}
            </Box>

            <Stack gap={2} pb={4}>
              <Title order={2}>{profile.fullName}</Title>
              <Text size="sm" c="dimmed">
                @{profile.username}
                {profile.relationshipStatus !== 'BlockedByMe' && (
                  <>
                    {' · '}
                    <Text span fw={600} c="var(--mantine-color-text)">
                      {profile.friendsCount}
                    </Text>{' '}
                    bạn bè
                  </>
                )}
                {!isSelf && profile.mutualFriendsCount > 0 && (
                  <> · {profile.mutualFriendsCount} bạn chung</>
                )}
              </Text>
            </Stack>
          </Group>

          <Group gap="xs">
            {profile.relationshipStatus === 'Self' && (
              <Button leftSection={<Pencil size={15} />} onClick={onOpenEditModal}>
                Chỉnh sửa trang cá nhân
              </Button>
            )}

            {profile.relationshipStatus === 'None' && (
              <Button
                leftSection={<UserPlus size={15} />}
                loading={sendRequest.isPending}
                onClick={() => sendRequest.mutate(profile.id)}
              >
                Thêm bạn bè
              </Button>
            )}

            {profile.relationshipStatus === 'PendingSent' && (
              <Button
                variant="default"
                leftSection={<X size={15} />}
                loading={cancelRequest.isPending}
                onClick={() => cancelRequest.mutate(profile.id)}
              >
                Hủy lời mời
              </Button>
            )}

            {profile.relationshipStatus === 'PendingReceived' && profile.friendshipId && (
              <>
                <Button
                  leftSection={<Check size={15} />}
                  loading={acceptRequest.isPending}
                  onClick={() =>
                    acceptRequest.mutate({
                      requestId: profile.friendshipId!,
                      userId: profile.id,
                    })
                  }
                >
                  Chấp nhận
                </Button>
                <Button
                  variant="default"
                  leftSection={<X size={15} />}
                  loading={declineRequest.isPending}
                  onClick={() =>
                    declineRequest.mutate({
                      requestId: profile.friendshipId!,
                      userId: profile.id,
                    })
                  }
                >
                  Từ chối
                </Button>
              </>
            )}

            {profile.relationshipStatus === 'Friends' && (
              <Menu position="bottom-end">
                <Menu.Target>
                  <Button variant="light" leftSection={<UserCheck size={15} />}>
                    Bạn bè
                  </Button>
                </Menu.Target>
                <Menu.Dropdown>
                  <Menu.Item
                    leftSection={<MessageCircle size={15} />}
                    onClick={() => navigate('/messages')}
                  >
                    Nhắn tin
                  </Menu.Item>
                  <Menu.Divider />
                  <Menu.Item
                    color="red"
                    leftSection={<UserMinus size={15} />}
                    onClick={openUnfriend}
                  >
                    Hủy kết bạn
                  </Menu.Item>
                </Menu.Dropdown>
              </Menu>
            )}

            {profile.relationshipStatus === 'BlockedByMe' && (
              <Button
                color="orange"
                variant="light"
                leftSection={<ShieldOff size={15} />}
                loading={unblockUser.isPending}
                onClick={() => unblockUser.mutate(profile.id)}
              >
                Bỏ chặn
              </Button>
            )}

            {!isSelf && profile.relationshipStatus !== 'BlockedByMe' && (
              <Menu position="bottom-end">
                <Menu.Target>
                  <ActionIcon variant="default" size="lg" aria-label="Tùy chọn khác">
                    <MoreHorizontal size={18} />
                  </ActionIcon>
                </Menu.Target>
                <Menu.Dropdown>
                  <Menu.Item color="red" leftSection={<Ban size={15} />} onClick={openBlock}>
                    Chặn người dùng
                  </Menu.Item>
                </Menu.Dropdown>
              </Menu>
            )}
          </Group>
        </Group>

        {profile.relationshipStatus === 'BlockedByMe' ? (
          <Alert color="orange" variant="light" icon={<Ban size={16} />}>
            Bạn đã chặn {profile.fullName}. Hãy bỏ chặn nếu muốn xem thông tin và kết nối lại.
          </Alert>
        ) : (
          profile.bio && (
            <Text size="sm" style={{ whiteSpace: 'pre-line' }}>
              {profile.bio}
            </Text>
          )
        )}
      </Stack>

      <ConfirmModal
        opened={confirmUnfriendOpened}
        onClose={closeUnfriend}
        title="Hủy kết bạn"
        message={`Bạn có chắc muốn hủy kết bạn với ${profile.fullName}?`}
        confirmLabel="Hủy kết bạn"
        loading={unfriend.isPending}
        onConfirm={() => {
          unfriend.mutate(profile.id, { onSuccess: closeUnfriend });
        }}
      />

      <ConfirmModal
        opened={confirmBlockOpened}
        onClose={closeBlock}
        title="Chặn người dùng"
        message={`Khi chặn ${profile.fullName}, hai bạn sẽ không thể tìm thấy nhau hoặc xem trang cá nhân của nhau.`}
        confirmLabel="Chặn"
        confirmColor="orange"
        loading={blockUser.isPending}
        onConfirm={() => {
          blockUser.mutate(profile.id, { onSuccess: closeBlock });
        }}
      />
    </Card>
  );
}
