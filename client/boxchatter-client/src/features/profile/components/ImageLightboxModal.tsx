import { useEffect, useState } from 'react';
import { ActionIcon, Box, Group, Image, Modal, Text } from '@mantine/core';
import { ChevronLeft, ChevronRight } from 'lucide-react';
import { useIsMobile } from '@/hooks/useResponsive';
import { getOptimizedImageUrl, IMAGE_WIDTH_PRESETS } from '@/utils/mediaUrl';

export interface LightboxImageItem {
  url: string;
  title?: string;
}

interface ImageLightboxModalProps {
  opened: boolean;
  onClose: () => void;
  imageUrl?: string | null;
  title?: string;
  images?: LightboxImageItem[];
  initialIndex?: number;
}

function LightboxBody({
  resolvedImages,
  initialIndex,
  defaultTitle,
}: {
  resolvedImages: LightboxImageItem[];
  initialIndex: number;
  defaultTitle: string;
}) {
  const safeInitial = Math.min(Math.max(0, initialIndex), Math.max(0, resolvedImages.length - 1));
  const [currentIndex, setCurrentIndex] = useState(safeInitial);
  const hasMultiple = resolvedImages.length > 1;

  useEffect(() => {
    if (!hasMultiple) {
      return;
    }

    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'ArrowLeft') {
        setCurrentIndex((prev) => (prev - 1 + resolvedImages.length) % resolvedImages.length);
      } else if (event.key === 'ArrowRight') {
        setCurrentIndex((prev) => (prev + 1) % resolvedImages.length);
      }
    };

    window.addEventListener('keydown', handleKeyDown);
    return () => window.removeEventListener('keydown', handleKeyDown);
  }, [hasMultiple, resolvedImages.length]);

  const activeItem = resolvedImages[currentIndex] ?? resolvedImages[0];

  return (
    <StackWrapper
      title={activeItem.title ?? defaultTitle}
      indexLabel={hasMultiple ? `(${currentIndex + 1} / ${resolvedImages.length})` : undefined}
    >
      <Box pos="relative">
        <Image
          src={getOptimizedImageUrl(activeItem.url, IMAGE_WIDTH_PRESETS.lightbox)}
          alt={activeItem.title ?? defaultTitle}
          radius="md"
          fit="contain"
          mah="75vh"
        />

        {hasMultiple && (
          <>
            <ActionIcon
              variant="filled"
              color="dark"
              size={44}
              radius="xl"
              pos="absolute"
              top="50%"
              left={8}
              style={{ transform: 'translateY(-50%)' }}
              onClick={() =>
                setCurrentIndex((prev) => (prev - 1 + resolvedImages.length) % resolvedImages.length)
              }
              aria-label="Ảnh trước"
            >
              <ChevronLeft size={22} />
            </ActionIcon>

            <ActionIcon
              variant="filled"
              color="dark"
              size={44}
              radius="xl"
              pos="absolute"
              top="50%"
              right={8}
              style={{ transform: 'translateY(-50%)' }}
              onClick={() => setCurrentIndex((prev) => (prev + 1) % resolvedImages.length)}
              aria-label="Ảnh tiếp theo"
            >
              <ChevronRight size={22} />
            </ActionIcon>
          </>
        )}
      </Box>
    </StackWrapper>
  );
}

function StackWrapper({
  title,
  indexLabel,
  children,
}: {
  title: string;
  indexLabel?: string;
  children: React.ReactNode;
}) {
  return (
    <>
      <Group gap="xs" mb="sm">
        <Text fw={600} size="sm">
          {title}
        </Text>
        {indexLabel && (
          <Text size="xs" c="dimmed">
            {indexLabel}
          </Text>
        )}
      </Group>
      {children}
    </>
  );
}

export function ImageLightboxModal({
  opened,
  onClose,
  imageUrl,
  title = 'Xem ảnh',
  images,
  initialIndex = 0,
}: ImageLightboxModalProps) {
  const isMobile = useIsMobile();
  const resolvedImages: LightboxImageItem[] =
    images && images.length > 0
      ? images
      : imageUrl
        ? [{ url: imageUrl, title }]
        : [];

  if (resolvedImages.length === 0) {
    return null;
  }

  return (
    <Modal
      opened={opened}
      onClose={onClose}
      withCloseButton
      size="xl"
      fullScreen={isMobile}
      closeButtonProps={{ size: isMobile ? 'xl' : 'lg', 'aria-label': 'Đóng' }}
    >
      {opened && (
        <LightboxBody
          key={`${initialIndex}-${resolvedImages.length}`}
          resolvedImages={resolvedImages}
          initialIndex={initialIndex}
          defaultTitle={title}
        />
      )}
    </Modal>
  );
}
