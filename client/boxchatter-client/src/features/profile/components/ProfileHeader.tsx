import { useState } from 'react';
import {
  ActionIcon,
  Alert,
  Box,
  Button,
  Card,
  FileButton,
  Flex,
  Stack,
  Text,
  Title,
} from '@mantine/core';
import { Ban, Camera } from 'lucide-react';
import { UserAvatar } from '@/components/ui/UserAvatar';
import classes from '@/features/profile/components/Profile.module.css';
import { ProfileRelationshipActions } from '@/features/profile/components/ProfileRelationshipActions';
import { useUpdateProfile, useUploadMedia } from '@/features/profile/hooks/useProfile';
import { useIsCompact, useIsMobile } from '@/hooks/useResponsive';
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
  const isMobile = useIsMobile();
  const isCompact = useIsCompact();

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
  const avatarSize = isMobile ? 88 : isCompact ? 116 : 140;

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
                mih={{ base: 40, sm: 30 }}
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

      <Stack gap="md" p={{ base: 'md', sm: 'lg' }} pt={0}>
        <Flex
          direction={{ base: 'column', sm: 'row' }}
          justify="space-between"
          align={{ base: 'center', sm: 'flex-end' }}
          gap="md"
        >
          <Flex
            direction={{ base: 'column', sm: 'row' }}
            align={{ base: 'center', sm: 'flex-end' }}
            gap={{ base: 'xs', sm: 'md' }}
            style={{ minWidth: 0, maxWidth: '100%' }}
          >
            <Box className={classes.avatarOverlap}>
              <UserAvatar
                src={profile.avatarUrl}
                name={profile.fullName}
                size={avatarSize}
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

            <Stack
              gap={2}
              pb={{ base: 0, sm: 4 }}
              align={isMobile ? 'center' : 'flex-start'}
              ta={isMobile ? 'center' : 'left'}
              style={{ minWidth: 0, maxWidth: '100%' }}
            >
              <Title order={2} style={{ overflowWrap: 'anywhere' }}>
                {profile.fullName}
              </Title>
              <Text size="sm" c="dimmed" style={{ overflowWrap: 'anywhere' }}>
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
          </Flex>

          <ProfileRelationshipActions profile={profile} onOpenEditModal={onOpenEditModal} />
        </Flex>

        {profile.relationshipStatus === 'BlockedByMe' ? (
          <Alert color="orange" variant="light" icon={<Ban size={16} />}>
            Bạn đã chặn {profile.fullName}. Hãy bỏ chặn nếu muốn xem thông tin và kết nối lại.
          </Alert>
        ) : (
          profile.bio && (
            <Text
              size="sm"
              ta={isMobile ? 'center' : 'left'}
              style={{ whiteSpace: 'pre-line', overflowWrap: 'anywhere' }}
            >
              {profile.bio}
            </Text>
          )
        )}
      </Stack>
    </Card>
  );
}
