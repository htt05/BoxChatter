const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5000').replace(/\/+$/, '');
const CLOUDINARY_UPLOAD_SEGMENT = '/image/upload/';

export const IMAGE_WIDTH_PRESETS = {
  thumbnail: 200,
  chatBubble: 600,
  lightbox: 1600,
} as const;

export function resolveMediaUrl(url?: string | null): string {
  if (!url) {
    return '';
  }

  if (url.startsWith('/uploads/')) {
    return `${API_BASE_URL}${url}`;
  }

  return url;
}

/**
 * Injects Cloudinary delivery transformations (`f_auto,q_auto,w_<width>,c_limit`) so the CDN
 * serves appropriately sized WebP/AVIF assets instead of raw multi-megabyte originals.
 * Non-Cloudinary, data/blob, or already-transformed URLs are returned unchanged.
 */
export function getOptimizedImageUrl(
  url?: string | null,
  maxWidth: number = IMAGE_WIDTH_PRESETS.chatBubble,
): string {
  const resolved = resolveMediaUrl(url);
  if (!resolved) {
    return '';
  }

  if (resolved.startsWith('blob:') || resolved.startsWith('data:')) {
    return resolved;
  }

  if (!resolved.includes('res.cloudinary.com') || !resolved.includes(CLOUDINARY_UPLOAD_SEGMENT)) {
    return resolved;
  }

  const markerIndex = resolved.indexOf(CLOUDINARY_UPLOAD_SEGMENT);
  const afterUpload = resolved.slice(markerIndex + CLOUDINARY_UPLOAD_SEGMENT.length);
  const firstSegment = afterUpload.split('/')[0] ?? '';

  // Skip if a transformation segment is already present (e.g. `f_auto,...`, `w_400`, `c_limit`).
  const isVersionSegment = /^v\d+$/.test(firstSegment);
  if (firstSegment && !isVersionSegment && firstSegment.includes('_')) {
    return resolved;
  }

  const width = Math.max(50, Math.round(maxWidth));
  const transform = `f_auto,q_auto,w_${width},c_limit/`;
  return (
    resolved.slice(0, markerIndex + CLOUDINARY_UPLOAD_SEGMENT.length) +
    transform +
    afterUpload
  );
}
