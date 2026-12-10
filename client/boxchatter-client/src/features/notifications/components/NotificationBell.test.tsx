import { MantineProvider } from '@mantine/core';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { notificationApi } from '@/api/notificationApi';
import { NotificationBell } from '@/features/notifications/components/NotificationBell';
import { useAuthStore } from '@/stores/useAuthStore';
import type { NotificationPagedResponse } from '@/types/notification';

vi.mock('@/api/notificationApi', () => ({
  notificationApi: {
    getUnreadCount: vi.fn(),
    getNotifications: vi.fn(),
    markAsRead: vi.fn(),
    markAllAsRead: vi.fn(),
  },
}));

function LocationDisplay() {
  const location = useLocation();
  return <div data-testid="location-display">{`${location.pathname}${location.search}`}</div>;
}

function renderNotificationBell() {
  const queryClient = new QueryClient({
    defaultOptions: {
      queries: { retry: false },
      mutations: { retry: false },
    },
  });

  return render(
    <MantineProvider>
      <QueryClientProvider client={queryClient}>
        <MemoryRouter initialEntries={['/']}>
          <NotificationBell />
          <LocationDisplay />
          <Routes>
            <Route path="*" element={null} />
          </Routes>
        </MemoryRouter>
      </QueryClientProvider>
    </MantineProvider>,
  );
}

describe('NotificationBell', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    useAuthStore.setState({
      user: {
        id: 'me-1',
        username: 'me',
        email: 'me@test.com',
        fullName: 'Me User',
      } as never,
      accessToken: 'token',
      isInitialized: true,
    });
  });

  it('displays 9+ badge when unreadCount > 9, opens on click, and navigates on item click', async () => {
    const samplePage: NotificationPagedResponse = {
      items: [
        {
          id: 'notif-1',
          type: 'CommentReply',
          referenceId: 'post-42',
          secondaryReferenceId: 'comment-9',
          isRead: false,
          createdAt: '2026-12-02T10:00:00Z',
          actor: {
            id: 'actor-1',
            username: 'minhanh',
            fullName: 'Minh Anh',
            avatarUrl: null,
          },
        },
      ],
      nextCursor: null,
      hasMore: false,
      unreadCount: 12,
    };

    vi.mocked(notificationApi.getUnreadCount).mockResolvedValue({ unreadCount: 12 });
    vi.mocked(notificationApi.getNotifications).mockResolvedValue(samplePage);
    vi.mocked(notificationApi.markAsRead).mockResolvedValue({ unreadCount: 11 });

    renderNotificationBell();

    expect(await screen.findByText('9+')).toBeInTheDocument();

    const bellButton = screen.getByRole('button', { name: 'Thông báo' });
    fireEvent.click(bellButton);

    expect(await screen.findByText(/đã trả lời bình luận của bạn/i)).toBeInTheDocument();

    fireEvent.click(screen.getByText(/đã trả lời bình luận của bạn/i));

    await waitFor(() => {
      expect(notificationApi.markAsRead).toHaveBeenCalledWith('notif-1');
    });
    expect(screen.getByTestId('location-display')).toHaveTextContent(
      '/posts/post-42?commentId=comment-9',
    );
  });

  it('marks all notifications as read when clicking Đánh dấu tất cả đã đọc', async () => {
    vi.mocked(notificationApi.getUnreadCount).mockResolvedValue({ unreadCount: 2 });
    vi.mocked(notificationApi.getNotifications).mockResolvedValue({
      items: [
        {
          id: 'notif-2',
          type: 'FriendRequest',
          referenceId: 'actor-2',
          isRead: false,
          createdAt: '2026-12-02T10:00:00Z',
          actor: {
            id: 'actor-2',
            username: 'kiet',
            fullName: 'Tuấn Kiệt',
            avatarUrl: null,
          },
        },
      ],
      nextCursor: null,
      hasMore: false,
      unreadCount: 2,
    });
    vi.mocked(notificationApi.markAllAsRead).mockResolvedValue({ unreadCount: 0 });

    renderNotificationBell();

    expect(await screen.findByText('2')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Thông báo' }));

    const markAllBtn = await screen.findByText('Đánh dấu tất cả đã đọc');
    fireEvent.click(markAllBtn);

    await waitFor(() => {
      expect(notificationApi.markAllAsRead).toHaveBeenCalledTimes(1);
    });
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  function mockHoverMediaQuery(matches: boolean) {
    vi.spyOn(window, 'matchMedia').mockImplementation((query: string) => ({
      matches: query.includes('hover: hover') ? matches : false,
      media: query,
      onchange: null,
      addListener: vi.fn(),
      removeListener: vi.fn(),
      addEventListener: vi.fn(),
      removeEventListener: vi.fn(),
      dispatchEvent: vi.fn(),
    }));
  }

  it('pins popover open on click after hover and closes on second click on desktop (BUG-01)', async () => {
    mockHoverMediaQuery(true);
    vi.mocked(notificationApi.getUnreadCount).mockResolvedValue({ unreadCount: 0 });
    vi.mocked(notificationApi.getNotifications).mockResolvedValue({
      items: [],
      nextCursor: null,
      hasMore: false,
      unreadCount: 0,
    });

    renderNotificationBell();

    const bellButton = screen.getByRole('button', { name: 'Thông báo' });
    fireEvent.mouseEnter(bellButton);

    expect(await screen.findByText('Chưa có thông báo nào')).toBeInTheDocument();

    fireEvent.click(bellButton);
    expect(screen.getByText('Chưa có thông báo nào')).toBeInTheDocument();

    fireEvent.click(bellButton);
    await waitFor(() => {
      expect(screen.queryByText('Chưa có thông báo nào')).not.toBeInTheDocument();
    });
  });

  it('ignores hover and opens only on click on touch devices (BUG-01)', async () => {
    mockHoverMediaQuery(false);
    vi.mocked(notificationApi.getUnreadCount).mockResolvedValue({ unreadCount: 0 });
    vi.mocked(notificationApi.getNotifications).mockResolvedValue({
      items: [],
      nextCursor: null,
      hasMore: false,
      unreadCount: 0,
    });

    renderNotificationBell();

    const bellButton = screen.getByRole('button', { name: 'Thông báo' });
    fireEvent.mouseEnter(bellButton);
    expect(screen.queryByText('Chưa có thông báo nào')).not.toBeInTheDocument();

    fireEvent.click(bellButton);
    expect(await screen.findByText('Chưa có thông báo nào')).toBeInTheDocument();
  });

  it('stays open when interacting inside dropdown and closes on outside click (SYS-BUG-01)', async () => {
    vi.mocked(notificationApi.getUnreadCount).mockResolvedValue({ unreadCount: 1 });
    vi.mocked(notificationApi.getNotifications).mockResolvedValue({
      items: [],
      nextCursor: null,
      hasMore: false,
      unreadCount: 1,
    });

    renderNotificationBell();

    fireEvent.click(screen.getByRole('button', { name: 'Thông báo' }));
    expect(await screen.findByText('Chưa có thông báo nào')).toBeInTheDocument();

    fireEvent.mouseDown(screen.getByText('Chưa đọc'));
    fireEvent.click(screen.getByText('Chưa đọc'));

    expect(await screen.findByText('Bạn đã đọc hết thông báo!')).toBeInTheDocument();

    fireEvent.mouseDown(document.body);
    await waitFor(() => {
      expect(screen.queryByText('Bạn đã đọc hết thông báo!')).not.toBeInTheDocument();
    });
  });

  it('opens mobile Drawer instead of Popover on small viewports (< 48em)', async () => {
    vi.spyOn(window, 'matchMedia').mockImplementation((query: string) => ({
      matches: query.includes('max-width: 47.99em'),
      media: query,
      onchange: null,
      addListener: vi.fn(),
      removeListener: vi.fn(),
      addEventListener: vi.fn(),
      removeEventListener: vi.fn(),
      dispatchEvent: vi.fn(),
    }));

    vi.mocked(notificationApi.getUnreadCount).mockResolvedValue({ unreadCount: 1 });
    vi.mocked(notificationApi.getNotifications).mockResolvedValue({
      items: [],
      nextCursor: null,
      hasMore: false,
      unreadCount: 1,
    });

    renderNotificationBell();

    fireEvent.click(screen.getByRole('button', { name: 'Thông báo' }));
    expect(await screen.findByText('Chưa có thông báo nào')).toBeInTheDocument();
    expect(screen.getByRole('dialog')).toBeInTheDocument();
  });
});
