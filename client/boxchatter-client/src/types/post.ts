export type PostPrivacy = 'Public' | 'Friends' | 'OnlyMe';

export type MediaType = 'Image' | 'Video';

export interface PostAuthor {
  id: string;
  username: string;
  fullName: string;
  avatarUrl?: string | null;
  isOnline: boolean;
}

export interface PostMediaItem {
  id: string;
  url: string;
  publicId?: string | null;
  mediaType: MediaType;
  width?: number | null;
  height?: number | null;
  sortOrder: number;
}

export interface PostItem {
  id: string;
  author: PostAuthor;
  content?: string | null;
  privacy: PostPrivacy;
  mediaItems: PostMediaItem[];
  likesCount: number;
  commentsCount: number;
  isLiked: boolean;
  createdAt: string;
  updatedAt?: string | null;
  externalSource?: string | null;
  externalSourceName?: string | null;
  externalUrl?: string | null;
}

export interface CursorPagedResponse<T> {
  items: T[];
  nextCursor?: string | null;
  hasMore: boolean;
}

export interface PostLikeResponse {
  isLiked: boolean;
  likesCount: number;
}

export interface PostMediaItemRequest {
  id?: string | null;
  url: string;
  publicId?: string | null;
  mediaType: MediaType;
  width?: number | null;
  height?: number | null;
  sortOrder: number;
}

export interface CreatePostRequest {
  content?: string | null;
  privacy: PostPrivacy;
  mediaItems: PostMediaItemRequest[];
}

export interface UpdatePostRequest {
  content?: string | null;
  privacy: PostPrivacy;
  mediaItems: PostMediaItemRequest[];
}

export interface CommentItem {
  id: string;
  postId: string;
  parentCommentId?: string | null;
  author: PostAuthor;
  content: string;
  createdAt: string;
  updatedAt?: string | null;
  repliesCount: number;
  replies: CommentItem[];
}

export interface CreateCommentRequest {
  content: string;
  parentCommentId?: string | null;
}

export interface UpdateCommentRequest {
  content: string;
}
