import { Image, Modal } from '@mantine/core';

interface ImageLightboxModalProps {
  opened: boolean;
  onClose: () => void;
  imageUrl?: string | null;
  title?: string;
}

export function ImageLightboxModal({
  opened,
  onClose,
  imageUrl,
  title = 'Xem ảnh',
}: ImageLightboxModalProps) {
  if (!imageUrl) {
    return null;
  }

  return (
    <Modal opened={opened} onClose={onClose} title={title} size="xl">
      <Image src={imageUrl} alt={title} radius="md" fit="contain" mah="75vh" />
    </Modal>
  );
}
