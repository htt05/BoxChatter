import { create } from 'zustand';
import type { CallPhase, CallSession } from '@/types/call';

interface CallState {
  phase: CallPhase;
  call: CallSession | null;
  isMuted: boolean;
  isMinimized: boolean;
  elapsedSeconds: number;
  statusText: string | null;

  startOutgoing: (call: CallSession) => void;
  receiveIncoming: (call: CallSession) => void;
  markConnecting: (call: CallSession) => void;
  markActive: (call?: CallSession) => void;
  markReconnecting: (message?: string) => void;
  toggleMuted: () => void;
  setMuted: (muted: boolean) => void;
  setMinimized: (minimized: boolean) => void;
  setElapsedSeconds: (seconds: number) => void;
  handleAnsweredElsewhere: (callId: string) => void;
  resetCall: () => void;
}

export const useCallStore = create<CallState>((set) => ({
  phase: 'idle',
  call: null,
  isMuted: false,
  isMinimized: false,
  elapsedSeconds: 0,
  statusText: null,

  startOutgoing: (call) =>
    set({
      phase: 'outgoing_ringing',
      call,
      isMuted: false,
      isMinimized: false,
      elapsedSeconds: 0,
      statusText: 'Đang gọi...',
    }),

  receiveIncoming: (call) =>
    set({
      phase: 'incoming_ringing',
      call,
      isMuted: false,
      isMinimized: false,
      elapsedSeconds: 0,
      statusText: 'Cuộc gọi thoại đến...',
    }),

  markConnecting: (call) =>
    set({
      phase: 'connecting',
      call,
      statusText: 'Đang kết nối...',
    }),

  markActive: (call) =>
    set((state) => ({
      phase: 'active',
      call: call ?? state.call,
      statusText: null,
    })),

  markReconnecting: (message = 'Mất kết nối, đang thử lại...') =>
    set({
      phase: 'reconnecting',
      statusText: message,
    }),

  toggleMuted: () => set((state) => ({ isMuted: !state.isMuted })),

  setMuted: (muted) => set({ isMuted: muted }),

  setMinimized: (minimized) => set({ isMinimized: minimized }),

  setElapsedSeconds: (seconds) => set({ elapsedSeconds: Math.max(0, seconds) }),

  handleAnsweredElsewhere: (callId) =>
    set((state) => {
      if (state.call?.id !== callId || state.phase !== 'incoming_ringing') {
        return state;
      }

      return {
        phase: 'idle',
        call: null,
        isMuted: false,
        isMinimized: false,
        elapsedSeconds: 0,
        statusText: null,
      };
    }),

  resetCall: () =>
    set({
      phase: 'idle',
      call: null,
      isMuted: false,
      isMinimized: false,
      elapsedSeconds: 0,
      statusText: null,
    }),
}));
