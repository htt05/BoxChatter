import { useEffect } from 'react';
import { ActionIcon, Box, Group, Text } from '@mantine/core';
import { Maximize2, Mic, MicOff, PhoneOff } from 'lucide-react';
import { UserAvatar } from '@/components/ui/UserAvatar';
import classes from '@/features/call/components/Call.module.css';
import { formatCallDuration } from '@/features/call/utils/callFormat';
import type { CallPhase, CallSession } from '@/types/call';

interface MiniCallBarProps {
  call: CallSession;
  phase: CallPhase;
  currentUserId: string;
  isMuted: boolean;
  elapsedSeconds: number;
  statusText: string | null;
  onExpand: () => void;
  onToggleMute: () => void;
  onHangup: () => void;
}

export function MiniCallBar({
  call,
  phase,
  currentUserId,
  isMuted,
  elapsedSeconds,
  statusText,
  onExpand,
  onToggleMute,
  onHangup,
}: MiniCallBarProps) {
  const peer = call.caller.id === currentUserId ? call.callee : call.caller;
  const label =
    phase === 'active'
      ? formatCallDuration(elapsedSeconds)
      : statusText ?? 'Đang gọi...';

  // Reserve vertical space on mobile so the docked MiniCallBar never overlaps ChatHeader, ReplyBar, or ChatInput.
  useEffect(() => {
    const root = document.documentElement;
    root.style.setProperty('--mini-call-offset', '52px');
    return () => {
      root.style.removeProperty('--mini-call-offset');
    };
  }, []);

  return (
    <Box className={classes.miniBar} onClick={onExpand} role="region" aria-label="Cuộc gọi đang thu nhỏ">
      <Group justify="space-between" gap="sm" wrap="nowrap">
        <Group gap="xs" wrap="nowrap" style={{ minWidth: 0 }}>
          <UserAvatar src={peer.avatarUrl} name={peer.fullName} size={30} />
          <Box style={{ minWidth: 0 }}>
            <Text size="xs" fw={600} c="white" truncate>
              {peer.fullName}
            </Text>
            <Text size="xs" c={phase === 'reconnecting' ? 'orange.3' : 'green.3'} truncate>
              {label}
            </Text>
          </Box>
        </Group>

        <Group gap={6} wrap="nowrap" onClick={(e) => e.stopPropagation()}>
          <ActionIcon
            variant={isMuted ? 'filled' : 'subtle'}
            color={isMuted ? 'orange' : 'gray'}
            size={34}
            radius="xl"
            onClick={onToggleMute}
            aria-label={isMuted ? 'Bật micro' : 'Tắt micro'}
          >
            {isMuted ? <MicOff size={16} /> : <Mic size={16} />}
          </ActionIcon>

          <ActionIcon
            variant="subtle"
            color="gray"
            size={34}
            radius="xl"
            onClick={onExpand}
            aria-label="Mở rộng cuộc gọi"
          >
            <Maximize2 size={16} />
          </ActionIcon>

          <ActionIcon
            variant="filled"
            color="red"
            size={34}
            radius="xl"
            onClick={onHangup}
            aria-label="Kết thúc cuộc gọi"
          >
            <PhoneOff size={16} />
          </ActionIcon>
        </Group>
      </Group>
    </Box>
  );
}
