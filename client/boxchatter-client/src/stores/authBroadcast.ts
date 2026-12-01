import type { UserSummary } from '@/types/auth';

export type AuthBroadcastMessage =
  | { type: 'SET_AUTH'; accessToken: string; user: UserSummary }
  | { type: 'CLEAR_AUTH' };

const CHANNEL_NAME = 'boxchatter_auth_channel';

const channel =
  typeof window !== 'undefined' && typeof BroadcastChannel !== 'undefined'
    ? new BroadcastChannel(CHANNEL_NAME)
    : null;

export function broadcastAuthEvent(message: AuthBroadcastMessage): void {
  channel?.postMessage(message);
}

export function subscribeAuthEvents(
  listener: (message: AuthBroadcastMessage) => void,
): () => void {
  if (!channel) {
    return () => {};
  }

  const handleMessage = (event: MessageEvent<AuthBroadcastMessage>) => {
    listener(event.data);
  };

  channel.addEventListener('message', handleMessage);
  return () => {
    channel.removeEventListener('message', handleMessage);
  };
}
