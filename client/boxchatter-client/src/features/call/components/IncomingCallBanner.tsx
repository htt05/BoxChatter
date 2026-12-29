import { ActionIcon, Box, Group, Stack, Text } from '@mantine/core';
import { Phone, PhoneOff } from 'lucide-react';
import { UserAvatar } from '@/components/ui/UserAvatar';
import classes from '@/features/call/components/Call.module.css';
import type { CallSession } from '@/types/call';

interface IncomingCallBannerProps {
  call: CallSession;
  onAccept: () => void;
  onReject: () => void;
  onExpand: () => void;
}

export function IncomingCallBanner({
  call,
  onAccept,
  onReject,
  onExpand,
}: IncomingCallBannerProps) {
  return (
    <Box
      className={classes.incomingBanner}
      role="alertdialog"
      aria-label="Cuộc gọi đến"
      onClick={onExpand}
    >
      <Group justify="space-between" wrap="nowrap" gap="sm">
        <Group wrap="nowrap" gap="sm" style={{ minWidth: 0, flex: 1 }}>
          <UserAvatar
            src={call.caller.avatarUrl}
            name={call.caller.fullName}
            size={44}
          />
          <Stack gap={2} style={{ minWidth: 0 }}>
            <Text size="sm" fw={700} truncate>
              {call.caller.fullName}
            </Text>
            <Text size="xs" c="green.4" fw={500} truncate>
              Cuộc gọi thoại đến...
            </Text>
          </Stack>
        </Group>

        <Group gap="xs" wrap="nowrap">
          <ActionIcon
            color="red"
            variant="filled"
            size="lg"
            radius="xl"
            onClick={(e) => {
              e.stopPropagation();
              onReject();
            }}
            aria-label="Từ chối cuộc gọi"
          >
            <PhoneOff size={18} />
          </ActionIcon>

          <ActionIcon
            color="green"
            variant="filled"
            size="lg"
            radius="xl"
            onClick={(e) => {
              e.stopPropagation();
              onAccept();
            }}
            aria-label="Nghe cuộc gọi"
          >
            <Phone size={18} />
          </ActionIcon>
        </Group>
      </Group>
    </Box>
  );
}
