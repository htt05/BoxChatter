import { axiosClient } from '@/api/axiosClient';
import type {
  CommentItem,
  CreateCommentRequest,
  CursorPagedResponse,
  UpdateCommentRequest,
} from '@/types/post';

export const commentApi = {
  async getComments(
    postId: string,
    options?: { parentId?: string | null; cursor?: string | null; limit?: number }
  ): Promise<CursorPagedResponse<CommentItem>> {
    const { data } = await axiosClient.get<CursorPagedResponse<CommentItem>>(
      `/api/posts/${postId}/comments`,
      {
        params: {
          parentId: options?.parentId ?? undefined,
          cursor: options?.cursor ?? undefined,
          limit: options?.limit ?? 15,
        },
      }
    );
    return data;
  },

  async createComment(postId: string, payload: CreateCommentRequest): Promise<CommentItem> {
    const { data } = await axiosClient.post<CommentItem>(`/api/posts/${postId}/comments`, payload);
    return data;
  },

  async updateComment(commentId: string, payload: UpdateCommentRequest): Promise<CommentItem> {
    const { data } = await axiosClient.put<CommentItem>(`/api/comments/${commentId}`, payload);
    return data;
  },

  async deleteComment(commentId: string): Promise<void> {
    await axiosClient.delete(`/api/comments/${commentId}`);
  },
};
