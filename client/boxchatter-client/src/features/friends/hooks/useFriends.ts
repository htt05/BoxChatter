import { useEffect } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { notifications } from '@mantine/notifications';
import { friendApi } from '@/api/friendApi';
import { useAuthStore } from '@/stores/useAuthStore';
import { useChatStore } from '@/stores/useChatStore';
import type { FriendRequestType } from '@/types/friend';
import { extractApiErrorMessage } from '@/utils/errorMessage';

export const friendQueryKeys = {
  all: ['friends'] as const,
  list: (query?: string) => ['friends', { query: query ?? '' }] as const,
  requests: (type: FriendRequestType) => ['friends', 'requests', type] as const,
  suggestions: ['friends', 'suggestions'] as const,
  blocked: ['friends', 'blocked'] as const,
};

function useInvalidateFriendGraph() {
  const queryClient = useQueryClient();
  const currentUserId = useAuthStore((state) => state.user?.id);

  return (targetUserId?: string) => {
    void queryClient.invalidateQueries({ queryKey: friendQueryKeys.all });
    void queryClient.invalidateQueries({ queryKey: ['conversations'] });
    void queryClient.invalidateQueries({ queryKey: ['conversation'] });
    void queryClient.invalidateQueries({ queryKey: ['users', 'search'] });
    if (currentUserId) {
      void queryClient.invalidateQueries({ queryKey: ['user', currentUserId] });
      void queryClient.invalidateQueries({ queryKey: ['user', currentUserId, 'friends'] });
    }
    if (targetUserId) {
      void queryClient.invalidateQueries({ queryKey: ['user', targetUserId] });
      void queryClient.invalidateQueries({ queryKey: ['user', targetUserId, 'friends'] });
    }
  };
}

export function useFriends(query?: string) {
  const syncOnlineUsers = useChatStore((state) => state.syncOnlineUsers);
  const result = useQuery({
    queryKey: friendQueryKeys.list(query),
    queryFn: () => friendApi.getFriends(query),
  });

  useEffect(() => {
    if (!result.data) {
      return;
    }

    const knownIds = result.data.map((friend) => friend.id);
    const onlineIds = result.data.filter((friend) => friend.isOnline).map((friend) => friend.id);
    syncOnlineUsers(onlineIds, knownIds);
  }, [result.data, syncOnlineUsers]);

  return result;
}

export function useFriendRequests(type: FriendRequestType) {
  return useQuery({
    queryKey: friendQueryKeys.requests(type),
    queryFn: () => friendApi.getRequests(type),
    staleTime: 0,
  });
}

export function useFriendSuggestions(limit = 12) {
  return useQuery({
    queryKey: friendQueryKeys.suggestions,
    queryFn: () => friendApi.getSuggestions(limit),
  });
}

export function useBlockedUsers() {
  return useQuery({
    queryKey: friendQueryKeys.blocked,
    queryFn: () => friendApi.getBlockedUsers(),
  });
}

export function useSendFriendRequest() {
  const invalidate = useInvalidateFriendGraph();

  return useMutation({
    mutationFn: (targetId: string) => friendApi.sendRequest(targetId),
    onSuccess: (_data, targetId) => {
      invalidate(targetId);
      notifications.show({
        title: 'Đã gửi lời mời',
        message: 'Lời mời kết bạn đã được gửi thành công.',
        color: 'blue',
      });
    },
    onError: (error) => {
      notifications.show({
        title: 'Không thể gửi lời mời',
        message: extractApiErrorMessage(error, 'Đã xảy ra lỗi khi gửi lời mời kết bạn.'),
        color: 'red',
      });
    },
  });
}

export function useCancelFriendRequest() {
  const invalidate = useInvalidateFriendGraph();

  return useMutation({
    mutationFn: (targetId: string) => friendApi.cancelRequest(targetId),
    onSuccess: (_data, targetId) => {
      invalidate(targetId);
      notifications.show({
        title: 'Đã hủy lời mời',
        message: 'Lời mời kết bạn đã được rút lại.',
        color: 'gray',
      });
    },
    onError: (error) => {
      notifications.show({
        title: 'Lỗi',
        message: extractApiErrorMessage(error, 'Không thể hủy lời mời kết bạn.'),
        color: 'red',
      });
    },
  });
}

export function useAcceptFriendRequest() {
  const invalidate = useInvalidateFriendGraph();

  return useMutation({
    mutationFn: ({ requestId }: { requestId: string; userId?: string }) =>
      friendApi.acceptRequest(requestId),
    onSuccess: (_data, variables) => {
      invalidate(variables.userId);
      notifications.show({
        title: 'Đã kết bạn',
        message: 'Hai bạn đã trở thành bạn bè.',
        color: 'green',
      });
    },
    onError: (error) => {
      notifications.show({
        title: 'Lỗi',
        message: extractApiErrorMessage(error, 'Không thể chấp nhận lời mời kết bạn.'),
        color: 'red',
      });
    },
  });
}

export function useDeclineFriendRequest() {
  const invalidate = useInvalidateFriendGraph();

  return useMutation({
    mutationFn: ({ requestId }: { requestId: string; userId?: string }) =>
      friendApi.declineRequest(requestId),
    onSuccess: (_data, variables) => {
      invalidate(variables.userId);
      notifications.show({
        title: 'Đã từ chối',
        message: 'Lời mời kết bạn đã bị từ chối.',
        color: 'gray',
      });
    },
    onError: (error) => {
      notifications.show({
        title: 'Lỗi',
        message: extractApiErrorMessage(error, 'Không thể từ chối lời mời kết bạn.'),
        color: 'red',
      });
    },
  });
}

export function useUnfriend() {
  const invalidate = useInvalidateFriendGraph();

  return useMutation({
    mutationFn: (friendId: string) => friendApi.unfriend(friendId),
    onSuccess: (_data, friendId) => {
      invalidate(friendId);
      notifications.show({
        title: 'Đã hủy kết bạn',
        message: 'Đã xóa khỏi danh sách bạn bè.',
        color: 'gray',
      });
    },
    onError: (error) => {
      notifications.show({
        title: 'Lỗi',
        message: extractApiErrorMessage(error, 'Không thể hủy kết bạn.'),
        color: 'red',
      });
    },
  });
}

export function useBlockUser() {
  const invalidate = useInvalidateFriendGraph();

  return useMutation({
    mutationFn: (targetId: string) => friendApi.blockUser(targetId),
    onSuccess: (_data, targetId) => {
      invalidate(targetId);
      notifications.show({
        title: 'Đã chặn người dùng',
        message: 'Người dùng này sẽ không thể tìm thấy hoặc xem trang cá nhân của bạn.',
        color: 'orange',
      });
    },
    onError: (error) => {
      notifications.show({
        title: 'Lỗi',
        message: extractApiErrorMessage(error, 'Không thể chặn người dùng.'),
        color: 'red',
      });
    },
  });
}

export function useUnblockUser() {
  const invalidate = useInvalidateFriendGraph();

  return useMutation({
    mutationFn: (targetId: string) => friendApi.unblockUser(targetId),
    onSuccess: (_data, targetId) => {
      invalidate(targetId);
      notifications.show({
        title: 'Đã bỏ chặn',
        message: 'Người dùng đã được gỡ khỏi danh sách chặn.',
        color: 'green',
      });
    },
    onError: (error) => {
      notifications.show({
        title: 'Lỗi',
        message: extractApiErrorMessage(error, 'Không thể bỏ chặn người dùng.'),
        color: 'red',
      });
    },
  });
}
