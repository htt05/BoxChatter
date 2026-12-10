import { Box, SimpleGrid } from '@mantine/core';
import type { PostMediaItem } from '@/types/post';
import { resolveMediaUrl } from '@/utils/mediaUrl';
import classes from './PostCard.module.css';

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
    return (
      <Box
        className={classes.mediaTile}
        mah={460}
        onClick={() => onImageClick(0)}
        role="button"
        tabIndex={0}
        onKeyDown={(e) => e.key === 'Enter' && onImageClick(0)}
      >
        <img src={resolveMediaUrl(item.url)} alt="Ảnh bài viết" className={classes.mediaImage} referrerPolicy="no-referrer" />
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
            <img src={resolveMediaUrl(item.url)} alt={`Ảnh ${idx + 1}`} className={classes.mediaImage} referrerPolicy="no-referrer" />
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
          <img src={resolveMediaUrl(mediaItems[0].url)} alt="Ảnh 1" className={classes.mediaImage} referrerPolicy="no-referrer" />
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
              <img src={resolveMediaUrl(item.url)} alt={`Ảnh ${idx + 2}`} className={classes.mediaImage} referrerPolicy="no-referrer" />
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
            <img src={resolveMediaUrl(item.url)} alt={`Ảnh ${idx + 1}`} className={classes.mediaImage} referrerPolicy="no-referrer" />
            {showMoreOverlay && (
              <div className={classes.moreOverlay}>+{remainingCount}</div>
            )}
          </Box>
        );
      })}
    </SimpleGrid>
  );
}
