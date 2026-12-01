import { useState } from 'react';
import {
  ActionIcon,
  Alert,
  Box,
  Button,
  Card,
  FileButton,
  Group,
  Stack,
  Text,
  Title,
} from '@mantine/core';
import { Ban, Camera } from 'lucide-react';
import { UserAvatar } from '@/components/ui/UserAvatar';
import { ProfileRelationshipActions } from '@/features/profile/components/ProfileRelationshipActions';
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
  const [quickUploading, setQuickUploading] = useState<'avatar' | 'cover' | null>(null);

  const uploadMedia = useUploadMedia();
  const updateProfile = useUpdateProfile(profile.id);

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

          <ProfileRelationshipActions profile={profile} onOpenEditModal={onOpenEditModal} />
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
    </Card>
  );
}
