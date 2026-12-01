import {
  useInfiniteQuery,
  useMutation,
  useQueryClient,
} from '@tanstack/react-query';
import { notifications } from '@mantine/notifications';
import { commentApi } from '@/api/commentApi';
import { updatePostInAllCaches } from '@/features/feed/hooks/usePosts';
import type { CreateCommentRequest, UpdateCommentRequest } from '@/types/post';
import { extractApiErrorMessage } from '@/utils/errorMessage';

export const commentQueryKeys = {
  byPost: (postId: string) => ['comments', 'post', postId] as const,
  replies: (postId: string, parentId: string) =>
    ['comments', 'post', postId, 'replies', parentId] as const,
};

export function usePostComments(postId: string, enabled = false) {
  return useInfiniteQuery({
    queryKey: commentQueryKeys.byPost(postId),
    queryFn: ({ pageParam }) => commentApi.getComments(postId, { cursor: pageParam, limit: 15 }),
    initialPageParam: null as string | null,
    getNextPageParam: (lastPage) => (lastPage.hasMore ? (lastPage.nextCursor ?? null) : undefined),
    enabled: Boolean(postId) && enabled,
  });
}

export function useCommentReplies(postId: string, parentId: string, enabled = false) {
  return useInfiniteQuery({
    queryKey: commentQueryKeys.replies(postId, parentId),
    queryFn: ({ pageParam }) =>
      commentApi.getComments(postId, { parentId, cursor: pageParam, limit: 15 }),
    initialPageParam: null as string | null,
    getNextPageParam: (lastPage) => (lastPage.hasMore ? (lastPage.nextCursor ?? null) : undefined),
    enabled: Boolean(postId) && Boolean(parentId) && enabled,
  });
}

export function useCreateComment(postId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: CreateCommentRequest) => commentApi.createComment(postId, payload),
    onSuccess: (created) => {
      void queryClient.invalidateQueries({ queryKey: commentQueryKeys.byPost(postId) });
      if (created.parentCommentId) {
        void queryClient.invalidateQueries({
          queryKey: commentQueryKeys.replies(postId, created.parentCommentId),
        });
      }

      updatePostInAllCaches(queryClient, postId, (post) => ({
        ...post,
        commentsCount: post.commentsCount + 1,
      }));
    },
    onError: (error) => {
      notifications.show({
        title: 'Không thể gửi bình luận',
        message: extractApiErrorMessage(error, 'Đã xảy ra lỗi khi gửi bình luận.'),
        color: 'red',
      });
    },
  });
}

export function useUpdateComment(postId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ commentId, payload }: { commentId: string; payload: UpdateCommentRequest }) =>
      commentApi.updateComment(commentId, payload),
    onSuccess: (updated) => {
      void queryClient.invalidateQueries({ queryKey: commentQueryKeys.byPost(postId) });
      if (updated.parentCommentId) {
        void queryClient.invalidateQueries({
          queryKey: commentQueryKeys.replies(postId, updated.parentCommentId),
        });
      }
    },
    onError: (error) => {
      notifications.show({
        title: 'Không thể sửa bình luận',
        message: extractApiErrorMessage(error, 'Đã xảy ra lỗi khi sửa bình luận.'),
        color: 'red',
      });
    },
  });
}

export function useDeleteComment(postId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      commentId,
    }: {
      commentId: string;
      parentCommentId?: string | null;
      deletedCount?: number;
    }) => commentApi.deleteComment(commentId),
    onSuccess: (_data, variables) => {
      void queryClient.invalidateQueries({ queryKey: commentQueryKeys.byPost(postId) });
      if (variables.parentCommentId) {
        void queryClient.invalidateQueries({
          queryKey: commentQueryKeys.replies(postId, variables.parentCommentId),
        });
      }

      const decrement = variables.deletedCount ?? 1;
      updatePostInAllCaches(queryClient, postId, (post) => ({
        ...post,
        commentsCount: Math.max(0, post.commentsCount - decrement),
      }));
    },
    onError: (error) => {
      notifications.show({
        title: 'Không thể xóa bình luận',
        message: extractApiErrorMessage(error, 'Đã xảy ra lỗi khi xóa bình luận.'),
        color: 'red',
      });
    },
  });
}
