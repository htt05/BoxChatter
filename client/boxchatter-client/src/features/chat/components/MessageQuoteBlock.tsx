import { Box, Group, Image, Text } from '@mantine/core';
import { FileText, Reply } from 'lucide-react';
import classes from '@/features/chat/components/Chat.module.css';
import type { ReplyMessageSummary } from '@/types/chat';
import { getOptimizedImageUrl, IMAGE_WIDTH_PRESETS } from '@/utils/mediaUrl';

interface MessageQuoteBlockProps {
  replyToMessage: ReplyMessageSummary;
  currentUserId: string;
  isOwnMessage: boolean;
  onJumpToMessage: (messageId: string) => void;
}

export function MessageQuoteBlock({
  replyToMessage,
  currentUserId,
  isOwnMessage,
  onJumpToMessage,
}: MessageQuoteBlockProps) {
  const isReplyToSelf =
    replyToMessage.senderId.toLowerCase() === currentUserId.toLowerCase();
  const targetLabel = isReplyToSelf ? 'Bạn' : replyToMessage.senderName;

  return (
    <Box
      role="button"
      tabIndex={0}
      className={`${classes.replyQuote} ${
        isOwnMessage ? classes.replyQuoteOutgoing : classes.replyQuoteIncoming
      }`}
      onClick={() => onJumpToMessage(replyToMessage.id)}
      onKeyDown={(event) => {
        if (event.key === 'Enter' || event.key === ' ') {
          event.preventDefault();
          onJumpToMessage(replyToMessage.id);
        }
      }}
      aria-label={`Đi tới tin nhắn của ${targetLabel}`}
    >
      <Group gap={4} wrap="nowrap" mb={2}>
        <Reply size={12} style={{ flexShrink: 0, opacity: 0.75 }} />
        <Text size="xs" fw={600} truncate className={classes.replyQuoteTitle}>
          Trả lời {targetLabel}
        </Text>
      </Group>

      {replyToMessage.isDeleted ? (
        <Text size="xs" c="dimmed" fs="italic" lineClamp={2}>
          Tin nhắn đã được thu hồi
        </Text>
      ) : replyToMessage.messageType === 'Image' ? (
        <Group gap="xs" wrap="nowrap" align="center">
          {replyToMessage.mediaUrl && (
            <Image
              src={getOptimizedImageUrl(replyToMessage.mediaUrl, IMAGE_WIDTH_PRESETS.thumbnail)}
              alt={replyToMessage.content || 'Hình ảnh được trích dẫn'}
              w={32}
              h={32}
              radius="xs"
              fit="cover"
              loading="lazy"
              decoding="async"
              style={{ flexShrink: 0 }}
            />
          )}
          <Text size="xs" c="dimmed" lineClamp={2}>
            {replyToMessage.content?.trim() ? replyToMessage.content : 'Hình ảnh'}
          </Text>
        </Group>
      ) : replyToMessage.messageType === 'File' ? (
        <Group gap={6} wrap="nowrap" align="center">
          <FileText size={14} style={{ flexShrink: 0 }} />
          <Text size="xs" c="dimmed" lineClamp={1}>
            {replyToMessage.content || 'Tệp đính kèm'}
          </Text>
        </Group>
      ) : (
        <Text size="xs" c="dimmed" lineClamp={2}>
          {replyToMessage.content}
        </Text>
      )}
    </Box>
  );
}
