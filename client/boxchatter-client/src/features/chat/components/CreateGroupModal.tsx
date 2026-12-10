import { useState } from 'react';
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

interface CreateGroupModalProps {
  opened: boolean;
  onClose: () => void;
  onCreated: (conversationId: string) => void;
}

export function CreateGroupModal({ opened, onClose, onCreated }: CreateGroupModalProps) {
  const isMobile = useIsMobile();
  const { data: friends = [] } = useFriends();
  const createGroupMutation = useCreateGroup();
  const [avatarUrl, setAvatarUrl] = useState<string | null>(null);
  const [avatarPublicId, setAvatarPublicId] = useState<string | null>(null);
  const [isUploadingAvatar, setIsUploadingAvatar] = useState(false);

  const form = useForm({
    initialValues: {
      name: '',
      participantIds: [] as string[],
    },
    validate: zodResolver(createGroupSchema),
  });

  const friendOptions = friends.map((friend) => ({
    value: friend.id,
    label: `${friend.fullName} (@${friend.username})`,
  }));

  const handleAvatarUpload = async (file: File | null) => {
    if (!file) {
      return;
    }
    setIsUploadingAvatar(true);
    try {
      const uploaded = await mediaApi.upload(file, 'chat');
      setAvatarUrl(uploaded.url);
      setAvatarPublicId(uploaded.publicId);
    } catch (error) {
      notifications.show({
        title: 'Tải ảnh thất bại',
        message: extractApiErrorMessage(error, 'Không thể tải ảnh đại diện nhóm.'),
        color: 'red',
      });
    } finally {
      setIsUploadingAvatar(false);
    }
  };

  const handleSubmit = form.onSubmit(async (values) => {
    const created = await createGroupMutation.mutateAsync({
      name: values.name.trim(),
      participantIds: values.participantIds,
      avatarUrl,
      avatarPublicId,
    });
    form.reset();
    setAvatarUrl(null);
    setAvatarPublicId(null);
    onCreated(created.id);
    onClose();
  });

  return (
    <Modal
      opened={opened}
      onClose={onClose}
      title="Tạo nhóm chat mới"
      size="md"
      fullScreen={isMobile}
    >
      <form onSubmit={handleSubmit}>
        <Stack gap="md">
          <Group gap="md" align="center">
            <UserAvatar
              src={avatarUrl}
              name={form.values.name || 'Nhóm'}
              size={54}
            />
            <Stack gap={4}>
              <FileButton
                onChange={(file) => void handleAvatarUpload(file)}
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
            <Button variant="default" onClick={onClose}>
              Hủy
            </Button>
            <Button
              type="submit"
              leftSection={<Users size={15} />}
              loading={createGroupMutation.isPending}
            >
              Tạo nhóm
            </Button>
          </Group>
        </Stack>
      </form>
    </Modal>
  );
}
