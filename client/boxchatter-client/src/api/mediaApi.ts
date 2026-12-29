import { axiosClient } from '@/api/axiosClient';
import type { MediaCategory, MediaUploadResponse } from '@/types/media';

const DEFAULT_UPLOAD_TIMEOUT_MS = 60_000;

export interface MediaUploadOptions {
  timeoutMs?: number;
  signal?: AbortSignal;
  onProgress?: (percent: number) => void;
}

export const mediaApi = {
  async upload(
    file: File,
    category: MediaCategory,
    options: MediaUploadOptions = {},
  ): Promise<MediaUploadResponse> {
    const formData = new FormData();
    formData.append('file', file);
    formData.append('category', category);

    const { data } = await axiosClient.post<MediaUploadResponse>('/api/media/upload', formData, {
      headers: {
        'Content-Type': 'multipart/form-data',
      },
      timeout: options.timeoutMs ?? DEFAULT_UPLOAD_TIMEOUT_MS,
      signal: options.signal,
      onUploadProgress: (progressEvent) => {
        if (!options.onProgress) {
          return;
        }
        const total = progressEvent.total ?? file.size;
        if (total > 0) {
          const percent = Math.min(100, Math.max(0, Math.round((progressEvent.loaded / total) * 100)));
          options.onProgress(percent);
        }
      },
    });
    return data;
  },

  async deleteAsset(publicId: string): Promise<void> {
    if (!publicId || !publicId.trim()) {
      return;
    }

    try {
      await axiosClient.delete('/api/media', {
        params: { publicId: publicId.trim() },
      });
    } catch {
      // Best-effort cleanup when user cancels or removes an uploaded draft attachment.
    }
  },
};
