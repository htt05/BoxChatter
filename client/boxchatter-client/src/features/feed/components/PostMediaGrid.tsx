import { Box, SimpleGrid } from '@mantine/core';
import type { PostMediaItem } from '@/types/post';
import { getOptimizedImageUrl, IMAGE_WIDTH_PRESETS } from '@/utils/mediaUrl';
import classes from './PostCard.module.css';

const FEED_SINGLE_IMAGE_WIDTH = 800;

interface PostMediaGridProps {
  mediaItems: PostMediaItem[];
  onImageClick: (index: number) => void;
}

export function PostMediaGrid({ mediaItems, onImageClick }: PostMediaGridProps) {
  if (mediaItems.length === 0) {
    return null;
  }

  if (mediaItems.length === 1) {
    const item = mediaItems[0];
    const hasDimensions =
      typeof item.width === 'number' &&
      item.width > 0 &&
      typeof item.height === 'number' &&
      item.height > 0;
    return (
      <Box
        className={classes.mediaTile}
        mah={460}
        style={
          hasDimensions
            ? { aspectRatio: `${item.width} / ${item.height}` }
            : undefined
        }
        onClick={() => onImageClick(0)}
        role="button"
        tabIndex={0}
        onKeyDown={(e) => e.key === 'Enter' && onImageClick(0)}
      >
        <img
          src={getOptimizedImageUrl(item.url, FEED_SINGLE_IMAGE_WIDTH)}
          alt="Ảnh bài viết"
          width={hasDimensions ? item.width! : undefined}
          height={hasDimensions ? item.height! : undefined}
          loading="lazy"
          decoding="async"
          className={classes.mediaImage}
          referrerPolicy="no-referrer"
        />
      </Box>
    );
  }

  if (mediaItems.length === 2) {
    return (
      <SimpleGrid cols={2} spacing={6}>
        {mediaItems.map((item, idx) => (
          <Box
            key={item.id}
            className={classes.mediaTile}
            h={260}
            onClick={() => onImageClick(idx)}
            role="button"
            tabIndex={0}
            onKeyDown={(e) => e.key === 'Enter' && onImageClick(idx)}
          >
            <img
              src={getOptimizedImageUrl(item.url, IMAGE_WIDTH_PRESETS.chatBubble)}
              alt={`Ảnh ${idx + 1}`}
              loading="lazy"
              decoding="async"
              className={classes.mediaImage}
              referrerPolicy="no-referrer"
            />
          </Box>
        ))}
      </SimpleGrid>
    );
  }

  if (mediaItems.length === 3) {
    return (
      <SimpleGrid cols={2} spacing={6}>
        <Box
          className={classes.mediaTile}
          h={320}
          onClick={() => onImageClick(0)}
          role="button"
          tabIndex={0}
          onKeyDown={(e) => e.key === 'Enter' && onImageClick(0)}
        >
          <img
            src={getOptimizedImageUrl(mediaItems[0].url, IMAGE_WIDTH_PRESETS.chatBubble)}
            alt="Ảnh 1"
            loading="lazy"
            decoding="async"
            className={classes.mediaImage}
            referrerPolicy="no-referrer"
          />
        </Box>
        <Box display="grid" style={{ gridTemplateRows: '1fr 1fr', gap: 6 }} h={320}>
          {mediaItems.slice(1, 3).map((item, idx) => (
            <Box
              key={item.id}
              className={classes.mediaTile}
              onClick={() => onImageClick(idx + 1)}
              role="button"
              tabIndex={0}
              onKeyDown={(e) => e.key === 'Enter' && onImageClick(idx + 1)}
            >
              <img
                src={getOptimizedImageUrl(item.url, IMAGE_WIDTH_PRESETS.chatBubble)}
                alt={`Ảnh ${idx + 2}`}
                loading="lazy"
                decoding="async"
                className={classes.mediaImage}
                referrerPolicy="no-referrer"
              />
            </Box>
          ))}
        </Box>
      </SimpleGrid>
    );
  }

  const visibleItems = mediaItems.slice(0, 4);
  const remainingCount = mediaItems.length - 4;

  return (
    <SimpleGrid cols={2} spacing={6}>
      {visibleItems.map((item, idx) => {
        const showMoreOverlay = idx === 3 && remainingCount > 0;
        return (
          <Box
            key={item.id}
            className={classes.mediaTile}
            h={210}
            onClick={() => onImageClick(idx)}
            role="button"
            tabIndex={0}
            onKeyDown={(e) => e.key === 'Enter' && onImageClick(idx)}
          >
            <img
              src={getOptimizedImageUrl(item.url, IMAGE_WIDTH_PRESETS.chatBubble)}
              alt={`Ảnh ${idx + 1}`}
              loading="lazy"
              decoding="async"
              className={classes.mediaImage}
              referrerPolicy="no-referrer"
            />
            {showMoreOverlay && (
              <div className={classes.moreOverlay}>+{remainingCount}</div>
            )}
          </Box>
        );
      })}
    </SimpleGrid>
  );
}
