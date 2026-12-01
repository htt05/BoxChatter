import { axiosClient } from '@/api/axiosClient';
import type { MediaCategory, MediaUploadResponse } from '@/types/media';

export const mediaApi = {
  async upload(file: File, category: MediaCategory): Promise<MediaUploadResponse> {
    const formData = new FormData();
    formData.append('file', file);
    formData.append('category', category);

    const { data } = await axiosClient.post<MediaUploadResponse>('/api/media/upload', formData, {
      headers: {
        'Content-Type': 'multipart/form-data',
      },
    });
    return data;
  },
};
