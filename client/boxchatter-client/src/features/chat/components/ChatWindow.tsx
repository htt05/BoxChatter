import { type CSSProperties, useCallback, useEffect, useMemo, useState } from 'react';
import { Box, Center, Loader, Text } from '@mantine/core';
import { useDisclosure } from '@mantine/hooks';
import { useQuery } from '@tanstack/react-query';
import { chatApi } from '@/api/chatApi';
import { ChatHeader } from '@/features/chat/components/ChatHeader';
import { ChatInput } from '@/features/chat/components/ChatInput';
import { GroupManagementDrawer } from '@/features/chat/components/GroupManagementDrawer';
import { MessageList } from '@/features/chat/components/MessageList';
import {
  useConversations,
  useDeleteMessage,
  useMarkAsRead,
  useMessages,
  useSendMessage,
} from '@/features/chat/hooks/useChat';
import { dismissConversationNotice } from '@/features/notifications/hooks/useMessageNotifier';
import { invokeJoinConversation } from '@/hooks/useSignalR';
import { useAuthStore } from '@/stores/useAuthStore';
import { DEFAULT_CHAT_THEME, useChatStore } from '@/stores/useChatStore';
import type { MessageItem } from '@/types/chat';

interface ChatWindowProps {
  conversationId: string;
  variant: 'page' | 'popup';
  infoPanelOpen?: boolean;
  onToggleInfoPanel?: () => void;
  onMobileBack?: () => void;
}

const EMPTY_TYPING_USERS: string[] = [];

export function ChatWindow({
  conversationId,
  variant,
  infoPanelOpen = false,
  onToggleInfoPanel,
  onMobileBack,
}: ChatWindowProps) {
  const currentUserId = useAuthStore((state) => state.user?.id ?? '');
  const localThemeColor = useChatStore(
    (state) => state.themeColors[conversationId],
  );
  const minimizeWindow = useChatStore((state) => state.minimizeWindow);
  const closeWindow = useChatStore((state) => state.closeWindow);
  const isAiStreaming = useChatStore((state) =>
    Boolean(state.aiStreams[conversationId]?.isStreaming),
  );
  const clearAiStreamError = useChatStore((state) => state.clearAiStreamError);
  const isSignalRConnected = useChatStore((state) => state.isSignalRConnected);

  const [groupDrawerOpened, { open: openGroupDrawer, close: closeGroupDrawer }] =
    useDisclosure(false);
  const [replyState, setReplyState] = useState<{ conversationId: string; message: MessageItem } | null>(
    null,
  );
  const replyingToMessage = replyState?.conversationId === conversationId ? replyState.message : null;

  const { data: conversations = [] } = useConversations();

  useEffect(() => {
    dismissConversationNotice(conversationId);
  }, [conversationId]);

  useEffect(() => {
    if (conversationId && isSignalRConnected) {
      void invokeJoinConversation(conversationId);
    }
  }, [conversationId, isSignalRConnected]);
  const cachedConversation = conversations.find((c) => c.id === conversationId);

  const { data: fallbackConversation, isLoading: isConvLoading } = useQuery({
    queryKey: ['conversation', conversationId],
    queryFn: () => chatApi.getConversationById(conversationId),
    enabled: !cachedConversation && Boolean(conversationId),
  });

  const conversation = cachedConversation ?? fallbackConversation;
  const themeColor = conversation?.themeColor ?? localThemeColor ?? DEFAULT_CHAT_THEME;

  const {
    data: messagesData,
    isLoading: isMessagesLoading,
    fetchNextPage,
    hasNextPage,
    isFetchingNextPage,
  } = useMessages(conversationId);

  const sendMessageMutation = useSendMessage(conversationId);
  const deleteMessageMutation = useDeleteMessage(conversationId);
  const markAsReadMutation = useMarkAsRead();
  const { mutate: deleteMessage } = deleteMessageMutation;
  const { mutate: markAsRead } = markAsReadMutation;

  const messages = useMemo(
    () => messagesData?.pages.flatMap((page) => page.items) ?? [],
    [messagesData],
  );

  const handleRecallMessage = useCallback(
    (messageId: string) => {
      deleteMessage(messageId);
    },
    [deleteMessage],
  );

  const handleReplyMessage = useCallback(
    (message: MessageItem) => {
      setReplyState({ conversationId, message });
    },
    [conversationId],
  );

  const handleMarkAsRead = useCallback(
    (messageId: string) => {
      markAsRead({ conversationId, messageId });
    },
    [conversationId, markAsRead],
  );

  const typingUserIds = useChatStore(
    (state) => state.typingUsers[conversationId] ?? EMPTY_TYPING_USERS,
  );

  if (!conversation) {
    return (
      <Center flex={1} h="100%">
        {isConvLoading ? (
          <Loader size="sm" />
        ) : (
          <Text size="sm" c="dimmed">
            Không tìm thấy cuộc trò chuyện
          </Text>
        )}
      </Center>
    );
  }

  const isBlockedDirect = conversation.type === 'Direct' && Boolean(conversation.isBlocked);
  const isAiConversation = Boolean(
    conversation.isBot || conversation.participants.some((p) => p.isBot),
  );
  const blockedMessage = isBlockedDirect
    ? conversation.blockedByMe
      ? 'Bạn đã chặn người dùng này. Hãy bỏ chặn để tiếp tục nhắn tin.'
      : 'Bạn không thể gửi tin nhắn vào cuộc trò chuyện này.'
    : undefined;

  return (
    <Box
      style={
        {
          display: 'flex',
          flexDirection: 'column',
          flex: 1,
          minHeight: 0,
          height: '100%',
          '--chat-theme': themeColor,
        } as CSSProperties
      }
    >
      <ChatHeader
        conversation={conversation}
        currentUserId={currentUserId}
        variant={variant}
        infoPanelOpen={infoPanelOpen}
        onToggleInfoPanel={onToggleInfoPanel}
        onOpenGroupDrawer={conversation.type === 'Group' ? openGroupDrawer : undefined}
        onMinimize={variant === 'popup' ? () => minimizeWindow(conversationId) : undefined}
        onClose={variant === 'popup' ? () => closeWindow(conversationId) : undefined}
        onMobileBack={onMobileBack}
      />

      <MessageList
        key={`messages-${conversationId}`}
        conversation={conversation}
        messages={messages}
        currentUserId={currentUserId}
        typingUserIds={typingUserIds}
        isLoading={isMessagesLoading}
        isFetchingNextPage={isFetchingNextPage}
        hasNextPage={Boolean(hasNextPage)}
        onFetchNextPage={() => void fetchNextPage()}
        onRecallMessage={handleRecallMessage}
        onReplyMessage={handleReplyMessage}
        recallingMessageId={
          deleteMessageMutation.isPending ? deleteMessageMutation.variables : null
        }
        onMarkAsRead={handleMarkAsRead}
      />

      <ChatInput
        key={`input-${conversationId}`}
        conversationId={conversationId}
        disabled={isBlockedDirect}
        blockedMessage={blockedMessage}
        isAiConversation={isAiConversation}
        isAiStreaming={isAiStreaming}
        isSending={sendMessageMutation.isPending}
        replyingTo={replyingToMessage}
        onCancelReply={() => setReplyState(null)}
        onRestoreReply={(message) =>
          setReplyState((prev) => prev ?? { conversationId, message })
        }
        onSend={async (payload) => {
          if (isAiConversation) {
            clearAiStreamError(conversationId);
          }
          await sendMessageMutation.mutateAsync(payload);
        }}
      />

      {conversation.type === 'Group' && (
        <GroupManagementDrawer
          opened={groupDrawerOpened}
          onClose={closeGroupDrawer}
          conversation={conversation}
          currentUserId={currentUserId}
        />
      )}
    </Box>
  );
}
