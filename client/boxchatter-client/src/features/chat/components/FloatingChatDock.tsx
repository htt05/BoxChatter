import { ActionIcon, Badge, Box, Indicator, Tooltip } from '@mantine/core';
import { MessageCircle, X } from 'lucide-react';
import { useLocation, useNavigate } from 'react-router-dom';
import { UserAvatar } from '@/components/ui/UserAvatar';
import classes from '@/features/chat/components/Chat.module.css';
import { ChatWindow } from '@/features/chat/components/ChatWindow';
import { useConversations } from '@/features/chat/hooks/useChat';
import { useAuthStore } from '@/stores/useAuthStore';
import { useChatStore } from '@/stores/useChatStore';

export function FloatingChatDock() {
  const location = useLocation();
  const navigate = useNavigate();
  const currentUserId = useAuthStore((state) => state.user?.id ?? '');
  const openWindows = useChatStore((state) => state.openWindows);
  const minimizedWindows = useChatStore((state) => state.minimizedWindows);
  const restoreWindow = useChatStore((state) => state.restoreWindow);
  const closeWindow = useChatStore((state) => state.closeWindow);
  const onlineUserIds = useChatStore((state) => state.onlineUserIds);

  const { data: conversations = [] } = useConversations();
  const totalUnreadCount = conversations.reduce((sum, conv) => sum + conv.unreadCount, 0);

  if (location.pathname.startsWith('/messages')) {
    return null;
  }

  return (
    <>
      <Box className={classes.mobileChatFab} hiddenFrom="md">
        <Tooltip label="Mở tin nhắn" position="left">
          <Indicator
            disabled={totalUnreadCount === 0}
            label={totalUnreadCount > 99 ? '99+' : totalUnreadCount}
            size={18}
            color="red"
          >
            <ActionIcon
              size={50}
              radius="xl"
              variant="filled"
              color="blue"
              style={{ boxShadow: 'var(--mantine-shadow-md)' }}
              onClick={() => navigate('/messages')}
              aria-label="Mở trang tin nhắn"
            >
              <MessageCircle size={22} />
            </ActionIcon>
          </Indicator>
        </Tooltip>
      </Box>

      {(openWindows.length > 0 || minimizedWindows.length > 0) && (
        <Box className={classes.floatingDock} visibleFrom="md">
      {openWindows.map((conversationId) => (
        <Box key={conversationId} className={classes.popupWindow}>
          <ChatWindow conversationId={conversationId} variant="popup" />
        </Box>
      ))}

      {minimizedWindows.length > 0 && (
        <Box className={classes.minimizedColumn}>
          {minimizedWindows.map((conversationId) => {
            const conv = conversations.find((c) => c.id === conversationId);
            const displayName = conv?.displayName ?? 'Cuộc trò chuyện';
            const counterpart =
              conv?.type === 'Direct'
                ? conv.participants.find((p) => p.userId !== currentUserId)
                : null;
            const isOnline =
              counterpart && !conv?.isBlocked
                ? onlineUserIds.has(counterpart.userId) || Boolean(conv?.isOnline)
                : false;
            const unreadCount = conv?.unreadCount ?? 0;

            return (
              <Box key={conversationId} className={classes.minimizedBubbleWrap}>
                <Tooltip label={displayName} position="left">
                  <Box
                    style={{ cursor: 'pointer' }}
                    onClick={() => restoreWindow(conversationId)}
                  >
                    <Indicator
                      disabled={unreadCount === 0}
                      label={
                        <Badge size="xs" color="red" variant="filled" circle>
                          {unreadCount > 9 ? '9+' : unreadCount}
                        </Badge>
                      }
                      size={16}
                      position="top-start"
                    >
                      <UserAvatar
                        src={conv?.displayAvatar}
                        name={displayName}
                        size={46}
                        showStatus={conv?.type === 'Direct' && !conv?.isBlocked}
                        isOnline={isOnline}
                      />
                    </Indicator>
                  </Box>
                </Tooltip>

                <ActionIcon
                  className={classes.minimizedCloseBtn}
                  size="xs"
                  radius="xl"
                  variant="filled"
                  color="dark"
                  onClick={() => closeWindow(conversationId)}
                  aria-label={`Đóng ${displayName}`}
                >
                  <X size={10} />
                </ActionIcon>
              </Box>
            );
          })}
        </Box>
      )}
        </Box>
      )}
    </>
  );
}
