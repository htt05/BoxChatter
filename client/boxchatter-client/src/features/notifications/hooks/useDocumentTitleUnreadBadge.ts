import { useEffect } from 'react';
import { useConversations } from '@/features/chat/hooks/useChat';
import { useAuthStore } from '@/stores/useAuthStore';

const BASE_DOCUMENT_TITLE = 'BOXCHATTER';

export function formatDocumentTitleWithUnread(unreadCount: number): string {
  if (unreadCount <= 0) {
    return BASE_DOCUMENT_TITLE;
  }

  const label = unreadCount > 99 ? '99+' : String(unreadCount);
  return `(${label}) ${BASE_DOCUMENT_TITLE}`;
}

export function useDocumentTitleUnreadBadge(): void {
  const userId = useAuthStore((state) => state.user?.id ?? null);
  const { data: conversations = [] } = useConversations();

  const totalUnread = userId
    ? conversations.reduce((sum, conv) => sum + conv.unreadCount, 0)
    : 0;

  useEffect(() => {
    if (typeof document === 'undefined') {
      return;
    }

    document.title = formatDocumentTitleWithUnread(totalUnread);

    return () => {
      document.title = BASE_DOCUMENT_TITLE;
    };
  }, [totalUnread]);
}
