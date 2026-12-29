import { useCallback, useEffect, useRef, type RefObject } from 'react';
import { notifications as mantineNotifications } from '@mantine/notifications';
import { useLocation, useNavigate } from 'react-router-dom';
import { callApi } from '@/api/callApi';
import { usePeerConnection } from '@/features/call/hooks/usePeerConnection';
import {
  playCallConnectedTone,
  playCallEndedTone,
  startIncomingRingtone,
  startOutgoingRingback,
  stopCallAudio,
} from '@/features/call/utils/callAudio';
import { getCallAudioErrorMessage } from '@/features/call/utils/callFormat';
import {
  registerCallSignalHandlers,
  registerStartCallRequester,
} from '@/features/call/utils/callSignalBus';
import { getViewportFlags } from '@/features/notifications/hooks/useMessageNotifier';
import { isConversationActivelyViewed } from '@/features/notifications/utils/messageNotificationHelpers';
import {
  invokeAcceptCall,
  invokeCancelCall,
  invokeEndCall,
  invokeRejectCall,
  invokeStartCall,
} from '@/hooks/useSignalR';
import { useAuthStore } from '@/stores/useAuthStore';
import { useCallStore } from '@/stores/useCallStore';
import type { CallSession, IceServerItem } from '@/types/call';
import { extractHubErrorMessage } from '@/utils/errorMessage';

const FALLBACK_ICE_SERVERS: IceServerItem[] = [
  { urls: ['stun:stun.l.google.com:19302', 'stun:stun1.l.google.com:19302'] },
];

export function useVoiceCall(remoteAudioRef: RefObject<HTMLAudioElement | null>) {
  const navigate = useNavigate();
  const location = useLocation();
  const currentUserId = useAuthStore((state) => state.user?.id ?? null);
  const iceCacheRef = useRef<{ servers: IceServerItem[]; expiresAt: number } | null>(null);
  const callActionHandledRef = useRef<string | null>(null);
  const hasPlayedConnectedToneRef = useRef(false);

  const phase = useCallStore((state) => state.phase);
  const call = useCallStore((state) => state.call);
  const isMuted = useCallStore((state) => state.isMuted);

  const getIceServers = useCallback(async (): Promise<IceServerItem[]> => {
    const cached = iceCacheRef.current;
    if (cached && cached.expiresAt > Date.now()) {
      return cached.servers;
    }

    try {
      const response = await callApi.getIceServers();
      const ttlMs = Math.max(60, response.ttlSeconds - 30) * 1000;
      iceCacheRef.current = {
        servers: response.iceServers,
        expiresAt: Date.now() + ttlMs,
      };
      return response.iceServers;
    } catch {
      return FALLBACK_ICE_SERVERS;
    }
  }, []);

  const teardownCall = useCallback(
    (playTone = false) => {
      stopCallAudio();
      if (playTone) {
        playCallEndedTone();
      }
      hasPlayedConnectedToneRef.current = false;
      useCallStore.getState().resetCall();
    },
    [],
  );

  const handleConnected = useCallback(() => {
    const state = useCallStore.getState();
    if (state.phase === 'idle') {
      return;
    }
    state.markActive();
    if (!hasPlayedConnectedToneRef.current) {
      hasPlayedConnectedToneRef.current = true;
      playCallConnectedTone();
    }
  }, []);

  const handleReconnecting = useCallback(() => {
    const state = useCallStore.getState();
    if (state.phase === 'active' || state.phase === 'connecting') {
      state.markReconnecting();
    }
  }, []);

  const peerRef = useRef<ReturnType<typeof usePeerConnection> | null>(null);

  const handleConnectionFailed = useCallback(() => {
    const activeCall = useCallStore.getState().call;
    if (activeCall) {
      void invokeEndCall(activeCall.id, 'ConnectionLost').catch(() => {
        // Ignore hub failures on disconnect.
      });
    }
    peerRef.current?.cleanup();
    teardownCall(true);
    mantineNotifications.show({
      title: 'Cuộc gọi gián đoạn',
      message: 'Mất kết nối mạng, cuộc gọi đã kết thúc.',
      color: 'orange',
    });
  }, [teardownCall]);

  const peer = usePeerConnection({
    remoteAudioRef,
    onConnected: handleConnected,
    onReconnecting: handleReconnecting,
    onConnectionFailed: handleConnectionFailed,
  });

  useEffect(() => {
    peerRef.current = peer;
  }, [peer]);

  const startCall = useCallback(
    async (conversationId: string) => {
      if (useCallStore.getState().phase !== 'idle') {
        mantineNotifications.show({
          title: 'Đang trong cuộc gọi',
          message: 'Bạn đang có một cuộc gọi khác đang diễn ra.',
          color: 'yellow',
        });
        return;
      }

      try {
        // Request mic directly inside the user click gesture before ringing the callee.
        await peer.ensureMicrophone();
      } catch (error) {
        console.error('[VoiceCall] startCall mic error:', error);
        peer.cleanup();
        mantineNotifications.show({
          title: 'Lỗi micro / kết nối',
          message: getCallAudioErrorMessage(error),
          color: 'red',
        });
        return;
      }

      try {
        const session = await invokeStartCall(conversationId);
        if (session.status === 'Busy') {
          peer.cleanup();
          mantineNotifications.show({
            title: 'Người nhận đang bận',
            message: `${session.callee.fullName} đang trong cuộc gọi khác.`,
            color: 'yellow',
          });
          return;
        }
        hasPlayedConnectedToneRef.current = false;
        useCallStore.getState().startOutgoing(session);
        startOutgoingRingback();
        // Pre-warm ICE/TURN credentials while ringing so offer creation is instant on accept.
        void getIceServers();
      } catch (error) {
        peer.cleanup();
        mantineNotifications.show({
          title: 'Không thể gọi thoại',
          message: extractHubErrorMessage(error, 'Không thể bắt đầu cuộc gọi.'),
          color: 'red',
        });
      }
    },
    [peer, getIceServers],
  );

  const acceptCall = useCallback(
    async (callId?: string) => {
      const targetId = callId ?? useCallStore.getState().call?.id;
      if (!targetId) {
        return;
      }

      try {
        // Acquire mic inside the user gesture before accepting so we don't accept without audio.
        await peer.ensureMicrophone();
      } catch (error) {
        console.error('[VoiceCall] acceptCall mic error:', error);
        peer.cleanup();
        mantineNotifications.show({
          title: 'Lỗi micro / kết nối',
          message: getCallAudioErrorMessage(error),
          color: 'red',
        });
        return;
      }

      try {
        const session = await invokeAcceptCall(targetId);
        stopCallAudio();
        hasPlayedConnectedToneRef.current = false;
        useCallStore.getState().markConnecting(session);
      } catch (error) {
        peer.cleanup();
        teardownCall(false);
        mantineNotifications.show({
          title: 'Không thể trả lời cuộc gọi',
          message: extractHubErrorMessage(error, 'Không thể nhấc máy.'),
          color: 'red',
        });
      }
    },
    [peer, teardownCall],
  );

  const rejectCall = useCallback(async () => {
    const activeCall = useCallStore.getState().call;
    if (!activeCall) {
      return;
    }
    try {
      const sentViaHub = await invokeRejectCall(activeCall.id).catch(() => false);
      if (!sentViaHub) {
        await callApi.rejectCall(activeCall.id).catch(() => {});
      }
    } finally {
      peer.cleanup();
      teardownCall(false);
    }
  }, [peer, teardownCall]);

  const hangupCall = useCallback(async () => {
    const { phase: currentPhase, call: activeCall } = useCallStore.getState();
    if (!activeCall) {
      peer.cleanup();
      teardownCall(false);
      return;
    }

    try {
      if (currentPhase === 'outgoing_ringing') {
        const sentViaHub = await invokeCancelCall(activeCall.id, 'CallerCancelled').catch(
          () => false,
        );
        if (!sentViaHub) {
          await callApi.endCall(activeCall.id).catch(() => {});
        }
      } else if (currentPhase === 'incoming_ringing') {
        const sentViaHub = await invokeRejectCall(activeCall.id).catch(() => false);
        if (!sentViaHub) {
          await callApi.rejectCall(activeCall.id).catch(() => {});
        }
      } else {
        const sentViaHub = await invokeEndCall(activeCall.id, 'NormalHangup').catch(() => false);
        if (!sentViaHub) {
          await callApi.endCall(activeCall.id).catch(() => {});
        }
      }
    } finally {
      peer.cleanup();
      teardownCall(true);
    }
  }, [peer, teardownCall]);

  const toggleMute = useCallback(() => {
    const nextMuted = !useCallStore.getState().isMuted;
    useCallStore.getState().setMuted(nextMuted);
    peer.setTrackMuted(nextMuted);
  }, [peer]);

  const toggleMinimize = useCallback(() => {
    const current = useCallStore.getState().isMinimized;
    useCallStore.getState().setMinimized(!current);
  }, []);

  useEffect(() => {
    peer.setTrackMuted(isMuted);
  }, [isMuted, peer]);

  useEffect(() => {
    if (phase !== 'active' && phase !== 'reconnecting') {
      return;
    }

    const startTime = call?.answeredAt ? new Date(call.answeredAt).getTime() : Date.now();
    const tick = () => {
      const elapsed = Math.floor((Date.now() - startTime) / 1000);
      useCallStore.getState().setElapsedSeconds(elapsed);
    };
    tick();
    const timer = window.setInterval(tick, 1000);
    return () => window.clearInterval(timer);
  }, [call?.answeredAt, phase]);

  useEffect(() => {
    const unregisterRequester = registerStartCallRequester(startCall);
    const unregisterSignals = registerCallSignalHandlers({
      onIncomingCall: (incoming: CallSession) => {
        if (useCallStore.getState().phase !== 'idle') {
          return;
        }
        hasPlayedConnectedToneRef.current = false;
        const { isMobile, isTabletOrBelow } = getViewportFlags();
        const isViewingConversation = isConversationActivelyViewed({
          conversationId: incoming.conversationId,
          pathname: typeof window !== 'undefined' ? window.location.pathname : '/',
          search: typeof window !== 'undefined' ? window.location.search : '',
          isMobile,
          isTabletOrBelow,
        });
        useCallStore
          .getState()
          .receiveIncoming(incoming, isViewingConversation ? 'fullscreen' : 'banner');
        startIncomingRingtone();
        // Pre-warm ICE/TURN credentials so ReceiveOffer doesn't stall waiting for HTTP.
        void getIceServers();
      },
      onCallAccepted: (accepted: CallSession) => {
        const currentCall = useCallStore.getState().call;
        if (!currentCall || currentCall.id !== accepted.id) {
          return;
        }
        stopCallAudio();
        useCallStore.getState().markConnecting(accepted);

        void (async () => {
          try {
            const iceServers = await getIceServers();
            await peer.createAndSendOffer(accepted.id, iceServers);
          } catch (error) {
            console.error('[VoiceCall] createAndSendOffer error:', error);
            await invokeEndCall(accepted.id, 'MediaPermissionDenied').catch(() => {});
            peer.cleanup();
            teardownCall(false);
            mantineNotifications.show({
              title: 'Lỗi micro / kết nối',
              message: getCallAudioErrorMessage(error),
              color: 'red',
            });
          }
        })();
      },
      onCallAnsweredElsewhere: (callId: string) => {
        const currentCall = useCallStore.getState().call;
        if (currentCall?.id === callId && useCallStore.getState().phase === 'incoming_ringing') {
          stopCallAudio();
          useCallStore.getState().handleAnsweredElsewhere(callId);
        }
      },
      onCallRejected: (rejected: CallSession) => {
        if (useCallStore.getState().call?.id !== rejected.id) {
          return;
        }
        peer.cleanup();
        teardownCall(true);
        if (rejected.caller.id === currentUserId) {
          mantineNotifications.show({
            title: 'Cuộc gọi bị từ chối',
            message: `${rejected.callee.fullName} đã từ chối cuộc gọi.`,
            color: 'gray',
          });
        }
      },
      onCallCancelled: (cancelled: CallSession) => {
        if (useCallStore.getState().call?.id !== cancelled.id) {
          return;
        }
        peer.cleanup();
        teardownCall(false);
      },
      onCallEnded: (ended: CallSession) => {
        if (useCallStore.getState().call?.id !== ended.id) {
          return;
        }
        peer.cleanup();
        teardownCall(true);
      },
      onCallMissed: (missed: CallSession) => {
        if (useCallStore.getState().call?.id !== missed.id) {
          return;
        }
        peer.cleanup();
        teardownCall(false);
        if (missed.caller.id === currentUserId) {
          mantineNotifications.show({
            title: 'Không trả lời',
            message: `${missed.callee.fullName} không nhấc máy.`,
            color: 'gray',
          });
        }
      },
      onCallBusy: (busy: CallSession) => {
        if (useCallStore.getState().call && useCallStore.getState().call?.id !== busy.id) {
          return;
        }
        peer.cleanup();
        teardownCall(false);
        mantineNotifications.show({
          title: 'Người nhận đang bận',
          message: `${busy.callee.fullName} đang trong cuộc gọi khác.`,
          color: 'yellow',
        });
      },
      onReceiveOffer: (callId: string, sdp: string) => {
        const currentCall = useCallStore.getState().call;
        if (!currentCall || currentCall.id !== callId) {
          return;
        }
        void (async () => {
          try {
            const iceServers = await getIceServers();
            await peer.handleRemoteOffer(callId, sdp, iceServers);
          } catch (error) {
            console.error('[VoiceCall] handleRemoteOffer error:', error);
            await invokeEndCall(callId, 'MediaPermissionDenied').catch(() => {});
            peer.cleanup();
            teardownCall(false);
            mantineNotifications.show({
              title: 'Lỗi micro / kết nối',
              message: getCallAudioErrorMessage(error),
              color: 'red',
            });
          }
        })();
      },
      onReceiveAnswer: (callId: string, sdp: string) => {
        if (useCallStore.getState().call?.id !== callId) {
          return;
        }
        void peer.handleRemoteAnswer(callId, sdp).catch(() => {});
      },
      onReceiveIceCandidate: (callId: string, candidate: string) => {
        if (useCallStore.getState().call?.id !== callId) {
          return;
        }
        void peer.handleRemoteIceCandidate(callId, candidate);
      },
    });

    return () => {
      unregisterRequester();
      unregisterSignals();
      peerRef.current?.cleanup();
      stopCallAudio();
    };
  }, [currentUserId, getIceServers, peer, startCall, teardownCall]);

  useEffect(() => {
    const params = new URLSearchParams(location.search);
    const callId = params.get('call');
    const action = params.get('callAction');
    if (!callId || !action || !currentUserId) {
      return;
    }

    const key = `${callId}:${action}`;
    if (callActionHandledRef.current === key) {
      return;
    }
    callActionHandledRef.current = key;

    params.delete('call');
    params.delete('callAction');
    const nextSearch = params.toString();
    navigate(`${location.pathname}${nextSearch ? `?${nextSearch}` : ''}`, { replace: true });

    void (async () => {
      try {
        const session = await callApi.getCallById(callId);
        if (session.status !== 'Ringing') {
          mantineNotifications.show({
            title: 'Cuộc gọi đã kết thúc',
            message: 'Cuộc gọi này không còn đổ chuông nữa.',
            color: 'gray',
          });
          return;
        }
        useCallStore.getState().receiveIncoming(session);
        if (action === 'accept') {
          await acceptCall(callId);
        } else {
          startIncomingRingtone();
        }
      } catch {
        // Ignore if call no longer exists or unauthorized.
      }
    })();
  }, [acceptCall, currentUserId, location.pathname, location.search, navigate]);

  useEffect(() => {
    if (!('serviceWorker' in navigator)) {
      return;
    }
    const handleSwMessage = (event: MessageEvent) => {
      const data = event.data as {
        type?: string;
        callId?: string;
        action?: string;
      } | null;
      if (data?.type !== 'INCOMING_CALL_ACTION' || !data.callId) {
        return;
      }

      const callId = data.callId;
      void (async () => {
        try {
          const session = await callApi.getCallById(callId);
          if (session.status !== 'Ringing') {
            return;
          }
          useCallStore.getState().receiveIncoming(session);
          if (data.action === 'accept') {
            await acceptCall(callId);
          } else {
            startIncomingRingtone();
          }
        } catch {
          // Ignore sync failures.
        }
      })();
    };

    navigator.serviceWorker.addEventListener('message', handleSwMessage);
    return () => navigator.serviceWorker.removeEventListener('message', handleSwMessage);
  }, [acceptCall]);

  useEffect(() => {
    if (!currentUserId) {
      return;
    }

    let cancelled = false;
    let lastCheckedAt = 0;
    const MIN_PENDING_CHECK_INTERVAL_MS = 15_000;

    const syncPendingIncomingCall = async (isVisibilityResume = false) => {
      if (cancelled || useCallStore.getState().phase !== 'idle') {
        return;
      }

      if (isVisibilityResume) {
        const now = Date.now();
        if (now - lastCheckedAt < MIN_PENDING_CHECK_INTERVAL_MS) {
          return;
        }
      }

      lastCheckedAt = Date.now();

      try {
        const pending = await callApi.getPendingIncomingCall();
        if (
          cancelled ||
          !pending ||
          pending.status !== 'Ringing' ||
          useCallStore.getState().phase !== 'idle'
        ) {
          return;
        }

        hasPlayedConnectedToneRef.current = false;
        useCallStore.getState().receiveIncoming(pending, 'fullscreen');
        startIncomingRingtone();
        void getIceServers();
      } catch {
        // Ignore transient network failures while restoring session or resuming.
      }
    };

    void syncPendingIncomingCall(false);

    const handleVisibilityChange = () => {
      if (document.visibilityState === 'visible') {
        void syncPendingIncomingCall(true);
      }
    };

    document.addEventListener('visibilitychange', handleVisibilityChange);
    return () => {
      cancelled = true;
      document.removeEventListener('visibilitychange', handleVisibilityChange);
    };
  }, [currentUserId, getIceServers]);

  return {
    startCall,
    acceptCall,
    rejectCall,
    hangupCall,
    toggleMute,
    toggleMinimize,
  };
}
