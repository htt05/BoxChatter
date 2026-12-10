import { useEffect } from 'react';
import {
  type InfiniteData,
  useInfiniteQuery,
  useMutation,
  useQuery,
  useQueryClient,
} from '@tanstack/react-query';
import { notifications } from '@mantine/notifications';
import { notificationApi } from '@/api/notificationApi';
import { useAuthStore } from '@/stores/useAuthStore';
import { useNotificationStore } from '@/stores/useNotificationStore';
import type {
  NotificationItem,
  NotificationPagedResponse,
  NotificationUnreadCountResponse,
} from '@/types/notification';
import { extractApiErrorMessage } from '@/utils/errorMessage';

export type NotificationFilter = 'all' | 'unread';

export const notificationQueryKeys = {
  all: ['notifications'] as const,
  list: (filter: NotificationFilter) => ['notifications', 'list', filter] as const,
  unreadCount: ['notifications', 'unread-count'] as const,
};

type NotificationInfiniteData = InfiniteData<NotificationPagedResponse>;

export function useUnreadNotificationCount() {
  const userId = useAuthStore((state) => state.user?.id);

  return useQuery({
    queryKey: notificationQueryKeys.unreadCount,
    queryFn: () => notificationApi.getUnreadCount(),
    enabled: Boolean(userId),
    staleTime: 15_000,
  });
}

export function useInfiniteNotifications(filter: NotificationFilter, enabled = true) {
  const userId = useAuthStore((state) => state.user?.id);
  const queryClient = useQueryClient();

  const query = useInfiniteQuery({
    queryKey: notificationQueryKeys.list(filter),
    queryFn: ({ pageParam }) =>
      notificationApi.getNotifications({
        cursor: pageParam,
        limit: 20,
        unreadOnly: filter === 'unread',
      }),
    initialPageParam: null as string | null,
    getNextPageParam: (lastPage) => (lastPage.hasMore ? (lastPage.nextCursor ?? null) : undefined),
    enabled: Boolean(userId) && enabled,
  });

  const firstPageUnreadCount = query.data?.pages[0]?.unreadCount;
  useEffect(() => {
    if (typeof firstPageUnreadCount === 'number') {
      queryClient.setQueryData<NotificationUnreadCountResponse>(
        notificationQueryKeys.unreadCount,
        { unreadCount: firstPageUnreadCount },
      );
    }
  }, [firstPageUnreadCount, queryClient]);

  const unreadIdsKey = (query.data?.pages ?? [])
    .flatMap((page) => page.items)
    .filter((item) => !item.isRead)
    .map((item) => item.id)
    .join(',');

  useEffect(() => {
    if (unreadIdsKey) {
      useNotificationStore.getState().recordKnownUnreadIds(unreadIdsKey.split(','));
    }
  }, [unreadIdsKey]);

  return query;
}

export interface OptimisticMarkReadContext {
  previousAll?: NotificationInfiniteData;
  previousUnread?: NotificationInfiniteData;
  previousCount?: NotificationUnreadCountResponse;
  wasRemovedFromKnownUnread: boolean;
  notificationId: string;
}

export function applyOptimisticMarkAsRead(
  queryClient: ReturnType<typeof useQueryClient>,
  notificationId: string,
): OptimisticMarkReadContext {
  const previousAll = queryClient.getQueryData<NotificationInfiniteData>(
    notificationQueryKeys.list('all'),
  );
  const previousUnread = queryClient.getQueryData<NotificationInfiniteData>(
    notificationQueryKeys.list('unread'),
  );
  const previousCount = queryClient.getQueryData<NotificationUnreadCountResponse>(
    notificationQueryKeys.unreadCount,
  );

  let wasUnread = false;

  queryClient.setQueryData<NotificationInfiniteData>(
    notificationQueryKeys.list('all'),
    (old) => {
      if (!old) {
        return old;
      }
      return {
        ...old,
        pages: old.pages.map((page) => ({
          ...page,
          items: page.items.map((item) => {
            if (item.id === notificationId) {
              if (!item.isRead) {
                wasUnread = true;
              }
              return { ...item, isRead: true };
            }
            return item;
          }),
        })),
      };
    },
  );

  queryClient.setQueryData<NotificationInfiniteData>(
    notificationQueryKeys.list('unread'),
    (old) => {
      if (!old) {
        return old;
      }
      return {
        ...old,
        pages: old.pages.map((page) => ({
          ...page,
          items: page.items.filter((item) => {
            if (item.id === notificationId) {
              wasUnread = true;
              return false;
            }
            return true;
          }),
        })),
      };
    },
  );

  const store = useNotificationStore.getState();
  const wasKnownUnread = store.knownUnreadIds.has(notificationId);
  if (wasKnownUnread) {
    store.removeKnownUnreadIds([notificationId]);
  }

  const shouldDecrement = wasUnread || wasKnownUnread;
  if (shouldDecrement) {
    queryClient.setQueryData<NotificationUnreadCountResponse>(
      notificationQueryKeys.unreadCount,
      (old) => ({
        unreadCount: Math.max(0, (old?.unreadCount ?? 1) - 1),
      }),
    );
  }

  return {
    previousAll,
    previousUnread,
    previousCount,
    wasRemovedFromKnownUnread: shouldDecrement,
    notificationId,
  };
}

export function rollbackOptimisticMarkAsRead(
  queryClient: ReturnType<typeof useQueryClient>,
  context: OptimisticMarkReadContext,
): void {
  if (context.previousAll !== undefined) {
    queryClient.setQueryData(notificationQueryKeys.list('all'), context.previousAll);
  }
  if (context.previousUnread !== undefined) {
    queryClient.setQueryData(notificationQueryKeys.list('unread'), context.previousUnread);
  }
  if (context.previousCount !== undefined) {
    queryClient.setQueryData(notificationQueryKeys.unreadCount, context.previousCount);
  }
  if (context.wasRemovedFromKnownUnread) {
    useNotificationStore.getState().recordKnownUnreadIds([context.notificationId]);
  }
}

export function removeNotificationsFromCaches(
  queryClient: ReturnType<typeof useQueryClient>,
  removedIds: string[],
  unreadCount: number,
): void {
  if (removedIds.length > 0) {
    const removedSet = new Set(removedIds);
    const filterList = (filter: NotificationFilter) => {
      queryClient.setQueryData<NotificationInfiniteData>(
        notificationQueryKeys.list(filter),
        (old) => {
          if (!old) {
            return old;
          }
          return {
            ...old,
            pages: old.pages.map((page) => ({
              ...page,
              unreadCount,
              items: page.items.filter((item) => !removedSet.has(item.id)),
            })),
          };
        },
      );
    };

    filterList('all');
    filterList('unread');
    useNotificationStore.getState().removeKnownUnreadIds(removedIds);
  }

  queryClient.setQueryData<NotificationUnreadCountResponse>(
    notificationQueryKeys.unreadCount,
    { unreadCount },
  );
}

export function prependNotificationToCaches(
  queryClient: ReturnType<typeof useQueryClient>,
  incoming: NotificationItem,
): { incremented: boolean; listCacheMissing: boolean } {
  const store = useNotificationStore.getState();
  let wasAlreadyUnread = store.knownUnreadIds.has(incoming.id);
  const existingAll = queryClient.getQueryData<NotificationInfiniteData>(
    notificationQueryKeys.list('all'),
  );
  const listCacheMissing = !existingAll;

  const upsertIntoList = (filter: NotificationFilter) => {
    queryClient.setQueryData<NotificationInfiniteData>(
      notificationQueryKeys.list(filter),
      (oldData) => {
        if (!oldData || oldData.pages.length === 0) {
          return oldData;
        }

        const existingItem = oldData.pages
          .flatMap((page) => page.items)
          .find((item) => item.id === incoming.id);

        if (existingItem && !existingItem.isRead) {
          wasAlreadyUnread = true;
        }

        const cleanedPages = oldData.pages.map((page) => ({
          ...page,
          items: page.items.filter((item) => item.id !== incoming.id),
        }));

        const [firstPage, ...restPages] = cleanedPages;
        return {
          ...oldData,
          pages: [
            {
              ...firstPage,
              items: [incoming, ...firstPage.items],
            },
            ...restPages,
          ],
        };
      },
    );
  };

  upsertIntoList('all');
  if (incoming.isRead) {
    store.removeKnownUnreadIds([incoming.id]);
  } else {
    upsertIntoList('unread');
    store.recordKnownUnreadIds([incoming.id]);
  }

  if (!incoming.isRead && !wasAlreadyUnread) {
    queryClient.setQueryData<NotificationUnreadCountResponse>(
      notificationQueryKeys.unreadCount,
      (old) => ({
        unreadCount: (old?.unreadCount ?? 0) + 1,
      }),
    );
    return { incremented: true, listCacheMissing };
  }

  return { incremented: false, listCacheMissing };
}

export function useMarkNotificationAsRead() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (notificationId: string) => notificationApi.markAsRead(notificationId),
    onMutate: async (notificationId) => {
      await queryClient.cancelQueries({ queryKey: notificationQueryKeys.all });
      return applyOptimisticMarkAsRead(queryClient, notificationId);
    },
    onSuccess: (response) => {
      queryClient.setQueryData<NotificationUnreadCountResponse>(
        notificationQueryKeys.unreadCount,
        response,
      );
    },
    onError: (error, _id, context) => {
      if (context) {
        rollbackOptimisticMarkAsRead(queryClient, context);
      }
      notifications.show({
        title: 'Không thể cập nhật thông báo',
        message: extractApiErrorMessage(error, 'Vui lòng thử lại.'),
        color: 'red',
      });
    },
  });
}

export function useMarkAllNotificationsAsRead() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: () => notificationApi.markAllAsRead(),
    onMutate: async () => {
      await queryClient.cancelQueries({ queryKey: notificationQueryKeys.all });

      const previousAll = queryClient.getQueryData<NotificationInfiniteData>(
        notificationQueryKeys.list('all'),
      );
      const previousUnread = queryClient.getQueryData<NotificationInfiniteData>(
        notificationQueryKeys.list('unread'),
      );
      const previousCount = queryClient.getQueryData<NotificationUnreadCountResponse>(
        notificationQueryKeys.unreadCount,
      );

      queryClient.setQueryData<NotificationInfiniteData>(
        notificationQueryKeys.list('all'),
        (old) => {
          if (!old) {
            return old;
          }
          return {
            ...old,
            pages: old.pages.map((page) => ({
              ...page,
              unreadCount: 0,
              items: page.items.map((item) => ({ ...item, isRead: true })),
            })),
          };
        },
      );

      queryClient.setQueryData<NotificationInfiniteData>(
        notificationQueryKeys.list('unread'),
        (old) => {
          if (!old) {
            return old;
          }
          return {
            ...old,
            pages: old.pages.map((page, index) => ({
              ...page,
              unreadCount: 0,
              hasMore: index === 0 ? false : page.hasMore,
              nextCursor: null,
              items: [],
            })),
          };
        },
      );

      queryClient.setQueryData<NotificationUnreadCountResponse>(
        notificationQueryKeys.unreadCount,
        { unreadCount: 0 },
      );

      return { previousAll, previousUnread, previousCount };
    },
    onSuccess: (response) => {
      useNotificationStore.getState().clearKnownUnreadIds();
      queryClient.setQueryData<NotificationUnreadCountResponse>(
        notificationQueryKeys.unreadCount,
        response,
      );
      notifications.show({
        title: 'Đã đọc tất cả',
        message: 'Tất cả thông báo đã được đánh dấu là đã đọc.',
        color: 'blue',
      });
    },
    onError: (error, _vars, context) => {
      if (context?.previousAll) {
        queryClient.setQueryData(notificationQueryKeys.list('all'), context.previousAll);
      }
      if (context?.previousUnread) {
        queryClient.setQueryData(notificationQueryKeys.list('unread'), context.previousUnread);
      }
      if (context?.previousCount) {
        queryClient.setQueryData(notificationQueryKeys.unreadCount, context.previousCount);
      }
      notifications.show({
        title: 'Thao tác thất bại',
        message: extractApiErrorMessage(error, 'Không thể đánh dấu tất cả thông báo.'),
        color: 'red',
      });
    },
  });
}
