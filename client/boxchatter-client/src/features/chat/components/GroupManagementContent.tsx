import { useState } from 'react';
import {
  ActionIcon,
  Badge,
  Box,
  Button,
  Group,
  MultiSelect,
  Stack,
  Text,
  TextInput,
  Tooltip,
} from '@mantine/core';
import { useForm } from '@mantine/form';
import { zodResolver } from 'mantine-form-zod-resolver';
import { LogOut, Pencil, UserMinus, UserPlus } from 'lucide-react';
import { ConfirmModal } from '@/components/ui/ConfirmModal';
import { UserAvatar } from '@/components/ui/UserAvatar';
import {
  useAddParticipants,
  useRemoveParticipant,
  useUpdateGroup,
} from '@/features/chat/hooks/useChat';
import { updateGroupSchema } from '@/features/chat/schemas/chatSchemas';
import { useFriends } from '@/features/friends/hooks/useFriends';
import { useChatStore } from '@/stores/useChatStore';
import type { ConversationItem, ConversationParticipant } from '@/types/chat';

interface GroupManagementContentProps {
  conversation: ConversationItem;
  currentUserId: string;
  onLeftGroup?: () => void;
}

export function GroupManagementContent({
  conversation,
  currentUserId,
  onLeftGroup,
}: GroupManagementContentProps) {
  const [editingName, setEditingName] = useState(false);
  const [addingMembers, setAddingMembers] = useState(false);
  const [selectedFriendIds, setSelectedFriendIds] = useState<string[]>([]);
  const [confirmTarget, setConfirmTarget] = useState<
    { type: 'leave' } | { type: 'kick'; participant: ConversationParticipant } | null
  >(null);

  const onlineUserIds = useChatStore((state) => state.onlineUserIds);
  const { data: friends = [] } = useFriends();
  const updateGroupMutation = useUpdateGroup();
  const addParticipantsMutation = useAddParticipants();
  const removeParticipantMutation = useRemoveParticipant();

  const myParticipant = conversation.participants.find((p) => p.userId === currentUserId);
  const isAdmin = myParticipant?.role === 'Admin';

  const form = useForm({
    initialValues: {
      name: conversation.name ?? conversation.displayName,
    },
    validate: zodResolver(updateGroupSchema),
  });

  const existingMemberIds = new Set(conversation.participants.map((p) => p.userId));
  const friendOptions = friends
    .filter((f) => !existingMemberIds.has(f.id))
    .map((f) => ({
      value: f.id,
      label: `${f.fullName} (@${f.username})`,
    }));

  const handleRenameSubmit = form.onSubmit(async (values) => {
    await updateGroupMutation.mutateAsync({
      conversationId: conversation.id,
      payload: {
        name: values.name.trim(),
        avatarUrl: conversation.avatarUrl,
      },
    });
    setEditingName(false);
  });

  const handleAddMembers = async () => {
    if (selectedFriendIds.length === 0) {
      return;
    }
    await addParticipantsMutation.mutateAsync({
      conversationId: conversation.id,
      userIds: selectedFriendIds,
    });
    setSelectedFriendIds([]);
    setAddingMembers(false);
  };

  const handleConfirmRemove = async () => {
    if (!confirmTarget) {
      return;
    }
    const targetId =
      confirmTarget.type === 'leave' ? currentUserId : confirmTarget.participant.userId;

    await removeParticipantMutation.mutateAsync({
      conversationId: conversation.id,
      userId: targetId,
    });

    const wasLeave = confirmTarget.type === 'leave';
    setConfirmTarget(null);
    if (wasLeave) {
      onLeftGroup?.();
    }
  };

  return (
    <Stack gap="sm">
      {isAdmin && (
        <Group justify="space-between">
          <Button
            size="xs"
            variant="light"
            leftSection={<Pencil size={13} />}
            onClick={() => {
              form.setFieldValue('name', conversation.name ?? conversation.displayName);
              setEditingName((prev) => !prev);
            }}
          >
            Đổi tên nhóm
          </Button>
          <Button
            size="xs"
            variant="light"
            leftSection={<UserPlus size={13} />}
            onClick={() => setAddingMembers((prev) => !prev)}
          >
            Thêm thành viên
          </Button>
        </Group>
      )}

      {editingName && isAdmin && (
        <form onSubmit={handleRenameSubmit}>
          <Group gap="xs" align="flex-start">
            <TextInput
              id="group-rename-input"
              name="groupName"
              flex={1}
              size="xs"
              placeholder="Tên nhóm mới..."
              {...form.getInputProps('name')}
            />
            <Button type="submit" size="xs" loading={updateGroupMutation.isPending}>
              Lưu
            </Button>
          </Group>
        </form>
      )}

      {addingMembers && isAdmin && (
        <Stack gap="xs">
          <MultiSelect
            id="group-add-members"
            name="groupAddMembers"
            size="xs"
            placeholder="Chọn bạn bè để thêm..."
            searchable
            data={friendOptions}
            value={selectedFriendIds}
            onChange={setSelectedFriendIds}
            nothingFoundMessage="Không còn bạn bè khả dụng"
          />
          <Group justify="flex-end" gap="xs">
            <Button size="xs" variant="default" onClick={() => setAddingMembers(false)}>
              Hủy
            </Button>
            <Button
              size="xs"
              disabled={selectedFriendIds.length === 0}
              loading={addParticipantsMutation.isPending}
              onClick={() => void handleAddMembers()}
            >
              Thêm ({selectedFriendIds.length})
            </Button>
          </Group>
        </Stack>
      )}

      <Stack gap="xs">
        {conversation.participants.map((participant) => {
          const isOnline = onlineUserIds.has(participant.userId) || participant.isOnline;
          const isSelf = participant.userId === currentUserId;
          return (
            <Group key={participant.userId} justify="space-between" wrap="nowrap">
              <Group gap="xs" wrap="nowrap" style={{ minWidth: 0 }}>
                <UserAvatar
                  src={participant.avatarUrl}
                  name={participant.fullName}
                  size={32}
                  showStatus
                  isOnline={isOnline}
                />
                <Box style={{ minWidth: 0 }}>
                  <Group gap={6} wrap="wrap">
                    <Text size="xs" fw={600} truncate>
                      {participant.fullName}
                      {isSelf ? ' (Bạn)' : ''}
                    </Text>
                    {participant.role === 'Admin' && (
                      <Badge size="xs" variant="light" style={{ flexShrink: 0 }}>
                        Admin
                      </Badge>
                    )}
                  </Group>
                  <Text size="xs" c="dimmed" truncate>
                    @{participant.username}
                  </Text>
                </Box>
              </Group>

              {isAdmin && !isSelf && (
                <Tooltip label="Xóa khỏi nhóm">
                  <ActionIcon
                    size="sm"
                    variant="subtle"
                    color="red"
                    onClick={() => setConfirmTarget({ type: 'kick', participant })}
                    aria-label={`Xóa ${participant.fullName} khỏi nhóm`}
                  >
                    <UserMinus size={14} />
                  </ActionIcon>
                </Tooltip>
              )}
            </Group>
          );
        })}
      </Stack>

      <Button
        color="red"
        variant="light"
        size="xs"
        leftSection={<LogOut size={14} />}
        onClick={() => setConfirmTarget({ type: 'leave' })}
      >
        Rời khỏi nhóm
      </Button>

      <ConfirmModal
        opened={Boolean(confirmTarget)}
        onClose={() => setConfirmTarget(null)}
        title={confirmTarget?.type === 'leave' ? 'Rời khỏi nhóm?' : 'Xóa thành viên?'}
        message={
          confirmTarget?.type === 'leave'
            ? 'Bạn sẽ không còn nhận được tin nhắn mới từ nhóm này nữa.'
            : `Bạn có chắc muốn xóa ${confirmTarget?.participant.fullName} khỏi nhóm?`
        }
        confirmLabel={confirmTarget?.type === 'leave' ? 'Rời nhóm' : 'Xóa'}
        confirmColor="red"
        loading={removeParticipantMutation.isPending}
        onConfirm={() => void handleConfirmRemove()}
      />
    </Stack>
  );
}
