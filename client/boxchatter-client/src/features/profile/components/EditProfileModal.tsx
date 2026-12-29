import '@mantine/dropzone/styles.css';
import { useEffect, useState } from 'react';
import {
  Avatar,
  Box,
  Button,
  FileButton,
  Group,
  Image,
  Modal,
  Stack,
  Text,
  Textarea,
  TextInput,
} from '@mantine/core';
import { useForm } from '@mantine/form';
import { Dropzone, IMAGE_MIME_TYPE } from '@mantine/dropzone';
import { zodResolver } from 'mantine-form-zod-resolver';
import { Camera, ImagePlus, Trash2 } from 'lucide-react';
import { useUpdateProfile, useUploadMedia } from '@/features/profile/hooks/useProfile';
import { useIsMobile } from '@/hooks/useResponsive';
import {
  editProfileSchema,
  type EditProfileFormValues,
} from '@/features/profile/schemas/profileSchemas';
import type { UserProfile } from '@/types/user';

interface EditProfileModalProps {
  opened: boolean;
  onClose: () => void;
  profile: UserProfile;
}

function EditProfileForm({
  profile,
  onClose,
}: {
  profile: UserProfile;
  onClose: () => void;
}) {
  const [avatarFile, setAvatarFile] = useState<File | null>(null);
  const [avatarPreview, setAvatarPreview] = useState<string | null>(profile.avatarUrl ?? null);
  const [coverFile, setCoverFile] = useState<File | null>(null);
  const [coverPreview, setCoverPreview] = useState<string | null>(profile.coverUrl ?? null);

  const uploadMediaMutation = useUploadMedia();
  const updateProfileMutation = useUpdateProfile(profile.id);

  const form = useForm<EditProfileFormValues>({
    mode: 'uncontrolled',
    initialValues: {
      fullName: profile.fullName,
      bio: profile.bio ?? '',
    },
    validate: zodResolver(editProfileSchema),
  });

  useEffect(() => {
    return () => {
      if (avatarPreview && avatarPreview.startsWith('blob:')) {
        URL.revokeObjectURL(avatarPreview);
      }
      if (coverPreview && coverPreview.startsWith('blob:')) {
        URL.revokeObjectURL(coverPreview);
      }
    };
  }, [avatarPreview, coverPreview]);

  const handleSelectAvatar = (file: File | null) => {
    if (!file) {
      return;
    }
    setAvatarFile(file);
    setAvatarPreview(URL.createObjectURL(file));
  };

  const handleSelectCover = (file: File | null) => {
    if (!file) {
      return;
    }
    setCoverFile(file);
    setCoverPreview(URL.createObjectURL(file));
  };

  const handleSubmit = async (values: EditProfileFormValues) => {
    let nextAvatarUrl = avatarPreview;
    let nextAvatarPublicId: string | null | undefined = undefined;
    let nextCoverUrl = coverPreview;
    let nextCoverPublicId: string | null | undefined = undefined;

    if (avatarFile) {
      const uploaded = await uploadMediaMutation.mutateAsync({
        file: avatarFile,
        category: 'avatar',
      });
      nextAvatarUrl = uploaded.url;
      nextAvatarPublicId = uploaded.publicId;
    } else if (avatarPreview === null) {
      nextAvatarUrl = null;
      nextAvatarPublicId = null;
    }

    if (coverFile) {
      const uploaded = await uploadMediaMutation.mutateAsync({
        file: coverFile,
        category: 'cover',
      });
      nextCoverUrl = uploaded.url;
      nextCoverPublicId = uploaded.publicId;
    } else if (coverPreview === null) {
      nextCoverUrl = null;
      nextCoverPublicId = null;
    }

    await updateProfileMutation.mutateAsync({
      fullName: values.fullName.trim(),
      bio: values.bio?.trim() || null,
      avatarUrl: nextAvatarUrl,
      avatarPublicId: nextAvatarPublicId,
      coverUrl: nextCoverUrl,
      coverPublicId: nextCoverPublicId,
    });

    onClose();
  };

  const isSubmitting = uploadMediaMutation.isPending || updateProfileMutation.isPending;

  return (
    <form onSubmit={form.onSubmit((values) => void handleSubmit(values))}>
      <Stack gap="md">
        <Box>
          <Group justify="space-between" mb={6}>
            <Text size="sm" fw={600}>
              Ảnh đại diện
            </Text>
            <Group gap="xs">
              <FileButton
                onChange={handleSelectAvatar}
                accept="image/png,image/jpeg,image/webp,image/gif"
              >
                {(props) => (
                  <Button {...props} size="xs" variant="light" leftSection={<Camera size={14} />}>
                    Chọn ảnh
                  </Button>
                )}
              </FileButton>
              {avatarPreview && (
                <Button
                  size="xs"
                  variant="subtle"
                  color="red"
                  leftSection={<Trash2 size={14} />}
                  onClick={() => {
                    setAvatarFile(null);
                    setAvatarPreview(null);
                  }}
                >
                  Gỡ ảnh
                </Button>
              )}
            </Group>
          </Group>
          <Group justify="center" py="xs">
            <Avatar src={avatarPreview || undefined} size={96} radius="xl" color="blue">
              {profile.fullName.slice(0, 2).toUpperCase()}
            </Avatar>
          </Group>
        </Box>

        <Box>
          <Group justify="space-between" mb={6}>
            <Text size="sm" fw={600}>
              Ảnh bìa
            </Text>
            {coverPreview && (
              <Button
                size="xs"
                variant="subtle"
                color="red"
                leftSection={<Trash2 size={14} />}
                onClick={() => {
                  setCoverFile(null);
                  setCoverPreview(null);
                }}
              >
                Gỡ ảnh bìa
              </Button>
            )}
          </Group>
          <Dropzone
            onDrop={(files) => handleSelectCover(files[0] ?? null)}
            accept={IMAGE_MIME_TYPE}
            maxSize={5 * 1024 * 1024}
            multiple={false}
            p="xs"
          >
            {coverPreview ? (
              <Image src={coverPreview} alt="Cover preview" h={140} radius="sm" fit="cover" />
            ) : (
              <Group justify="center" gap="xs" py="md">
                <ImagePlus size={20} />
                <Text size="sm" c="dimmed">
                  Kéo thả hoặc bấm để chọn ảnh bìa (tối đa 5MB)
                </Text>
              </Group>
            )}
          </Dropzone>
        </Box>

        <TextInput
          id="profile-fullname"
          name="fullName"
          label="Họ và tên"
          placeholder="Nhập họ và tên hiển thị"
          withAsterisk
          key={form.key('fullName')}
          {...form.getInputProps('fullName')}
        />

        <Textarea
          id="profile-bio"
          name="bio"
          label="Tiểu sử (Bio)"
          placeholder="Giới thiệu đôi nét về bạn..."
          minRows={3}
          maxRows={5}
          autosize
          key={form.key('bio')}
          {...form.getInputProps('bio')}
        />

        <Group justify="flex-end" mt="xs">
          <Button variant="default" onClick={onClose} disabled={isSubmitting}>
            Hủy
          </Button>
          <Button type="submit" loading={isSubmitting}>
            Lưu thay đổi
          </Button>
        </Group>
      </Stack>
    </form>
  );
}

export function EditProfileModal({ opened, onClose, profile }: EditProfileModalProps) {
  const isMobile = useIsMobile();

  return (
    <Modal
      opened={opened}
      onClose={onClose}
      title="Chỉnh sửa trang cá nhân"
      size="lg"
      fullScreen={isMobile}
    >
      {opened && <EditProfileForm key={profile.id} profile={profile} onClose={onClose} />}
    </Modal>
  );
}
