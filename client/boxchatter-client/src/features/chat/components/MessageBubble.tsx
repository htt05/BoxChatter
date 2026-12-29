import { memo, useRef, useState, type TouchEvent } from 'react';
import { ActionIcon, Avatar, Box, Group, Image, Menu, Stack, Text, Tooltip } from '@mantine/core';
import { Download, FileText, MoreHorizontal, Reply, Trash2 } from 'lucide-react';
import { UserAvatar } from '@/components/ui/UserAvatar';
import { CallMessageCard } from '@/features/call/components/CallMessageCard';
import classes from '@/features/chat/components/Chat.module.css';
import { MarkdownMessage } from '@/features/chat/components/MarkdownMessage';
import { MessageQuoteBlock } from '@/features/chat/components/MessageQuoteBlock';
import { formatMessageTime } from '@/features/chat/utils/chatHelpers';
import type { ConversationParticipant, MessageItem } from '@/types/chat';
import { getOptimizedImageUrl, IMAGE_WIDTH_PRESETS } from '@/utils/mediaUrl';

interface MessageBubbleProps {
  message: MessageItem;
  currentUserId: string;
  isOwn: boolean;
  isGroup: boolean;
  isMobile?: boolean;
  seenByParticipants: ConversationParticipant[];
  onRecall: (messageId: string) => void;
  onReply: (message: MessageItem) => void;
  onJumpToMessage: (messageId: string) => void;
  onOpenImage: (url: string, title?: string) => void;
  isRecalling?: boolean;
  isHighlighted?: boolean;
}

const SWIPE_TRIGGER_PX = 48;
const SWIPE_MAX_PX = 68;

export const MessageBubble = memo(function MessageBubble({
  message,
  currentUserId,
  isOwn,
  isGroup,
  isMobile = false,
  seenByParticipants,
  onRecall,
  onReply,
  onJumpToMessage,
  onOpenImage,
  isRecalling = false,
  isHighlighted = false,
}: MessageBubbleProps) {
  const [swipeOffset, setSwipeOffset] = useState(0);
  const [isSwiping, setIsSwiping] = useState(false);
  const touchStartRef = useRef<{ x: number; y: number; locked: 'x' | 'y' | null } | null>(null);
  const hasTriggeredHapticRef = useRef(false);

  const canSwipeReply = !message.isDeleted && message.messageType !== 'System' && message.messageType !== 'Call';

  const handleTouchStart = (event: TouchEvent<HTMLDivElement>) => {
    if (!canSwipeReply || event.touches.length !== 1) {
      return;
    }
    const touch = event.touches[0];
    touchStartRef.current = { x: touch.clientX, y: touch.clientY, locked: null };
    hasTriggeredHapticRef.current = false;
  };

  const handleTouchMove = (event: TouchEvent<HTMLDivElement>) => {
    const start = touchStartRef.current;
    if (!start || !canSwipeReply || event.touches.length !== 1) {
      return;
    }
    const touch = event.touches[0];
    const dx = touch.clientX - start.x;
    const dy = touch.clientY - start.y;

    if (start.locked === null) {
      if (Math.abs(dx) < 8 && Math.abs(dy) < 8) {
        return;
      }
      start.locked = Math.abs(dx) > Math.abs(dy) ? 'x' : 'y';
    }

    if (start.locked !== 'x') {
      return;
    }

    // Incoming swipes right (+dx), outgoing swipes left (-dx).
    const directionalDelta = isOwn ? -dx : dx;
    if (directionalDelta <= 0) {
      setSwipeOffset(0);
      setIsSwiping(false);
      return;
    }

    const clamped = Math.min(SWIPE_MAX_PX, directionalDelta);
    setIsSwiping(true);
    setSwipeOffset(isOwn ? -clamped : clamped);

    if (clamped >= SWIPE_TRIGGER_PX && !hasTriggeredHapticRef.current) {
      hasTriggeredHapticRef.current = true;
      if (typeof navigator !== 'undefined' && typeof navigator.vibrate === 'function') {
        try {
          navigator.vibrate(10);
        } catch {
          // Ignore vibrate restrictions.
        }
      }
    }
  };

  const handleTouchEnd = () => {
    const start = touchStartRef.current;
    touchStartRef.current = null;
    if (!start) {
      return;
    }

    const shouldReply = Math.abs(swipeOffset) >= SWIPE_TRIGGER_PX;
    setIsSwiping(false);
    setSwipeOffset(0);
    hasTriggeredHapticRef.current = false;

    if (shouldReply && canSwipeReply) {
      onReply(message);
    }
  };

  if (message.messageType === 'System') {
    return (
      <Box py={4} style={{ alignSelf: 'center' }}>
        <Text
          size="xs"
          c="dimmed"
          px="sm"
          py={3}
          bg="var(--mantine-color-body)"
          style={{
            borderRadius: 'var(--mantine-radius-xl)',
            border: '1px solid var(--mantine-color-default-border)',
          }}
        >
          {message.content}
        </Text>
      </Box>
    );
  }

  if (message.messageType === 'Call' && message.call) {
    return (
      <Box
        data-message-id={message.id}
        className={`${classes.messageRow} ${
          isOwn ? classes.messageRowOutgoing : classes.messageRowIncoming
        } ${isHighlighted ? classes.messageHighlight : ''}`}
      >
        {!isOwn && (
          <UserAvatar
            src={message.sender.avatarUrl}
            name={message.sender.fullName}
            size={28}
          />
        )}
        <Stack gap={2} align={isOwn ? 'flex-end' : 'flex-start'} style={{ minWidth: 0 }}>
          <CallMessageCard
            conversationId={message.conversationId}
            currentUserId={currentUserId}
            call={message.call}
          />
          <Text size="xs" c="dimmed" px={4}>
            {formatMessageTime(message.createdAt)}
          </Text>
        </Stack>
      </Box>
    );
  }

  const renderContent = () => {
    if (message.isDeleted) {
      return (
        <Box className={`${classes.messageBubble} ${classes.messageBubbleRecalled}`}>
          Tin nhắn đã được thu hồi
        </Box>
      );
    }

    if (message.messageType === 'Image' && message.mediaUrl) {
      const bubbleSrc = getOptimizedImageUrl(message.mediaUrl, IMAGE_WIDTH_PRESETS.chatBubble);
      const lightboxSrc = getOptimizedImageUrl(message.mediaUrl, IMAGE_WIDTH_PRESETS.lightbox);
      return (
        <Box
          className={classes.msgImageCard}
          onClick={() => onOpenImage(lightboxSrc, message.sender.fullName)}
        >
          <Image
            src={bubbleSrc}
            alt={message.content || 'Ảnh đính kèm'}
            mah={200}
            fit="cover"
            loading="lazy"
            decoding="async"
          />
          {message.content && (
            <Text size="xs" px={10} py={6} className={isOwn ? undefined : undefined}>
              {message.content}
            </Text>
          )}
        </Box>
      );
    }

    if (message.messageType === 'File' && message.mediaUrl) {
      return (
        <a
          href={message.mediaUrl}
          target="_blank"
          rel="noopener noreferrer"
          download={message.content || undefined}
          className={classes.msgFileCard}
        >
          <Box
            p={8}
            bg="light-dark(var(--mantine-color-blue-0), var(--mantine-color-dark-5))"
            c="blue"
            style={{ borderRadius: 'var(--mantine-radius-md)', display: 'flex' }}
          >
            <FileText size={18} />
          </Box>
          <Box flex={1} style={{ minWidth: 0 }}>
            <Text size="xs" fw={600} truncate>
              {message.content || 'Tệp đính kèm'}
            </Text>
            <Text size="xs" c="dimmed">
              Nhấn để tải xuống
            </Text>
          </Box>
          <Download size={15} />
        </a>
      );
    }

    return (
      <Box
        className={`${classes.messageBubble} ${
          isOwn ? classes.messageBubbleOutgoing : classes.messageBubbleIncoming
        }`}
      >
        {!isOwn && message.sender.isBot && message.content ? (
          <MarkdownMessage content={message.content} />
        ) : (
          message.content
        )}
      </Box>
    );
  };

  const swipeProgress = Math.min(1, Math.abs(swipeOffset) / SWIPE_TRIGGER_PX);

  return (
    <Box
      data-message-id={message.id}
      className={`${classes.messageRow} ${
        isOwn ? classes.messageRowOutgoing : classes.messageRowIncoming
      } ${isHighlighted ? classes.messageHighlight : ''}`}
      style={{
        transform: swipeOffset !== 0 ? `translateX(${swipeOffset}px)` : undefined,
        transition: isSwiping ? 'none' : 'transform 180ms ease-out',
      }}
      onTouchStart={handleTouchStart}
      onTouchMove={handleTouchMove}
      onTouchEnd={handleTouchEnd}
      onTouchCancel={handleTouchEnd}
    >
      {swipeOffset !== 0 && (
        <Box
          className={`${classes.swipeReplyIndicator} ${
            isOwn ? classes.swipeReplyIndicatorOutgoing : classes.swipeReplyIndicatorIncoming
          }`}
          style={{
            opacity: swipeProgress,
            transform: `translateY(-50%) scale(${0.75 + swipeProgress * 0.25})`,
          }}
          aria-hidden="true"
        >
          <Reply size={15} />
        </Box>
      )}

      {!isOwn && (
        <UserAvatar
          src={message.sender.avatarUrl}
          name={message.sender.fullName}
          size={28}
        />
      )}

      <Stack gap={2} align={isOwn ? 'flex-end' : 'flex-start'} style={{ minWidth: 0 }}>
        {!isOwn && isGroup && (
          <Text size="xs" c="dimmed" ml={4}>
            {message.sender.fullName}
          </Text>
        )}

        {message.replyToMessage && (
          <MessageQuoteBlock
            replyToMessage={message.replyToMessage}
            currentUserId={currentUserId}
            isOwnMessage={isOwn}
            onJumpToMessage={onJumpToMessage}
          />
        )}

        <Box className={classes.bubbleWrapper}>
          {renderContent()}

          {!message.isDeleted && (
            <Group gap={2} wrap="nowrap" className={classes.messageActions}>
              <Menu
                position={isOwn ? 'left' : 'right'}
                offset={6}
                withinPortal={false}
                zIndex={20}
                shadow="md"
                middlewares={{ flip: true, shift: { padding: 8 } }}
              >
                <Menu.Target>
                  <ActionIcon
                    variant="subtle"
                    color="gray"
                    size={isMobile ? 36 : 'sm'}
                    loading={isRecalling}
                    aria-label="Tùy chọn tin nhắn"
                  >
                    <MoreHorizontal size={16} />
                  </ActionIcon>
                </Menu.Target>
                <Menu.Dropdown style={{ whiteSpace: 'nowrap' }}>
                  <Menu.Item
                    leftSection={<Reply size={14} />}
                    onClick={() => onReply(message)}
                  >
                    Trả lời tin nhắn
                  </Menu.Item>
                  {isOwn && (
                    <Menu.Item
                      color="red"
                      leftSection={<Trash2 size={14} />}
                      onClick={() => onRecall(message.id)}
                    >
                      Thu hồi tin nhắn
                    </Menu.Item>
                  )}
                </Menu.Dropdown>
              </Menu>
            </Group>
          )}
        </Box>

        <Group gap={6} justify={isOwn ? 'flex-end' : 'flex-start'} px={4}>
          <Text size="xs" c="dimmed">
            {formatMessageTime(message.createdAt)}
          </Text>

          {seenByParticipants.length > 0 && (
            <Tooltip
              label={`Đã xem: ${seenByParticipants.map((p) => p.fullName).join(', ')}`}
            >
              <Avatar.Group spacing="xs">
                {seenByParticipants.slice(0, 4).map((participant) => (
                  <Avatar
                    key={participant.userId}
                    src={
                      getOptimizedImageUrl(participant.avatarUrl, IMAGE_WIDTH_PRESETS.thumbnail) ||
                      undefined
                    }
                    alt={participant.fullName}
                    size={16}
                    radius="xl"
                    color="blue"
                  >
                    {participant.fullName.charAt(0).toUpperCase()}
                  </Avatar>
                ))}
              </Avatar.Group>
            </Tooltip>
          )}
        </Group>
      </Stack>
    </Box>
  );
});
