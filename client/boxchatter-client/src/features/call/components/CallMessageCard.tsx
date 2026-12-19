import { Box, Button, Stack, Text } from '@mantine/core';
import { PhoneCall, PhoneIncoming, PhoneMissed, PhoneOff, PhoneOutgoing } from 'lucide-react';
import classes from '@/features/call/components/Call.module.css';
import { getCallStatusLabel } from '@/features/call/utils/callFormat';
import { requestStartVoiceCall } from '@/features/call/utils/callSignalBus';
import { useCallStore } from '@/stores/useCallStore';
import type { CallMessageSummary } from '@/types/call';

interface CallMessageCardProps {
  conversationId: string;
  currentUserId: string;
  call: CallMessageSummary;
}

export function CallMessageCard({ conversationId, currentUserId, call }: CallMessageCardProps) {
  const isInAnotherCall = useCallStore((state) => state.phase !== 'idle');
  const isCaller = call.callerId === currentUserId;
  const isMissedLike =
    call.status === 'Missed' || call.status === 'Rejected' || call.status === 'Busy';
  const label = getCallStatusLabel(call.status, call.durationSeconds);

  const renderIcon = () => {
    if (call.status === 'Missed') {
      return <PhoneMissed size={18} />;
    }
    if (call.status === 'Rejected' || call.status === 'Busy' || call.status === 'Cancelled') {
      return <PhoneOff size={18} />;
    }
    if (isCaller) {
      return <PhoneOutgoing size={18} />;
    }
    return <PhoneIncoming size={18} />;
  };

  const iconBg = isMissedLike
    ? 'light-dark(var(--mantine-color-red-0), var(--mantine-color-dark-5))'
    : 'light-dark(var(--mantine-color-blue-0), var(--mantine-color-dark-5))';
  const iconColor = isMissedLike ? 'var(--mantine-color-red-6)' : 'var(--mantine-color-blue-6)';

  return (
    <Box className={classes.callMessageCard}>
      <Box className={classes.callMessageIcon} style={{ background: iconBg, color: iconColor }}>
        {renderIcon()}
      </Box>

      <Stack gap={2} style={{ flex: 1, minWidth: 0 }}>
        <Text size="sm" fw={600} truncate>
          {isCaller ? 'Cuộc gọi đi' : 'Cuộc gọi đến'}
        </Text>
        <Text size="xs" c={isMissedLike ? 'red' : 'dimmed'} truncate>
          {label}
        </Text>
      </Stack>

      <Button
        size="xs"
        variant="light"
        color="green"
        leftSection={<PhoneCall size={14} />}
        disabled={isInAnotherCall}
        onClick={() => {
          void requestStartVoiceCall(conversationId);
        }}
      >
        Gọi lại
      </Button>
    </Box>
  );
}
