import { formatRelativeTime } from '@/features/feed/utils/dateTime';
import type { ConversationItem, MessageSummary } from '@/types/chat';

export function formatConversationStatus(
  conversation: ConversationItem,
  isOnlineOverride?: boolean,
  lastSeenOverride?: string | null,
): { text: string; isOnline: boolean } {
  if (conversation.type === 'Group') {
    return {
      text: `${conversation.participants.length} thành viên`,
      isOnline: false,
    };
  }

  if (conversation.isBlocked) {
    return {
      text: conversation.blockedByMe ? 'Đã chặn liên hệ' : 'Không thể nhắn tin',
      isOnline: false,
    };
  }

  const isOnline = isOnlineOverride ?? conversation.isOnline;
  if (isOnline) {
    return { text: 'Đang hoạt động', isOnline: true };
  }

  const lastSeen = lastSeenOverride ?? conversation.lastSeen;
  if (lastSeen) {
    const relative = formatRelativeTime(lastSeen);
    return {
      text: relative ? `Hoạt động ${relative}` : 'Ngoại tuyến',
      isOnline: false,
    };
  }

  return { text: 'Ngoại tuyến', isOnline: false };
}

export function formatLastMessagePreview(
  lastMessage: MessageSummary | null | undefined,
  currentUserId: string | undefined,
): string {
  if (!lastMessage) {
    return 'Bắt đầu cuộc trò chuyện';
  }

  if (lastMessage.isDeleted) {
    return 'Tin nhắn đã được thu hồi';
  }

  const prefix =
    lastMessage.messageType !== 'System' && lastMessage.senderId === currentUserId
      ? 'Bạn: '
      : '';

  if (lastMessage.messageType === 'Image') {
    return `${prefix}${lastMessage.content?.trim() ? lastMessage.content : 'Đã gửi một ảnh'}`;
  }

  if (lastMessage.messageType === 'File') {
    return `${prefix}📎 ${lastMessage.content || 'Đã gửi một tệp'}`;
  }

  return `${prefix}${lastMessage.content ?? ''}`;
}

export function formatMessageTime(isoDate: string): string {
  const trimmed = isoDate.trim();
  if (!trimmed) {
    return '';
  }

  const hasTimezone = /(?:Z|[+-]\d{2}:\d{2})$/i.test(trimmed);
  const date = new Date(hasTimezone ? trimmed : `${trimmed}Z`);
  if (Number.isNaN(date.getTime())) {
    return '';
  }

  return date.toLocaleTimeString('vi-VN', {
    hour: '2-digit',
    minute: '2-digit',
  });
}
