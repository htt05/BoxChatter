import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react';
import { Badge, Box, Button, Center, Group, Loader, Stack, Text } from '@mantine/core';
import { useIntersection } from '@mantine/hooks';
import { notifications } from '@mantine/notifications';
import { ArrowDown, Sparkles } from 'lucide-react';
import { UserAvatar } from '@/components/ui/UserAvatar';
import classes from '@/features/chat/components/Chat.module.css';
import { MarkdownMessage } from '@/features/chat/components/MarkdownMessage';
import { MessageBubble } from '@/features/chat/components/MessageBubble';
import { ImageLightboxModal } from '@/features/profile/components/ImageLightboxModal';
import { useIsMobile } from '@/hooks/useResponsive';
import { useChatStore } from '@/stores/useChatStore';
import type { ConversationItem, ConversationParticipant, MessageItem } from '@/types/chat';

const EMPTY_SEEN_PARTICIPANTS: ConversationParticipant[] = [];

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
  onReplyMessage: (message: MessageItem) => void;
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
  onReplyMessage,
  recallingMessageId,
  onMarkAsRead,
}: MessageListProps) {
  const isMobile = useIsMobile();
  const viewportRef = useRef<HTMLDivElement | null>(null);
  const [viewportEl, setViewportEl] = useState<HTMLDivElement | null>(null);
  const contentRef = useRef<HTMLDivElement | null>(null);
  const [contentEl, setContentEl] = useState<HTMLDivElement | null>(null);
  const prevScrollHeightRef = useRef<number | null>(null);
  const prevTopMsgIdRef = useRef<string | null>(null);
  const prevBottomMsgIdRef = useRef<string | null>(null);
  const initialScrolledRef = useRef(false);
  const isNearBottomRef = useRef(true);
  const isAutoScrollingRef = useRef(false);
  const autoScrollTimerRef = useRef<number | null>(null);
  const lastMarkedMsgIdRef = useRef<string | null>(null);
  const prevViewportHeightRef = useRef<number>(0);
  const lastKnownClientHeightRef = useRef<number>(0);
  const highlightTimerRef = useRef<number | null>(null);
  const orderedMessagesRef = useRef<MessageItem[]>([]);

  const [isAtBottom, setIsAtBottom] = useState(true);
  const [hasPendingNewMessage, setHasPendingNewMessage] = useState(false);
  const [highlightedMessageId, setHighlightedMessageId] = useState<string | null>(null);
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

  const setContentNode = useCallback((node: HTMLDivElement | null) => {
    contentRef.current = node;
    setContentEl(node);
  }, []);

  const { ref: topSentinelRef, entry: topEntry } = useIntersection({
    root: viewportEl,
    threshold: 0.1,
  });

  // Sort ascending (oldest top -> newest bottom) and deduplicate by id to avoid duplicate React keys during realtime/pagination races.
  const orderedMessages = useMemo(() => {
    const seen = new Set<string>();
    const unique: MessageItem[] = [];
    for (const msg of messages) {
      if (seen.has(msg.id)) {
        continue;
      }
      seen.add(msg.id);
      unique.push(msg);
    }
    return unique.reverse();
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
    return typingUserIds.map((id) => {
      const normalizedId = id.toLowerCase();
      return (
        conversation.participants.find((p) => p.userId.toLowerCase() === normalizedId)?.fullName ??
        'Ai đó'
      );
    });
  }, [conversation.participants, typingUserIds]);

  const handleJumpToMessage = useCallback((targetMessageId: string) => {
    const viewport = viewportRef.current;
    const escapedId =
      typeof CSS !== 'undefined' && typeof CSS.escape === 'function'
        ? CSS.escape(targetMessageId)
        : targetMessageId;
    const targetNode = viewport?.querySelector<HTMLElement>(`[data-message-id="${escapedId}"]`);

    if (!targetNode) {
      notifications.show({
        message: 'Tin nhắn gốc nằm ở phần lịch sử cũ hơn, hãy cuộn lên để tải thêm.',
        color: 'blue',
      });
      return;
    }

    targetNode.scrollIntoView({ behavior: 'smooth', block: 'center' });
    setHighlightedMessageId(targetMessageId);
    if (highlightTimerRef.current !== null) {
      window.clearTimeout(highlightTimerRef.current);
    }
    highlightTimerRef.current = window.setTimeout(() => {
      setHighlightedMessageId((current) => (current === targetMessageId ? null : current));
      highlightTimerRef.current = null;
    }, 1500);
  }, []);

  const handleOpenImage = useCallback((url: string, title?: string) => {
    setLightboxImage({ url, title });
  }, []);

  const clearAutoScrollLock = useCallback(() => {
    isAutoScrollingRef.current = false;
    if (autoScrollTimerRef.current !== null) {
      window.clearTimeout(autoScrollTimerRef.current);
      autoScrollTimerRef.current = null;
    }
  }, []);

  const scrollToBottom = useCallback(
    (behavior: ScrollBehavior = 'smooth') => {
      const el = viewportRef.current;
      if (!el) {
        return;
      }

      isNearBottomRef.current = true;
      setIsAtBottom(true);
      setHasPendingNewMessage(false);

      if (behavior === 'smooth') {
        clearAutoScrollLock();
        isAutoScrollingRef.current = true;
        autoScrollTimerRef.current = window.setTimeout(() => {
          isAutoScrollingRef.current = false;
          autoScrollTimerRef.current = null;
          const currentEl = viewportRef.current;
          if (currentEl && isNearBottomRef.current) {
            currentEl.scrollTop = currentEl.scrollHeight;
          }
        }, 650);
      } else {
        clearAutoScrollLock();
      }

      el.scrollTo({ top: el.scrollHeight, behavior });
    },
    [clearAutoScrollLock],
  );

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

  const triggerMarkReadRef = useRef(triggerMarkReadIfNeeded);
  useEffect(() => {
    triggerMarkReadRef.current = triggerMarkReadIfNeeded;
  }, [triggerMarkReadIfNeeded]);

  useEffect(() => {
    return () => {
      clearAutoScrollLock();
      if (highlightTimerRef.current !== null) {
        window.clearTimeout(highlightTimerRef.current);
      }
    };
  }, [clearAutoScrollLock]);

  useEffect(() => {
    if (!isFetchingNextPage && prevScrollHeightRef.current !== null) {
      prevScrollHeightRef.current = null;
    }
  }, [isFetchingNextPage]);

  // Cancel programmatic scroll lock immediately if user manually interacts to scroll up
  useEffect(() => {
    if (!viewportEl) {
      return;
    }
    const handleManualScrollIntent = () => {
      clearAutoScrollLock();
    };

    viewportEl.addEventListener('wheel', handleManualScrollIntent, { passive: true });
    viewportEl.addEventListener('touchstart', handleManualScrollIntent, { passive: true });
    viewportEl.addEventListener('pointerdown', handleManualScrollIntent, { passive: true });
    return () => {
      viewportEl.removeEventListener('wheel', handleManualScrollIntent);
      viewportEl.removeEventListener('touchstart', handleManualScrollIntent);
      viewportEl.removeEventListener('pointerdown', handleManualScrollIntent);
    };
  }, [clearAutoScrollLock, viewportEl]);

  // Preserve scroll position when older messages are prepended, and auto-scroll on new bottom messages
  useLayoutEffect(() => {
    orderedMessagesRef.current = orderedMessages;
    const el = viewportRef.current;
    if (!el) {
      return;
    }

    const topMsg = orderedMessages[0];
    const latestMsg = orderedMessages[orderedMessages.length - 1];

    if (prevScrollHeightRef.current !== null && topMsg?.id !== prevTopMsgIdRef.current) {
      const diff = el.scrollHeight - prevScrollHeightRef.current;
      if (diff > 0) {
        el.scrollTop += diff;
      }
      prevScrollHeightRef.current = null;
      prevTopMsgIdRef.current = topMsg?.id ?? null;
      return;
    }

    prevTopMsgIdRef.current = topMsg?.id ?? null;

    if (!latestMsg) {
      return;
    }

    if (!initialScrolledRef.current) {
      if (el.clientHeight > 0 && el.scrollHeight > 0) {
        el.scrollTop = el.scrollHeight;
        initialScrolledRef.current = true;
        isNearBottomRef.current = true;
        lastKnownClientHeightRef.current = el.clientHeight;
        prevViewportHeightRef.current = el.clientHeight;
        prevBottomMsgIdRef.current = latestMsg.id;
        window.requestAnimationFrame(() => {
          const currentEl = viewportRef.current;
          if (currentEl && currentEl.clientHeight > 0) {
            currentEl.scrollTop = currentEl.scrollHeight;
            setIsAtBottom(true);
          }
        });
        triggerMarkReadRef.current(latestMsg);
      }
      return;
    }

    if (prevBottomMsgIdRef.current !== latestMsg.id) {
      prevBottomMsgIdRef.current = latestMsg.id;
      const isOwnNewMessage = latestMsg.sender.id === currentUserId;
      if (isOwnNewMessage || isNearBottomRef.current || isAutoScrollingRef.current) {
        if (el.clientHeight > 0) {
          scrollToBottom('smooth');
          triggerMarkReadRef.current(latestMsg);
        }
      } else {
        setHasPendingNewMessage(true);
      }
    }
  }, [currentUserId, orderedMessages, scrollToBottom]);

  // Keep pinned to bottom when the viewport resizes (e.g. mobile keyboard / hidden->visible) or content grows
  useEffect(() => {
    if (!viewportEl || typeof ResizeObserver === 'undefined') {
      return;
    }

    prevViewportHeightRef.current = viewportEl.clientHeight;
    lastKnownClientHeightRef.current = viewportEl.clientHeight;

    const observer = new ResizeObserver(() => {
      const currentClientHeight = viewportEl.clientHeight;
      const prevClientHeight = prevViewportHeightRef.current;
      prevViewportHeightRef.current = currentClientHeight;
      lastKnownClientHeightRef.current = currentClientHeight;

      if (currentClientHeight === 0) {
        return;
      }

      if (prevClientHeight === 0 && !initialScrolledRef.current) {
        const latestMsg = orderedMessagesRef.current[orderedMessagesRef.current.length - 1];
        if (latestMsg && viewportEl.scrollHeight > 0) {
          viewportEl.scrollTop = viewportEl.scrollHeight;
          initialScrolledRef.current = true;
          isNearBottomRef.current = true;
          setIsAtBottom(true);
          prevBottomMsgIdRef.current = latestMsg.id;
          triggerMarkReadRef.current(latestMsg);
        }
        return;
      }

      if (
        prevScrollHeightRef.current === null &&
        (isNearBottomRef.current || isAutoScrollingRef.current)
      ) {
        viewportEl.scrollTop = viewportEl.scrollHeight;
      }
    });

    observer.observe(viewportEl);
    if (contentEl) {
      observer.observe(contentEl);
    }

    return () => observer.disconnect();
  }, [contentEl, viewportEl]);

  useEffect(() => {
    if (!aiStream?.isStreaming && !aiStream?.error) {
      return;
    }

    const el = viewportRef.current;
    if (el && isNearBottomRef.current) {
      el.scrollTop = el.scrollHeight;
    }
  }, [aiStream?.content, aiStream?.error, aiStream?.isStreaming]);

  const scrollRafRef = useRef<number | null>(null);
  const handleScroll = () => {
    if (scrollRafRef.current !== null) {
      return;
    }
    scrollRafRef.current = window.requestAnimationFrame(() => {
      scrollRafRef.current = null;
      const el = viewportRef.current;
      if (!el || el.clientHeight === 0) {
        return;
      }

      const clientHeightChanged =
        lastKnownClientHeightRef.current > 0 &&
        Math.abs(el.clientHeight - lastKnownClientHeightRef.current) > 2;
      lastKnownClientHeightRef.current = el.clientHeight;

      if (clientHeightChanged && isNearBottomRef.current) {
        el.scrollTop = el.scrollHeight;
        return;
      }

      const distanceToBottom = el.scrollHeight - el.scrollTop - el.clientHeight;

      if (isAutoScrollingRef.current) {
        if (distanceToBottom <= 24) {
          clearAutoScrollLock();
          isNearBottomRef.current = true;
          if (!isAtBottom) {
            setIsAtBottom(true);
          }
          setHasPendingNewMessage(false);
          const latestMsg = orderedMessagesRef.current[orderedMessagesRef.current.length - 1];
          triggerMarkReadRef.current(latestMsg);
        }
        return;
      }

      const nearBottom = distanceToBottom <= 100;
      isNearBottomRef.current = nearBottom;
      if (nearBottom !== isAtBottom) {
        setIsAtBottom(nearBottom);
      }

      if (nearBottom) {
        setHasPendingNewMessage(false);
        const latestMsg = orderedMessagesRef.current[orderedMessagesRef.current.length - 1];
        triggerMarkReadRef.current(latestMsg);
      }
    });
  };

  useEffect(() => {
    return () => {
      if (scrollRafRef.current !== null) {
        window.cancelAnimationFrame(scrollRafRef.current);
        scrollRafRef.current = null;
      }
    };
  }, []);

  const showNewMessagesBadge =
    !isAtBottom && (conversation.unreadCount > 0 || hasPendingNewMessage);

  const typingIndicator = typingNames.length > 0 && (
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
  );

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
          <Stack flex={1} justify="space-between">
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
            {typingIndicator}
          </Stack>
        ) : (
          <Box ref={setContentNode} className={classes.messagesContent}>
            {orderedMessages.map((msg) => (
              <MessageBubble
                key={msg.id}
                message={msg}
                currentUserId={currentUserId}
                isOwn={msg.sender.id === currentUserId}
                isGroup={conversation.type === 'Group'}
                isMobile={isMobile}
                seenByParticipants={seenMap.get(msg.id) ?? EMPTY_SEEN_PARTICIPANTS}
                onRecall={onRecallMessage}
                onReply={onReplyMessage}
                onJumpToMessage={handleJumpToMessage}
                isRecalling={recallingMessageId === msg.id}
                isHighlighted={highlightedMessageId === msg.id}
                onOpenImage={handleOpenImage}
              />
            ))}

            {typingIndicator}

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
              Có tin nhắn mới
              {conversation.unreadCount > 0 && (
                <Badge size="xs" ml={6} color="red" variant="filled">
                  {conversation.unreadCount}
                </Badge>
              )}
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
