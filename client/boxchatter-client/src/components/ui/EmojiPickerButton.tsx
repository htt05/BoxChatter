import { lazy, Suspense, useState } from 'react';
import {
  ActionIcon,
  Center,
  Loader,
  type MantineSize,
  Popover,
  type PopoverProps,
  Tooltip,
  useComputedColorScheme,
} from '@mantine/core';
import { useMediaQuery } from '@mantine/hooks';
import type { EmojiClickData } from 'emoji-picker-react';
import { Smile } from 'lucide-react';

const LazyEmojiPicker = lazy(() => import('emoji-picker-react'));

interface EmojiPickerButtonProps {
  onSelectEmoji: (emoji: string) => void;
  disabled?: boolean;
  size?: MantineSize | number;
  iconSize?: number;
  position?: PopoverProps['position'];
  tooltipLabel?: string;
  ariaLabel?: string;
}

export function EmojiPickerButton({
  onSelectEmoji,
  disabled = false,
  size = 'lg',
  iconSize = 18,
  position = 'top-start',
  tooltipLabel = 'Biểu tượng cảm xúc',
  ariaLabel = 'Chọn biểu cảm',
}: EmojiPickerButtonProps) {
  const [opened, setOpened] = useState(false);
  const computedColorScheme = useComputedColorScheme('light');
  const isSmallMobile = useMediaQuery('(max-width: 420px)') ?? false;
  const pickerWidth = isSmallMobile ? 288 : 320;
  const pickerHeight = isSmallMobile ? 340 : 380;

  const handleEmojiClick = (emojiData: EmojiClickData) => {
    onSelectEmoji(emojiData.emoji);
  };

  return (
    <Popover
      opened={opened}
      onChange={setOpened}
      position={position}
      withinPortal
      trapFocus={false}
      shadow="md"
      zIndex={400}
    >
      <Popover.Target>
        <Tooltip label={tooltipLabel} disabled={opened || disabled}>
          <ActionIcon
            variant={opened ? 'light' : 'subtle'}
            size={size}
            disabled={disabled}
            onClick={() => setOpened((prev) => !prev)}
            aria-label={ariaLabel}
          >
            <Smile size={iconSize} />
          </ActionIcon>
        </Tooltip>
      </Popover.Target>

      <Popover.Dropdown
        p={0}
        style={{
          border: 'none',
          background: 'transparent',
          maxWidth: 'calc(100vw - 24px)',
        }}
      >
        {opened && (
          <Suspense
            fallback={
              <Center
                w={pickerWidth}
                h={pickerHeight}
                bg="var(--mantine-color-body)"
                style={{ borderRadius: 8 }}
              >
                <Loader size="sm" />
              </Center>
            }
          >
            <LazyEmojiPicker
              theme={computedColorScheme === 'dark' ? ('dark' as never) : ('light' as never)}
              onEmojiClick={handleEmojiClick}
              lazyLoadEmojis
              width={pickerWidth}
              height={pickerHeight}
              searchPlaceholder="Tìm emoji..."
              previewConfig={{ showPreview: false }}
            />
          </Suspense>
        )}
      </Popover.Dropdown>
    </Popover>
  );
}
