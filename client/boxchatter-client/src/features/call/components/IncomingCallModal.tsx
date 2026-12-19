import { ActionIcon, Box, Group, Stack, Text } from '@mantine/core';
import { Phone, PhoneOff } from 'lucide-react';
import { UserAvatar } from '@/components/ui/UserAvatar';
import classes from '@/features/call/components/Call.module.css';
import type { CallSession } from '@/types/call';

interface IncomingCallModalProps {
  call: CallSession;
  onAccept: () => void;
  onReject: () => void;
}

export function IncomingCallModal({ call, onAccept, onReject }: IncomingCallModalProps) {
  return (
    <Box className={classes.overlayBackdrop} role="dialog" aria-modal="true" aria-label="Cuộc gọi đến">
      <Box className={classes.callCard}>
        <Stack align="center" gap="md">
          <Text size="xs" tt="uppercase" fw={600} c="dimmed" lts={0.8}>
            Cuộc gọi thoại đến
          </Text>
          <Box className={`${classes.avatarRing} ${classes.avatarRingPulse}`}>
            <UserAvatar
              src={call.caller.avatarUrl}
              name={call.caller.fullName}
              size={96}
            />
          </Box>
          <Stack align="center" gap={4}>
            <Text size="xl" fw={700} ta="center">
              {call.caller.fullName}
            </Text>
            <Text size="sm" c="dimmed">
              @{call.caller.username}
            </Text>
          </Stack>
        </Stack>

        <Group gap={40} justify="center">
          <Stack align="center" gap={6}>
            <ActionIcon
              color="red"
              variant="filled"
              className={classes.actionButton}
              onClick={onReject}
              aria-label="Từ chối cuộc gọi"
            >
              <PhoneOff size={24} />
            </ActionIcon>
            <Text size="xs" c="dimmed">
              Từ chối
            </Text>
          </Stack>

          <Stack align="center" gap={6}>
            <ActionIcon
              color="green"
              variant="filled"
              className={classes.actionButton}
              onClick={onAccept}
              aria-label="Nhấc máy"
            >
              <Phone size={24} />
            </ActionIcon>
            <Text size="xs" c="dimmed">
              Nhấc máy
            </Text>
          </Stack>
        </Group>
      </Box>
    </Box>
  );
}
