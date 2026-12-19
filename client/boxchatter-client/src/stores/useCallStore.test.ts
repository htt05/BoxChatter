import { beforeEach, describe, expect, it } from 'vitest';
import { useCallStore } from '@/stores/useCallStore';
import type { CallSession } from '@/types/call';

const sampleCall: CallSession = {
  id: 'call-1',
  conversationId: 'conv-1',
  caller: {
    id: 'user-a',
    username: 'alice',
    fullName: 'Alice',
  },
  callee: {
    id: 'user-b',
    username: 'bob',
    fullName: 'Bob',
  },
  status: 'Ringing',
  endReason: 'None',
  startedAt: '2026-12-19T12:00:00Z',
  durationSeconds: 0,
};

describe('useCallStore', () => {
  beforeEach(() => {
    useCallStore.getState().resetCall();
  });

  it('transitions from idle to outgoing_ringing, connecting, active, and back to idle', () => {
    useCallStore.getState().startOutgoing(sampleCall);
    expect(useCallStore.getState().phase).toBe('outgoing_ringing');
    expect(useCallStore.getState().call?.id).toBe('call-1');

    useCallStore.getState().markConnecting({ ...sampleCall, status: 'Active' });
    expect(useCallStore.getState().phase).toBe('connecting');

    useCallStore.getState().markActive();
    expect(useCallStore.getState().phase).toBe('active');
    expect(useCallStore.getState().statusText).toBeNull();

    useCallStore.getState().resetCall();
    expect(useCallStore.getState().phase).toBe('idle');
    expect(useCallStore.getState().call).toBeNull();
  });

  it('toggles mute and minimize states independently', () => {
    useCallStore.getState().startOutgoing(sampleCall);
    expect(useCallStore.getState().isMuted).toBe(false);
    expect(useCallStore.getState().isMinimized).toBe(false);

    useCallStore.getState().toggleMuted();
    useCallStore.getState().setMinimized(true);

    expect(useCallStore.getState().isMuted).toBe(true);
    expect(useCallStore.getState().isMinimized).toBe(true);
  });

  it('clears ringing incoming call when answered elsewhere', () => {
    useCallStore.getState().receiveIncoming(sampleCall);
    expect(useCallStore.getState().phase).toBe('incoming_ringing');

    useCallStore.getState().handleAnsweredElsewhere('other-call');
    expect(useCallStore.getState().phase).toBe('incoming_ringing');

    useCallStore.getState().handleAnsweredElsewhere('call-1');
    expect(useCallStore.getState().phase).toBe('idle');
    expect(useCallStore.getState().call).toBeNull();
  });
});
