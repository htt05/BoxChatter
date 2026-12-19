export type CallStatus =
  | 'Ringing'
  | 'Active'
  | 'Ended'
  | 'Rejected'
  | 'Missed'
  | 'Cancelled'
  | 'Busy'
  | 'Failed';

export type CallEndReason =
  | 'None'
  | 'NormalHangup'
  | 'CallerCancelled'
  | 'CalleeRejected'
  | 'NoAnswerTimeout'
  | 'CalleeBusy'
  | 'ConnectionLost'
  | 'ParticipantDisconnected'
  | 'MediaPermissionDenied'
  | 'MaxDurationReached';

export type CallPhase =
  | 'idle'
  | 'outgoing_ringing'
  | 'incoming_ringing'
  | 'connecting'
  | 'active'
  | 'reconnecting';

export interface CallParticipantSummary {
  id: string;
  username: string;
  fullName: string;
  avatarUrl?: string | null;
  isBot?: boolean;
}

export interface CallSession {
  id: string;
  conversationId: string;
  caller: CallParticipantSummary;
  callee: CallParticipantSummary;
  status: CallStatus;
  endReason: CallEndReason;
  startedAt: string;
  answeredAt?: string | null;
  endedAt?: string | null;
  durationSeconds: number;
}

export interface CallMessageSummary {
  callId: string;
  callerId: string;
  calleeId: string;
  status: CallStatus;
  endReason: CallEndReason;
  durationSeconds: number;
}

export interface IceServerItem {
  urls: string[];
  username?: string | null;
  credential?: string | null;
}

export interface IceServersResponse {
  iceServers: IceServerItem[];
  ttlSeconds: number;
}
