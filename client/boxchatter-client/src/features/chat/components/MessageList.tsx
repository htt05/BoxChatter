import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react';
import { Badge, Box, Button, Center, Group, Loader, Stack, Text } from '@mantine/core';
import { useIntersection } from '@mantine/hooks';
import { ArrowDown, Sparkles } from 'lucide-react';
import { UserAvatar } from '@/components/ui/UserAvatar';
import classes from '@/features/chat/components/Chat.module.css';
import { MarkdownMessage } from '@/features/chat/components/MarkdownMessage';
import { MessageBubble } from '@/features/chat/components/MessageBubble';
import { ImageLightboxModal } from '@/features/profile/components/ImageLightboxModal';
import { useChatStore } from '@/stores/useChatStore';
import type { ConversationItem, MessageItem } from '@/types/chat';

interface MessageListProps {
  conversation: ConversationItem;
  messages: MessageItem[];
  currentUserId: string;
  typingUserIds: string[];
  isLoading: boolean;
  isFetchingNextPage: boolean;
  hasNextPage: boolean;
  onFetchNextPage: () => void;
  onRecallMessage: (messageId: string) => void;
  recallingMessageId?: string | null;
  onMarkAsRead: (messageId: string) => void;
}

export function MessageList({
  conversation,
  messages,
  currentUserId,
  typingUserIds,
  isLoading,
  isFetchingNextPage,
  hasNextPage,
  onFetchNextPage,
  onRecallMessage,
  recallingMessageId,
  onMarkAsRead,
}: MessageListProps) {
  const viewportRef = useRef<HTMLDivElement | null>(null);
  const [viewportEl, setViewportEl] = useState<HTMLDivElement | null>(null);
  const prevScrollHeightRef = useRef<number | null>(null);
  const prevBottomMsgIdRef = useRef<string | null>(null);
  const initialScrolledRef = useRef(false);
  const isNearBottomRef = useRef(true);
  const lastMarkedMsgIdRef = useRef<string | null>(null);

  const [isAtBottom, setIsAtBottom] = useState(true);
  const [lightboxImage, setLightboxImage] = useState<{ url: string; title?: string } | null>(null);
  const aiStream = useChatStore((state) => state.aiStreams[conversation.id]);
  const botParticipant = useMemo(
    () => conversation.participants.find((p) => p.isBot),
    [conversation.participants],
  );

  const setViewportNode = useCallback((node: HTMLDivElement | null) => {
    viewportRef.current = node;
    setViewportEl(node);
  }, []);

  const { ref: topSentinelRef, entry: topEntry } = useIntersection({
    root: viewportEl,
    threshold: 0.1,
  });

  // Sort ascending (oldest top -> newest bottom)
  const orderedMessages = useMemo(() => {
    return [...messages].reverse();
  }, [messages]);

  const seenMap = useMemo(() => {
    const map = new Map<string, ConversationItem['participants']>();
    for (const participant of conversation.participants) {
      if (participant.userId === currentUserId || !participant.lastReadMessageId) {
        continue;
      }
      const list = map.get(participant.lastReadMessageId) ?? [];
      list.push(participant);
      map.set(participant.lastReadMessageId, list);
    }
    return map;
  }, [conversation.participants, currentUserId]);

  const typingNames = useMemo(() => {
    return typingUserIds
      .map((id) => conversation.participants.find((p) => p.userId === id)?.fullName)
      .filter((name): name is string => Boolean(name));
  }, [conversation.participants, typingUserIds]);

  const scrollToBottom = useCallback((behavior: ScrollBehavior = 'smooth') => {
    const el = viewportRef.current;
    if (!el) {
      return;
    }
    el.scrollTo({ top: el.scrollHeight, behavior });
    isNearBottomRef.current = true;
    setIsAtBottom(true);
  }, []);

  const triggerMarkReadIfNeeded = useCallback(
    (latestMsg: MessageItem | undefined) => {
      if (!latestMsg || latestMsg.id === lastMarkedMsgIdRef.current) {
        return;
      }
      if (
        typeof document !== 'undefined' &&
        (document.visibilityState !== 'visible' || !document.hasFocus())
      ) {
        return;
      }
      if (conversation.unreadCount === 0 && latestMsg.sender.id === currentUserId) {
        return;
      }
      const myParticipant = conversation.participants.find((p) => p.userId === currentUserId);
      if (myParticipant?.lastReadMessageId === latestMsg.id) {
        lastMarkedMsgIdRef.current = latestMsg.id;
        return;
      }
      lastMarkedMsgIdRef.current = latestMsg.id;
      onMarkAsRead(latestMsg.id);
    },
    [conversation.participants, conversation.unreadCount, currentUserId, onMarkAsRead],
  );

  // Mark messages read once user focuses or returns to a visible tab while viewing the bottom
  useEffect(() => {
    const handleVisibilityOrFocus = () => {
      if (
        document.visibilityState === 'visible' &&
        document.hasFocus() &&
        isNearBottomRef.current
      ) {
        const latestMsg = orderedMessages[orderedMessages.length - 1];
        triggerMarkReadIfNeeded(latestMsg);
      }
    };

    window.addEventListener('focus', handleVisibilityOrFocus);
    document.addEventListener('visibilitychange', handleVisibilityOrFocus);
    return () => {
      window.removeEventListener('focus', handleVisibilityOrFocus);
      document.removeEventListener('visibilitychange', handleVisibilityOrFocus);
    };
  }, [orderedMessages, triggerMarkReadIfNeeded]);

  // Trigger loading older messages when top sentinel enters viewport
  useEffect(() => {
    if (
      topEntry?.isIntersecting &&
      hasNextPage &&
      !isFetchingNextPage &&
      initialScrolledRef.current
    ) {
      const el = viewportRef.current;
      if (el) {
        prevScrollHeightRef.current = el.scrollHeight;
      }
      onFetchNextPage();
    }
  }, [hasNextPage, isFetchingNextPage, onFetchNextPage, topEntry?.isIntersecting]);

  // Preserve scroll position when older messages are prepended, and auto-scroll on new bottom messages
  useLayoutEffect(() => {
    const el = viewportRef.current;
    if (!el) {
      return;
    }

    if (prevScrollHeightRef.current !== null) {
      const diff = el.scrollHeight - prevScrollHeightRef.current;
      if (diff > 0) {
        el.scrollTop += diff;
      }
      prevScrollHeightRef.current = null;
      return;
    }

    const latestMsg = orderedMessages[orderedMessages.length - 1];
    if (!latestMsg) {
      return;
    }

    if (!initialScrolledRef.current) {
      el.scrollTop = el.scrollHeight;
      initialScrolledRef.current = true;
      prevBottomMsgIdRef.current = latestMsg.id;
      triggerMarkReadIfNeeded(latestMsg);
      return;
    }

    if (prevBottomMsgIdRef.current !== latestMsg.id) {
      prevBottomMsgIdRef.current = latestMsg.id;
      const isOwnNewMessage = latestMsg.sender.id === currentUserId;
      if (isNearBottomRef.current || isOwnNewMessage) {
        el.scrollTo({ top: el.scrollHeight, behavior: 'smooth' });
        triggerMarkReadIfNeeded(latestMsg);
      }
    }
  }, [currentUserId, orderedMessages, triggerMarkReadIfNeeded]);

  useEffect(() => {
    if (!aiStream?.isStreaming && !aiStream?.error) {
      return;
    }

    const el = viewportRef.current;
    if (el && isNearBottomRef.current) {
      el.scrollTop = el.scrollHeight;
    }
  }, [aiStream?.content, aiStream?.error, aiStream?.isStreaming]);

  const handleScroll = () => {
    const el = viewportRef.current;
    if (!el) {
      return;
    }
    const distanceToBottom = el.scrollHeight - el.scrollTop - el.clientHeight;
    const nearBottom = distanceToBottom <= 100;
    isNearBottomRef.current = nearBottom;
    if (nearBottom !== isAtBottom) {
      setIsAtBottom(nearBottom);
    }

    if (nearBottom) {
      const latestMsg = orderedMessages[orderedMessages.length - 1];
      triggerMarkReadIfNeeded(latestMsg);
    }
  };

  const showNewMessagesBadge = !isAtBottom && conversation.unreadCount > 0;

  return (
    <>
      <Box ref={setViewportNode} className={classes.messagesArea} onScroll={handleScroll}>
        {hasNextPage && (
          <Box ref={topSentinelRef} py={4}>
            {isFetchingNextPage && (
              <Center>
                <Loader size="xs" />
              </Center>
            )}
          </Box>
        )}

        {isLoading ? (
          <Center flex={1}>
            <Loader size="sm" />
          </Center>
        ) : orderedMessages.length === 0 ? (
          <Center flex={1}>
            <Stack align="center" gap={4}>
              <Text size="sm" fw={500} c="dimmed">
                Chưa có tin nhắn nào
              </Text>
              <Text size="xs" c="dimmed">
                Hãy gửi lời chào để bắt đầu cuộc trò chuyện!
              </Text>
            </Stack>
          </Center>
        ) : (
          orderedMessages.map((msg) => (
            <MessageBubble
              key={msg.id}
              message={msg}
              isOwn={msg.sender.id === currentUserId}
              isGroup={conversation.type === 'Group'}
              seenByParticipants={seenMap.get(msg.id) ?? []}
              onRecall={onRecallMessage}
              isRecalling={recallingMessageId === msg.id}
              onOpenImage={(url, title) => setLightboxImage({ url, title })}
            />
          ))
        )}

        {typingNames.length > 0 && (
          <Group gap="xs" mt={4} align="center">
            <Box className={classes.typingBubble}>
              <span className={classes.typingDot} />
              <span className={classes.typingDot} />
              <span className={classes.typingDot} />
            </Box>
            <Text size="xs" c="dimmed" fs="italic">
              {typingNames.length === 1
                ? `${typingNames[0]} đang nhập...`
                : `${typingNames.length} người đang nhập...`}
            </Text>
          </Group>
        )}

        {aiStream?.isStreaming && (
          <Box className={`${classes.messageRow} ${classes.messageRowIncoming}`}>
            <UserAvatar
              src={botParticipant?.avatarUrl}
              name={botParticipant?.fullName ?? 'BoxChatter AI'}
              size={28}
            />
            <Box className={classes.messageContentCol}>
              {aiStream.content ? (
                <Box className={`${classes.messageBubble} ${classes.messageBubbleIncoming}`}>
                  <MarkdownMessage content={aiStream.content} />
                </Box>
              ) : (
                <Group gap="xs" mt={2} align="center">
                  <Box className={classes.typingBubble}>
                    <span className={classes.typingDot} />
                    <span className={classes.typingDot} />
                    <span className={classes.typingDot} />
                  </Box>
                  <Group gap={4}>
                    <Sparkles size={12} />
                    <Text size="xs" c="dimmed" fs="italic">
                      BoxChatter AI đang trả lời...
                    </Text>
                  </Group>
                </Group>
              )}
            </Box>
          </Box>
        )}

        {aiStream?.error && (
          <Box py={4} style={{ alignSelf: 'center' }}>
            <Text
              size="xs"
              c="orange"
              px="sm"
              py={4}
              bg="var(--mantine-color-body)"
              style={{
                borderRadius: 'var(--mantine-radius-xl)',
                border: '1px solid var(--mantine-color-orange-4)',
              }}
            >
              {aiStream.error}
            </Text>
          </Box>
        )}

        {showNewMessagesBadge && (
          <Box className={classes.newMessagesBadge}>
            <Button
              size="xs"
              radius="xl"
              leftSection={<ArrowDown size={13} />}
              onClick={() => {
                scrollToBottom('smooth');
                triggerMarkReadIfNeeded(orderedMessages[orderedMessages.length - 1]);
              }}
            >
              Có tin nhắn mới{' '}
              <Badge size="xs" ml={4} color="red" variant="filled">
                {conversation.unreadCount}
              </Badge>
            </Button>
          </Box>
        )}
      </Box>

      <ImageLightboxModal
        opened={Boolean(lightboxImage)}
        onClose={() => setLightboxImage(null)}
        imageUrl={lightboxImage?.url}
        title={lightboxImage?.title ?? 'Ảnh trong cuộc trò chuyện'}
      />
    </>
  );
}
