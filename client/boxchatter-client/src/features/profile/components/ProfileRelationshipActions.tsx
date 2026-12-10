import { ActionIcon, Button, Flex, Menu } from '@mantine/core';
import { useDisclosure } from '@mantine/hooks';
import {
  Ban,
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
import { useOpenDirectChat } from '@/features/chat/hooks/useChat';
import {
  useAcceptFriendRequest,
  useBlockUser,
  useCancelFriendRequest,
  useDeclineFriendRequest,
  useSendFriendRequest,
  useUnblockUser,
  useUnfriend,
} from '@/features/friends/hooks/useFriends';
import { useIsMobile } from '@/hooks/useResponsive';
import { useChatStore } from '@/stores/useChatStore';
import type { UserProfile } from '@/types/user';

interface ProfileRelationshipActionsProps {
  profile: UserProfile;
  onOpenEditModal: () => void;
}

export function ProfileRelationshipActions({
  profile,
  onOpenEditModal,
}: ProfileRelationshipActionsProps) {
  const navigate = useNavigate();
  const isMobile = useIsMobile();
  const openDirectMutation = useOpenDirectChat();
  const openWindow = useChatStore((state) => state.openWindow);
  const [confirmUnfriendOpened, { open: openUnfriend, close: closeUnfriend }] = useDisclosure(false);
  const [confirmBlockOpened, { open: openBlock, close: closeBlock }] = useDisclosure(false);

  const sendRequest = useSendFriendRequest();
  const cancelRequest = useCancelFriendRequest();
  const acceptRequest = useAcceptFriendRequest();
  const declineRequest = useDeclineFriendRequest();
  const unfriend = useUnfriend();
  const blockUser = useBlockUser();
  const unblockUser = useUnblockUser();

  const isSelf = profile.relationshipStatus === 'Self';

  return (
    <>
      <Flex gap="xs" wrap="wrap" justify={{ base: 'center', sm: 'flex-end' }}>
        {isSelf && (
          <Button leftSection={<Pencil size={15} />} mih={{ base: 40, sm: 36 }} onClick={onOpenEditModal}>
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
                onClick={() => {
                  void openDirectMutation.mutateAsync(profile.id).then((conv) => {
                    if (isMobile) {
                      navigate(`/messages?conv=${conv.id}`);
                    } else {
                      openWindow(conv.id);
                    }
                  });
                }}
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
              <ActionIcon variant="default" size={isMobile ? 40 : 'lg'} aria-label="Tùy chọn khác">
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
      </Flex>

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
    </>
  );
}
