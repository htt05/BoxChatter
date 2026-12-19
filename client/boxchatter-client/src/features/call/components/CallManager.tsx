import { useRef } from 'react';
import { ActiveCallOverlay } from '@/features/call/components/ActiveCallOverlay';
import { IncomingCallModal } from '@/features/call/components/IncomingCallModal';
import { MiniCallBar } from '@/features/call/components/MiniCallBar';
import { useVoiceCall } from '@/features/call/hooks/useVoiceCall';
import { useAuthStore } from '@/stores/useAuthStore';
import { useCallStore } from '@/stores/useCallStore';

export function CallManager() {
  const remoteAudioRef = useRef<HTMLAudioElement | null>(null);
  const currentUserId = useAuthStore((state) => state.user?.id ?? '');

  const phase = useCallStore((state) => state.phase);
  const call = useCallStore((state) => state.call);
  const isMuted = useCallStore((state) => state.isMuted);
  const isMinimized = useCallStore((state) => state.isMinimized);
  const elapsedSeconds = useCallStore((state) => state.elapsedSeconds);
  const statusText = useCallStore((state) => state.statusText);

  const { acceptCall, rejectCall, hangupCall, toggleMute, toggleMinimize } =
    useVoiceCall(remoteAudioRef);

  return (
    <>
      <audio ref={remoteAudioRef} autoPlay playsInline style={{ display: 'none' }} />

      {call && phase === 'incoming_ringing' && (
        <IncomingCallModal
          call={call}
          onAccept={() => {
            void acceptCall();
          }}
          onReject={() => {
            void rejectCall();
          }}
        />
      )}

      {call && phase !== 'idle' && phase !== 'incoming_ringing' && isMinimized && (
        <MiniCallBar
          call={call}
          phase={phase}
          currentUserId={currentUserId}
          isMuted={isMuted}
          elapsedSeconds={elapsedSeconds}
          statusText={statusText}
          onExpand={toggleMinimize}
          onToggleMute={toggleMute}
          onHangup={() => {
            void hangupCall();
          }}
        />
      )}

      {call && phase !== 'idle' && phase !== 'incoming_ringing' && !isMinimized && (
        <ActiveCallOverlay
          call={call}
          phase={phase}
          currentUserId={currentUserId}
          isMuted={isMuted}
          elapsedSeconds={elapsedSeconds}
          statusText={statusText}
          onToggleMute={toggleMute}
          onMinimize={toggleMinimize}
          onHangup={() => {
            void hangupCall();
          }}
        />
      )}
    </>
  );
}
