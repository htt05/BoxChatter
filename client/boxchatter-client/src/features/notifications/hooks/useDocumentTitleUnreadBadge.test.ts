import { describe, expect, it } from 'vitest';
import { formatDocumentTitleWithUnread } from '@/features/notifications/hooks/useDocumentTitleUnreadBadge';

describe('useDocumentTitleUnreadBadge', () => {
  it('formats document title according to unread count and 99+ cap', () => {
    expect(formatDocumentTitleWithUnread(0)).toBe('BOXCHATTER');
    expect(formatDocumentTitleWithUnread(-1)).toBe('BOXCHATTER');
    expect(formatDocumentTitleWithUnread(3)).toBe('(3) BOXCHATTER');
    expect(formatDocumentTitleWithUnread(99)).toBe('(99) BOXCHATTER');
    expect(formatDocumentTitleWithUnread(120)).toBe('(99+) BOXCHATTER');
  });
});
