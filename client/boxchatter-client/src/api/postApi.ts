import { axiosClient } from '@/api/axiosClient';
import type {
  CreatePostRequest,
  CursorPagedResponse,
  PostItem,
  PostLikeResponse,
  UpdatePostRequest,
} from '@/types/post';

export const postApi = {
  async getFeed(cursor?: string | null, limit = 10): Promise<CursorPagedResponse<PostItem>> {
    const { data } = await axiosClient.get<CursorPagedResponse<PostItem>>('/api/posts/feed', {
      params: { cursor: cursor ?? undefined, limit },
    });
    return data;
  },

  async getUserPosts(
    userId: string,
    cursor?: string | null,
    limit = 10
  ): Promise<CursorPagedResponse<PostItem>> {
    const { data } = await axiosClient.get<CursorPagedResponse<PostItem>>(
      `/api/users/${userId}/posts`,
      {
        params: { cursor: cursor ?? undefined, limit },
      }
    );
    return data;
  },

  async getPostById(postId: string): Promise<PostItem> {
    const { data } = await axiosClient.get<PostItem>(`/api/posts/${postId}`);
    return data;
  },

  async createPost(payload: CreatePostRequest): Promise<PostItem> {
    const { data } = await axiosClient.post<PostItem>('/api/posts', payload);
    return data;
  },

  async updatePost(postId: string, payload: UpdatePostRequest): Promise<PostItem> {
    const { data } = await axiosClient.put<PostItem>(`/api/posts/${postId}`, payload);
    return data;
  },

  async deletePost(postId: string): Promise<void> {
    await axiosClient.delete(`/api/posts/${postId}`);
  },

  async toggleLike(postId: string): Promise<PostLikeResponse> {
    const { data } = await axiosClient.post<PostLikeResponse>(`/api/posts/${postId}/like`);
    return data;
  },
};
