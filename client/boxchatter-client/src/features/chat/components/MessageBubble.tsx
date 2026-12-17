import { ActionIcon, Avatar, Box, Group, Image, Menu, Stack, Text, Tooltip } from '@mantine/core';
import { Download, FileText, MoreHorizontal, Reply, Trash2 } from 'lucide-react';
import { UserAvatar } from '@/components/ui/UserAvatar';
import classes from '@/features/chat/components/Chat.module.css';
import { MarkdownMessage } from '@/features/chat/components/MarkdownMessage';
import { MessageQuoteBlock } from '@/features/chat/components/MessageQuoteBlock';
import { formatMessageTime } from '@/features/chat/utils/chatHelpers';
import { useIsMobile } from '@/hooks/useResponsive';
import type { ConversationParticipant, MessageItem } from '@/types/chat';

interface MessageBubbleProps {
  message: MessageItem;
  currentUserId: string;
  isOwn: boolean;
  isGroup: boolean;
  seenByParticipants: ConversationParticipant[];
  onRecall: (messageId: string) => void;
  onReply: (message: MessageItem) => void;
  onJumpToMessage: (messageId: string) => void;
  onOpenImage: (url: string, title?: string) => void;
  isRecalling?: boolean;
  isHighlighted?: boolean;
}

export function MessageBubble({
  message,
  currentUserId,
  isOwn,
  isGroup,
  seenByParticipants,
  onRecall,
  onReply,
  onJumpToMessage,
  onOpenImage,
  isRecalling = false,
  isHighlighted = false,
}: MessageBubbleProps) {
  const isMobile = useIsMobile();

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

  const renderContent = () => {
    if (message.isDeleted) {
      return (
        <Box className={`${classes.messageBubble} ${classes.messageBubbleRecalled}`}>
          Tin nhắn đã được thu hồi
        </Box>
      );
    }

    if (message.messageType === 'Image' && message.mediaUrl) {
      return (
        <Box
          className={classes.msgImageCard}
          onClick={() => onOpenImage(message.mediaUrl!, message.sender.fullName)}
        >
          <Image src={message.mediaUrl} alt={message.content || 'Ảnh đính kèm'} mah={200} fit="cover" />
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
              <Tooltip label="Trả lời tin nhắn">
                <ActionIcon
                  variant="subtle"
                  color="gray"
                  size={isMobile ? 40 : 'sm'}
                  onClick={() => onReply(message)}
                  aria-label="Trả lời tin nhắn"
                >
                  <Reply size={15} />
                </ActionIcon>
              </Tooltip>

              {isOwn && (
                <Menu position="top-end" withinPortal>
                  <Menu.Target>
                    <ActionIcon
                      variant="subtle"
                      color="gray"
                      size={isMobile ? 40 : 'sm'}
                      loading={isRecalling}
                      aria-label="Tùy chọn tin nhắn"
                    >
                      <MoreHorizontal size={15} />
                    </ActionIcon>
                  </Menu.Target>
                  <Menu.Dropdown>
                    <Menu.Item
                      color="red"
                      leftSection={<Trash2 size={14} />}
                      onClick={() => onRecall(message.id)}
                    >
                      Thu hồi tin nhắn
                    </Menu.Item>
                  </Menu.Dropdown>
                </Menu>
              )}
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
                    src={participant.avatarUrl || undefined}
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
}
