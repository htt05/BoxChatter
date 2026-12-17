import { useCallback, useRef, useState } from 'react';
import type { AxiosError } from 'axios';
import {
  type InfiniteData,
  useInfiniteQuery,
  useMutation,
  useQuery,
  useQueryClient,
} from '@tanstack/react-query';
import { notifications } from '@mantine/notifications';
import { postApi } from '@/api/postApi';
import type {
  CreatePostRequest,
  CursorPagedResponse,
  PostItem,
  UpdatePostRequest,
} from '@/types/post';
import { extractApiErrorMessage } from '@/utils/errorMessage';

export const postQueryKeys = {
  all: ['posts'] as const,
  feed: ['posts', 'feed'] as const,
  userPosts: (userId: string) => ['posts', 'user', userId] as const,
  detail: (postId: string) => ['posts', 'detail', postId] as const,
};

type PostInfiniteData = InfiniteData<CursorPagedResponse<PostItem>>;

export function updatePostInAllCaches(
  queryClient: ReturnType<typeof useQueryClient>,
  postId: string,
  updater: (post: PostItem) => PostItem
) {
  queryClient.setQueriesData<PostInfiniteData>(
    { queryKey: postQueryKeys.all },
    (oldData) => {
      if (!oldData || !('pages' in oldData)) {
        return oldData;
      }

      return {
        ...oldData,
        pages: oldData.pages.map((page) => ({
          ...page,
          items: page.items.map((item) => (item.id === postId ? updater(item) : item)),
        })),
      };
    }
  );

  queryClient.setQueryData<PostItem>(postQueryKeys.detail(postId), (oldPost) =>
    oldPost ? updater(oldPost) : oldPost
  );
}

export function useFeedPosts() {
  return useInfiniteQuery({
    queryKey: postQueryKeys.feed,
    queryFn: ({ pageParam }) => postApi.getFeed(pageParam, 10),
    initialPageParam: null as string | null,
    getNextPageParam: (lastPage) => (lastPage.hasMore ? (lastPage.nextCursor ?? null) : undefined),
  });
}

export function useRefreshFeedPosts() {
  const queryClient = useQueryClient();
  const [isRefreshing, setIsRefreshing] = useState(false);
  const isRefreshingRef = useRef(false);

  const refreshFeed = useCallback(async () => {
    if (isRefreshingRef.current) {
      return;
    }

    isRefreshingRef.current = true;
    setIsRefreshing(true);
    try {
      await queryClient.cancelQueries({ queryKey: postQueryKeys.feed });
      const firstPage = await postApi.getFeed(null, 10);
      queryClient.setQueryData<PostInfiniteData>(postQueryKeys.feed, {
        pages: [firstPage],
        pageParams: [null],
      });
    } catch (error) {
      notifications.show({
        title: 'Không thể tải lại bảng tin',
        message: extractApiErrorMessage(error, 'Vui lòng kiểm tra kết nối mạng và thử lại.'),
        color: 'red',
      });
    } finally {
      isRefreshingRef.current = false;
      setIsRefreshing(false);
    }
  }, [queryClient]);

  return { refreshFeed, isRefreshing };
}

export function useUserPosts(userId: string, enabled = true) {
  return useInfiniteQuery({
    queryKey: postQueryKeys.userPosts(userId),
    queryFn: ({ pageParam }) => postApi.getUserPosts(userId, pageParam, 10),
    initialPageParam: null as string | null,
    getNextPageParam: (lastPage) => (lastPage.hasMore ? (lastPage.nextCursor ?? null) : undefined),
    enabled: Boolean(userId) && enabled,
  });
}

export function usePostDetail(postId: string, enabled = true) {
  return useQuery({
    queryKey: postQueryKeys.detail(postId),
    queryFn: () => postApi.getPostById(postId),
    enabled: Boolean(postId) && enabled,
    retry: (failureCount, error) => {
      const status = (error as AxiosError | undefined)?.response?.status;
      if (status === 403 || status === 404) {
        return false;
      }
      return failureCount < 3;
    },
  });
}

export function useCreatePost() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: CreatePostRequest) => postApi.createPost(payload),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: postQueryKeys.all });
      notifications.show({
        title: 'Đã đăng bài viết',
        message: 'Bài viết mới của bạn đã được chia sẻ.',
        color: 'blue',
      });
    },
    onError: (error) => {
      notifications.show({
        title: 'Không thể đăng bài',
        message: extractApiErrorMessage(error, 'Đã xảy ra lỗi khi tạo bài viết.'),
        color: 'red',
      });
    },
  });
}

export function useUpdatePost() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ postId, payload }: { postId: string; payload: UpdatePostRequest }) =>
      postApi.updatePost(postId, payload),
    onSuccess: (updatedPost) => {
      updatePostInAllCaches(queryClient, updatedPost.id, () => updatedPost);
      void queryClient.invalidateQueries({ queryKey: postQueryKeys.all });
      notifications.show({
        title: 'Đã cập nhật bài viết',
        message: 'Các thay đổi đã được lưu.',
        color: 'blue',
      });
    },
    onError: (error) => {
      notifications.show({
        title: 'Không thể cập nhật bài viết',
        message: extractApiErrorMessage(error, 'Đã xảy ra lỗi khi sửa bài viết.'),
        color: 'red',
      });
    },
  });
}

export function useDeletePost() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (postId: string) => postApi.deletePost(postId),
    onSuccess: (_data, postId) => {
      queryClient.setQueriesData<PostInfiniteData>(
        { queryKey: postQueryKeys.all },
        (oldData) => {
          if (!oldData || !('pages' in oldData)) {
            return oldData;
          }

          return {
            ...oldData,
            pages: oldData.pages.map((page) => ({
              ...page,
              items: page.items.filter((item) => item.id !== postId),
            })),
          };
        }
      );
      void queryClient.invalidateQueries({ queryKey: postQueryKeys.feed });
      void queryClient.invalidateQueries({ queryKey: ['posts', 'user'] });
      queryClient.removeQueries({
        queryKey: postQueryKeys.detail(postId),
        exact: true,
        type: 'inactive',
      });
      notifications.show({
        title: 'Đã xóa bài viết',
        message: 'Bài viết đã được xóa khỏi bảng tin.',
        color: 'gray',
      });
    },
    onError: (error) => {
      notifications.show({
        title: 'Không thể xóa bài viết',
        message: extractApiErrorMessage(error, 'Đã xảy ra lỗi khi xóa bài viết.'),
        color: 'red',
      });
    },
  });
}

export function useTogglePostLike() {
  const queryClient = useQueryClient();
  const requestSeqRef = useRef(0);

  return useMutation({
    mutationFn: (postId: string) => postApi.toggleLike(postId),
    onMutate: async (postId) => {
      const requestSeq = ++requestSeqRef.current;
      await queryClient.cancelQueries({ queryKey: postQueryKeys.all });

      const previousSnapshots = queryClient.getQueriesData<PostInfiniteData>({
        queryKey: postQueryKeys.all,
      });

      updatePostInAllCaches(queryClient, postId, (post) => {
        const nextIsLiked = !post.isLiked;
        return {
          ...post,
          isLiked: nextIsLiked,
          likesCount: Math.max(0, post.likesCount + (nextIsLiked ? 1 : -1)),
        };
      });

      return { previousSnapshots, requestSeq };
    },
    onSuccess: (serverResult, postId, context) => {
      if (context && context.requestSeq !== requestSeqRef.current) {
        return;
      }

      updatePostInAllCaches(queryClient, postId, (post) => ({
        ...post,
        isLiked: serverResult.isLiked,
        likesCount: serverResult.likesCount,
      }));
    },
    onError: (error, _postId, context) => {
      if (context && context.requestSeq !== requestSeqRef.current) {
        return;
      }

      if (context?.previousSnapshots) {
        for (const [queryKey, data] of context.previousSnapshots) {
          queryClient.setQueryData(queryKey, data);
        }
      }

      notifications.show({
        title: 'Không thể thích bài viết',
        message: extractApiErrorMessage(error, 'Vui lòng kiểm tra kết nối mạng và thử lại.'),
        color: 'red',
      });
    },
  });
}
