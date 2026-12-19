import { describe, expect, it } from 'vitest';
import { getOptimizedImageUrl, IMAGE_WIDTH_PRESETS } from '@/utils/mediaUrl';

describe('getOptimizedImageUrl', () => {
  const sampleCloudinaryUrl =
    'https://res.cloudinary.com/xmmkjeec/image/upload/v1797696991/boxchatter/chat/abc/photo.jpg';

  it('injects f_auto,q_auto,w_<width>,c_limit into raw Cloudinary image URLs', () => {
    expect(getOptimizedImageUrl(sampleCloudinaryUrl, IMAGE_WIDTH_PRESETS.chatBubble)).toBe(
      'https://res.cloudinary.com/xmmkjeec/image/upload/f_auto,q_auto,w_600,c_limit/v1797696991/boxchatter/chat/abc/photo.jpg',
    );
    expect(getOptimizedImageUrl(sampleCloudinaryUrl, IMAGE_WIDTH_PRESETS.thumbnail)).toBe(
      'https://res.cloudinary.com/xmmkjeec/image/upload/f_auto,q_auto,w_200,c_limit/v1797696991/boxchatter/chat/abc/photo.jpg',
    );
  });

  it('does not double-transform URLs that already contain Cloudinary transformations', () => {
    const transformed =
      'https://res.cloudinary.com/xmmkjeec/image/upload/f_auto,q_auto,w_400/v1797696991/boxchatter/chat/abc/photo.jpg';
    expect(getOptimizedImageUrl(transformed, 600)).toBe(transformed);
  });

  it('returns blob, data, empty, and non-Cloudinary URLs unchanged', () => {
    expect(getOptimizedImageUrl('blob:https://example.com/123', 200)).toBe(
      'blob:https://example.com/123',
    );
    expect(getOptimizedImageUrl('data:image/png;base64,abc', 200)).toBe(
      'data:image/png;base64,abc',
    );
    expect(getOptimizedImageUrl('https://cdn.example.com/photo.jpg', 200)).toBe(
      'https://cdn.example.com/photo.jpg',
    );
    expect(getOptimizedImageUrl(null, 200)).toBe('');
  });
});
