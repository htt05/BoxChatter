import type { CallSession } from '@/types/call';

export interface CallSignalHandlers {
  onIncomingCall: (call: CallSession) => void;
  onCallAccepted: (call: CallSession) => void;
  onCallAnsweredElsewhere: (callId: string) => void;
  onCallRejected: (call: CallSession) => void;
  onCallCancelled: (call: CallSession) => void;
  onCallEnded: (call: CallSession) => void;
  onCallMissed: (call: CallSession) => void;
  onCallBusy: (call: CallSession) => void;
  onReceiveOffer: (callId: string, sdp: string) => void;
  onReceiveAnswer: (callId: string, sdp: string) => void;
  onReceiveIceCandidate: (callId: string, candidate: string) => void;
}

type StartCallRequester = (conversationId: string) => Promise<void>;

let activeHandlers: CallSignalHandlers | null = null;
let activeStartCallRequester: StartCallRequester | null = null;

export function registerCallSignalHandlers(handlers: CallSignalHandlers): () => void {
  activeHandlers = handlers;
  return () => {
    if (activeHandlers === handlers) {
      activeHandlers = null;
    }
  };
}

export function getCallSignalHandlers(): CallSignalHandlers | null {
  return activeHandlers;
}

export function registerStartCallRequester(requester: StartCallRequester): () => void {
  activeStartCallRequester = requester;
  return () => {
    if (activeStartCallRequester === requester) {
      activeStartCallRequester = null;
    }
  };
}

export async function requestStartVoiceCall(conversationId: string): Promise<void> {
  if (activeStartCallRequester) {
    await activeStartCallRequester(conversationId);
  }
}
