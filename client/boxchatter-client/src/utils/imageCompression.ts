export interface ImageCompressionOptions {
  /** Maximum pixel length of the longest side. Defaults to 1600px. */
  maxDimension?: number;
  /** Encoding quality in (0, 1]. Defaults to 0.82. */
  quality?: number;
  /** Files smaller than this threshold whose dimensions fit maxDimension are skipped. */
  skipBelowBytes?: number;
}

export const IMAGE_COMPRESSION_PRESETS = {
  avatar: { maxDimension: 512, quality: 0.8, skipBelowBytes: 80 * 1024 },
  groupAvatar: { maxDimension: 512, quality: 0.8, skipBelowBytes: 80 * 1024 },
  cover: { maxDimension: 1440, quality: 0.82, skipBelowBytes: 150 * 1024 },
  post: { maxDimension: 1600, quality: 0.8, skipBelowBytes: 150 * 1024 },
  chat: { maxDimension: 1600, quality: 0.82, skipBelowBytes: 180 * 1024 },
} as const satisfies Record<string, ImageCompressionOptions>;

const COMPRESSIBLE_MIME_TYPES = new Set(['image/jpeg', 'image/jpg', 'image/png', 'image/webp']);
const COMPRESSIBLE_EXTENSIONS = new Set(['.jpg', '.jpeg', '.png', '.webp']);

function getFileExtension(fileName: string): string {
  const dotIndex = fileName.lastIndexOf('.');
  return dotIndex >= 0 ? fileName.slice(dotIndex).toLowerCase() : '';
}

function replaceExtension(fileName: string, newExtension: string): string {
  const dotIndex = fileName.lastIndexOf('.');
  const baseName = dotIndex >= 0 ? fileName.slice(0, dotIndex) : fileName;
  return `${baseName || 'image'}${newExtension}`;
}

function isCompressibleImage(file: File): boolean {
  const ext = getFileExtension(file.name);
  if (ext === '.gif' || file.type === 'image/gif') {
    return false;
  }

  return COMPRESSIBLE_MIME_TYPES.has(file.type.toLowerCase()) || COMPRESSIBLE_EXTENSIONS.has(ext);
}

interface DecodedImageSource {
  source: CanvasImageSource;
  width: number;
  height: number;
  release: () => void;
}

async function decodeImage(file: File): Promise<DecodedImageSource> {
  if (typeof createImageBitmap === 'function') {
    try {
      const bitmap = await createImageBitmap(file, { imageOrientation: 'from-image' });
      return {
        source: bitmap,
        width: bitmap.width,
        height: bitmap.height,
        release: () => bitmap.close(),
      };
    } catch {
      // Fallback to HTMLImageElement when createImageBitmap options are unsupported.
    }
  }

  const objectUrl = URL.createObjectURL(file);
  try {
    const img = await new Promise<HTMLImageElement>((resolve, reject) => {
      const el = new Image();
      el.onload = () => resolve(el);
      el.onerror = () => reject(new Error('Failed to decode image.'));
      el.src = objectUrl;
    });

    return {
      source: img,
      width: img.naturalWidth,
      height: img.naturalHeight,
      release: () => URL.revokeObjectURL(objectUrl),
    };
  } catch (error) {
    URL.revokeObjectURL(objectUrl);
    throw error;
  }
}

function encodeCanvas(
  canvas: HTMLCanvasElement,
  mimeType: string,
  quality: number,
): Promise<Blob | null> {
  return new Promise((resolve) => {
    canvas.toBlob((blob) => resolve(blob), mimeType, quality);
  });
}

/**
 * Resizes and compresses raster images (`jpg`, `png`, `webp`) client-side before upload.
 * - Preserves animated GIFs and non-image files untouched.
 * - Preserves EXIF orientation via `createImageBitmap({ imageOrientation: 'from-image' })`.
 * - Renames the output file extension to match the encoded MIME type so backend magic-byte
 *   validation stays 100% aligned.
 * - Returns the original file if decoding fails or if the compressed output is not smaller.
 */
export async function compressImageForUpload(
  file: File,
  options: ImageCompressionOptions = {},
): Promise<File> {
  if (typeof document === 'undefined' || !isCompressibleImage(file)) {
    return file;
  }

  const maxDimension = options.maxDimension ?? 1600;
  const quality = options.quality ?? 0.82;
  const skipBelowBytes = options.skipBelowBytes ?? 180 * 1024;

  let decoded: DecodedImageSource | null = null;
  try {
    decoded = await decodeImage(file);
    const { width, height } = decoded;
    if (width <= 0 || height <= 0) {
      return file;
    }

    const longestSide = Math.max(width, height);
    const needsResize = longestSide > maxDimension;
    if (!needsResize && file.size <= skipBelowBytes) {
      return file;
    }

    const scale = needsResize ? maxDimension / longestSide : 1;
    const targetWidth = Math.max(1, Math.round(width * scale));
    const targetHeight = Math.max(1, Math.round(height * scale));

    const canvas = document.createElement('canvas');
    canvas.width = targetWidth;
    canvas.height = targetHeight;

    const ctx = canvas.getContext('2d');
    if (!ctx) {
      return file;
    }

    ctx.drawImage(decoded.source, 0, 0, targetWidth, targetHeight);

    // Prefer WebP for smaller payloads; fall back to JPEG if the browser returns PNG/null.
    let outputBlob = await encodeCanvas(canvas, 'image/webp', quality);
    let outputExt = '.webp';
    let outputType = 'image/webp';

    if (!outputBlob || outputBlob.type !== 'image/webp') {
      outputBlob = await encodeCanvas(canvas, 'image/jpeg', quality);
      outputExt = '.jpg';
      outputType = 'image/jpeg';
    }

    if (!outputBlob || outputBlob.size >= file.size) {
      return file;
    }

    const normalizedName = replaceExtension(file.name, outputExt);
    return new File([outputBlob], normalizedName, {
      type: outputType,
      lastModified: file.lastModified,
    });
  } catch {
    return file;
  } finally {
    decoded?.release();
  }
}
