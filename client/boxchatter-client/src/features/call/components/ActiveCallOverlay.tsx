import { ActionIcon, Box, Group, Stack, Text, Tooltip } from '@mantine/core';
import { Mic, MicOff, Minimize2, PhoneOff } from 'lucide-react';
import { UserAvatar } from '@/components/ui/UserAvatar';
import classes from '@/features/call/components/Call.module.css';
import { formatCallDuration } from '@/features/call/utils/callFormat';
import type { CallPhase, CallSession } from '@/types/call';

interface ActiveCallOverlayProps {
  call: CallSession;
  phase: CallPhase;
  currentUserId: string;
  isMuted: boolean;
  elapsedSeconds: number;
  statusText: string | null;
  onToggleMute: () => void;
  onMinimize: () => void;
  onHangup: () => void;
}

export function ActiveCallOverlay({
  call,
  phase,
  currentUserId,
  isMuted,
  elapsedSeconds,
  statusText,
  onToggleMute,
  onMinimize,
  onHangup,
}: ActiveCallOverlayProps) {
  const peer = call.caller.id === currentUserId ? call.callee : call.caller;
  const isRinging = phase === 'outgoing_ringing';
  const showTimer = phase === 'active' || phase === 'reconnecting';
  const subtitle = showTimer
    ? phase === 'reconnecting'
      ? statusText ?? 'Đang kết nối lại...'
      : formatCallDuration(elapsedSeconds)
    : statusText ?? 'Đang kết nối...';

  return (
    <Box className={classes.overlayBackdrop} role="dialog" aria-modal="true" aria-label="Đang gọi thoại">
      <Box className={classes.callCard}>
        <Stack align="center" gap="md" w="100%">
          <Group justify="space-between" w="100%">
            <Text size="xs" tt="uppercase" fw={600} c="dimmed">
              BoxChatter Voice
            </Text>
            <Tooltip label="Thu nhỏ cuộc gọi">
              <ActionIcon
                variant="subtle"
                color="gray"
                size={44}
                onClick={onMinimize}
                aria-label="Thu nhỏ cuộc gọi"
              >
                <Minimize2 size={18} />
              </ActionIcon>
            </Tooltip>
          </Group>

          <Box className={`${classes.avatarRing} ${isRinging ? classes.avatarRingPulse : ''}`}>
            <UserAvatar src={peer.avatarUrl} name={peer.fullName} size={96} />
          </Box>

          <Stack align="center" gap={4}>
            <Text size="xl" fw={700} ta="center">
              {peer.fullName}
            </Text>
            <Text
              size="sm"
              fw={showTimer ? 600 : 400}
              c={phase === 'reconnecting' ? 'orange' : 'dimmed'}
            >
              {subtitle}
            </Text>
          </Stack>
        </Stack>

        <Group gap={28} justify="center">
          <Stack align="center" gap={6}>
            <ActionIcon
              variant={isMuted ? 'filled' : 'light'}
              color={isMuted ? 'orange' : 'gray'}
              className={classes.actionButton}
              onClick={onToggleMute}
              aria-label={isMuted ? 'Bật micro' : 'Tắt micro'}
            >
              {isMuted ? <MicOff size={22} /> : <Mic size={22} />}
            </ActionIcon>
            <Text size="xs" c="dimmed">
              {isMuted ? 'Đã tắt mic' : 'Tắt mic'}
            </Text>
          </Stack>

          <Stack align="center" gap={6}>
            <ActionIcon
              color="red"
              variant="filled"
              className={classes.actionButton}
              onClick={onHangup}
              aria-label="Kết thúc cuộc gọi"
            >
              <PhoneOff size={24} />
            </ActionIcon>
            <Text size="xs" c="dimmed">
              Kết thúc
            </Text>
          </Stack>
        </Group>
      </Box>
    </Box>
  );
}
