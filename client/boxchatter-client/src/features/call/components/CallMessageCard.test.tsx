import { MantineProvider } from '@mantine/core';
import { fireEvent, render, screen } from '@testing-library/react';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { CallMessageCard } from '@/features/call/components/CallMessageCard';
import { registerStartCallRequester } from '@/features/call/utils/callSignalBus';
import { useCallStore } from '@/stores/useCallStore';

function renderWithMantine(ui: React.ReactElement) {
  return render(<MantineProvider>{ui}</MantineProvider>);
}

describe('CallMessageCard', () => {
  beforeEach(() => {
    useCallStore.getState().resetCall();
  });

  it('renders ended call duration and triggers callback on click', () => {
    const startSpy = vi.fn().mockResolvedValue(undefined);
    const unregister = registerStartCallRequester(startSpy);

    renderWithMantine(
      <CallMessageCard
        conversationId="conv-123"
        currentUserId="user-a"
        call={{
          callId: 'call-1',
          callerId: 'user-a',
          calleeId: 'user-b',
          status: 'Ended',
          endReason: 'NormalHangup',
          durationSeconds: 125,
        }}
      />,
    );

    expect(screen.getByText('Cuộc gọi đi')).toBeInTheDocument();
    expect(screen.getByText('02:05')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: 'Gọi lại' }));
    expect(startSpy).toHaveBeenCalledWith('conv-123');

    unregister();
  });

  it('renders missed incoming call label', () => {
    renderWithMantine(
      <CallMessageCard
        conversationId="conv-123"
        currentUserId="user-b"
        call={{
          callId: 'call-2',
          callerId: 'user-a',
          calleeId: 'user-b',
          status: 'Missed',
          endReason: 'NoAnswerTimeout',
          durationSeconds: 0,
        }}
      />,
    );

    expect(screen.getByText('Cuộc gọi đến')).toBeInTheDocument();
    expect(screen.getByText('Cuộc gọi nhỡ')).toBeInTheDocument();
  });
});
