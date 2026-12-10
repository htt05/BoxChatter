export type MediaCategory = 'avatar' | 'cover' | 'post' | 'chat';

export interface MediaUploadResponse {
  url: string;
  publicId: string;
  width?: number | null;
  height?: number | null;
  mediaType: 'image' | 'file';
}
