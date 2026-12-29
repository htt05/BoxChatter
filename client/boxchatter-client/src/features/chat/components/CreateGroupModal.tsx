import { useEffect, useState } from 'react';
import { Button, FileButton, Group, Modal, MultiSelect, Stack, Text, TextInput } from '@mantine/core';
import { useForm } from '@mantine/form';
import { notifications } from '@mantine/notifications';
import { zodResolver } from 'mantine-form-zod-resolver';
import { Upload, Users } from 'lucide-react';
import { mediaApi } from '@/api/mediaApi';
import { UserAvatar } from '@/components/ui/UserAvatar';
import { useCreateGroup } from '@/features/chat/hooks/useChat';
import { createGroupSchema } from '@/features/chat/schemas/chatSchemas';
import { useFriends } from '@/features/friends/hooks/useFriends';
import { useIsMobile } from '@/hooks/useResponsive';
import { extractApiErrorMessage } from '@/utils/errorMessage';
import {
  compressImageForUpload,
  IMAGE_COMPRESSION_PRESETS,
} from '@/utils/imageCompression';

interface CreateGroupModalProps {
  opened: boolean;
  onClose: () => void;
  onCreated: (conversationId: string) => void;
}

export function CreateGroupModal({ opened, onClose, onCreated }: CreateGroupModalProps) {
  const isMobile = useIsMobile();
  const { data: friends = [] } = useFriends();
  const createGroupMutation = useCreateGroup();
  const [avatarFile, setAvatarFile] = useState<File | null>(null);
  const [avatarPreviewUrl, setAvatarPreviewUrl] = useState<string | null>(null);
  const [isUploadingAvatar, setIsUploadingAvatar] = useState(false);

  const form = useForm({
    initialValues: {
      name: '',
      participantIds: [] as string[],
    },
    validate: zodResolver(createGroupSchema),
  });

  useEffect(() => {
    return () => {
      if (avatarPreviewUrl && avatarPreviewUrl.startsWith('blob:')) {
        URL.revokeObjectURL(avatarPreviewUrl);
      }
    };
  }, [avatarPreviewUrl]);

  const friendOptions = friends.map((friend) => ({
    value: friend.id,
    label: `${friend.fullName} (@${friend.username})`,
  }));

  const clearAvatarSelection = () => {
    setAvatarFile(null);
    setAvatarPreviewUrl((prev) => {
      if (prev && prev.startsWith('blob:')) {
        URL.revokeObjectURL(prev);
      }
      return null;
    });
  };

  const handleAvatarSelected = (file: File | null) => {
    if (!file) {
      return;
    }
    setAvatarFile(file);
    setAvatarPreviewUrl((prev) => {
      if (prev && prev.startsWith('blob:')) {
        URL.revokeObjectURL(prev);
      }
      return URL.createObjectURL(file);
    });
  };

  const handleSubmit = form.onSubmit(async (values) => {
    let avatarUrl: string | null = null;
    let avatarPublicId: string | null = null;

    if (avatarFile) {
      setIsUploadingAvatar(true);
      try {
        const preparedFile = await compressImageForUpload(
          avatarFile,
          IMAGE_COMPRESSION_PRESETS.groupAvatar,
        );
        const uploaded = await mediaApi.upload(preparedFile, 'chat');
        avatarUrl = uploaded.url;
        avatarPublicId = uploaded.publicId;
      } catch (error) {
        notifications.show({
          title: 'Tải ảnh thất bại',
          message: extractApiErrorMessage(error, 'Không thể tải ảnh đại diện nhóm.'),
          color: 'red',
        });
        setIsUploadingAvatar(false);
        return;
      } finally {
        setIsUploadingAvatar(false);
      }
    }

    const created = await createGroupMutation.mutateAsync({
      name: values.name.trim(),
      participantIds: values.participantIds,
      avatarUrl,
      avatarPublicId,
    });
    form.reset();
    clearAvatarSelection();
    onCreated(created.id);
    onClose();
  });

  const handleClose = () => {
    if (isUploadingAvatar || createGroupMutation.isPending) {
      return;
    }
    onClose();
  };

  return (
    <Modal
      opened={opened}
      onClose={handleClose}
      title="Tạo nhóm chat mới"
      size="md"
      fullScreen={isMobile}
    >
      <form onSubmit={handleSubmit}>
        <Stack gap="md">
          <Group gap="md" align="center">
            <UserAvatar
              src={avatarPreviewUrl}
              name={form.values.name || 'Nhóm'}
              size={54}
            />
            <Stack gap={4}>
              <FileButton
                onChange={handleAvatarSelected}
                accept="image/png,image/jpeg,image/webp"
              >
                {(props) => (
                  <Button
                    {...props}
                    size="xs"
                    variant="default"
                    leftSection={<Upload size={14} />}
                    loading={isUploadingAvatar}
                  >
                    Chọn ảnh đại diện nhóm
                  </Button>
                )}
              </FileButton>
              <Text size="xs" c="dimmed">
                Tùy chọn · JPG, PNG hoặc WebP
              </Text>
            </Stack>
          </Group>

          <TextInput
            id="create-group-name"
            name="groupName"
            label="Tên nhóm"
            placeholder="Ví dụ: Team BOXCHATTER"
            required
            {...form.getInputProps('name')}
          />

          <MultiSelect
            id="create-group-participants"
            name="groupParticipants"
            label="Chọn thành viên (tối thiểu 2 bạn bè)"
            placeholder="Tìm và chọn bạn bè..."
            searchable
            required
            maxDropdownHeight={180}
            comboboxProps={{ position: 'top', middlewares: { flip: true, shift: true }, shadow: 'md' }}
            data={friendOptions}
            nothingFoundMessage="Không tìm thấy bạn bè"
            {...form.getInputProps('participantIds')}
          />

          <Group justify="flex-end" mt="xs">
            <Button variant="default" onClick={handleClose} disabled={isUploadingAvatar || createGroupMutation.isPending}>
              Hủy
            </Button>
            <Button
              type="submit"
              leftSection={<Users size={15} />}
              loading={isUploadingAvatar || createGroupMutation.isPending}
            >
              Tạo nhóm
            </Button>
          </Group>
        </Stack>
      </form>
    </Modal>
  );
}
