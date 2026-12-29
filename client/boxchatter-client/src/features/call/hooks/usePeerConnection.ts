import { useCallback, useMemo, useRef, type RefObject } from 'react';
import {
  invokeSendAnswer,
  invokeSendIceCandidate,
  invokeSendOffer,
} from '@/hooks/useSignalR';
import type { IceServerItem } from '@/types/call';

const DEFAULT_STUN_SERVERS: RTCIceServer[] = [
  { urls: ['stun:stun.l.google.com:19302', 'stun:stun1.l.google.com:19302'] },
];

const RECONNECT_GRACE_MS = 10_000;
const CONNECTING_TIMEOUT_MS = 18_000;

interface UsePeerConnectionOptions {
  remoteAudioRef: RefObject<HTMLAudioElement | null>;
  onConnected: () => void;
  onReconnecting: () => void;
  onConnectionFailed: () => void;
}

function toRtcIceServers(items: IceServerItem[]): RTCIceServer[] {
  if (!items || items.length === 0) {
    return DEFAULT_STUN_SERVERS;
  }

  return items.map((item) => {
    const server: RTCIceServer = { urls: item.urls };
    if (item.username) {
      server.username = item.username;
    }
    if (item.credential) {
      server.credential = item.credential;
    }
    return server;
  });
}

export function usePeerConnection({
  remoteAudioRef,
  onConnected,
  onReconnecting,
  onConnectionFailed,
}: UsePeerConnectionOptions) {
  const pcRef = useRef<RTCPeerConnection | null>(null);
  const localStreamRef = useRef<MediaStream | null>(null);
  const activeCallIdRef = useRef<string | null>(null);
  const pendingCandidatesRef = useRef<RTCIceCandidateInit[]>([]);
  const pendingCandidatesCallIdRef = useRef<string | null>(null);
  const disconnectTimerRef = useRef<number | null>(null);
  const connectingTimerRef = useRef<number | null>(null);
  const gatheredCandidateTypesRef = useRef<Set<string>>(new Set());
  const iceRestartAttemptedRef = useRef(false);
  const isCallerRef = useRef(false);

  const clearDisconnectTimer = useCallback(() => {
    if (disconnectTimerRef.current !== null) {
      window.clearTimeout(disconnectTimerRef.current);
      disconnectTimerRef.current = null;
    }
  }, []);

  const clearConnectingTimer = useCallback(() => {
    if (connectingTimerRef.current !== null) {
      window.clearTimeout(connectingTimerRef.current);
      connectingTimerRef.current = null;
    }
  }, []);

  const cleanup = useCallback((preservePendingForCallId?: string) => {
    clearDisconnectTimer();
    clearConnectingTimer();
    activeCallIdRef.current = null;
    if (!preservePendingForCallId || pendingCandidatesCallIdRef.current !== preservePendingForCallId) {
      pendingCandidatesRef.current = [];
      pendingCandidatesCallIdRef.current = null;
    }
    gatheredCandidateTypesRef.current.clear();
    iceRestartAttemptedRef.current = false;
    isCallerRef.current = false;

    const stream = localStreamRef.current;
    localStreamRef.current = null;
    if (stream) {
      for (const track of stream.getTracks()) {
        track.stop();
      }
    }

    const pc = pcRef.current;
    pcRef.current = null;
    if (pc) {
      pc.onicecandidate = null;
      pc.onicecandidateerror = null;
      pc.ontrack = null;
      pc.onconnectionstatechange = null;
      pc.oniceconnectionstatechange = null;
      try {
        pc.close();
      } catch {
        // Ignore close errors on already-closed peer connections.
      }
    }

    const audioEl = remoteAudioRef.current;
    if (audioEl) {
      audioEl.srcObject = null;
    }
  }, [clearConnectingTimer, clearDisconnectTimer, remoteAudioRef]);

  const flushPendingCandidates = useCallback(async (pc: RTCPeerConnection) => {
    const queue = pendingCandidatesRef.current;
    pendingCandidatesRef.current = [];
    pendingCandidatesCallIdRef.current = null;
    for (const candidate of queue) {
      try {
        await pc.addIceCandidate(candidate);
      } catch {
        // Ignore stale ICE candidates.
      }
    }
  }, []);

  const acquireMicrophone = useCallback(async (): Promise<MediaStream> => {
    const existing = localStreamRef.current;
    if (existing && existing.getAudioTracks().some((t) => t.readyState === 'live')) {
      return existing;
    }

    if (!navigator.mediaDevices?.getUserMedia) {
      const unsupportedErr = new Error('Trình duyệt không hỗ trợ gọi thoại.');
      unsupportedErr.name = 'NotFoundError';
      throw unsupportedErr;
    }

    const stream = await navigator.mediaDevices.getUserMedia({
      audio: {
        echoCancellation: true,
        noiseSuppression: true,
        autoGainControl: true,
      },
      video: false,
    });
    localStreamRef.current = stream;
    return stream;
  }, []);

  const ensureMicrophone = useCallback(async (): Promise<MediaStream> => {
    return acquireMicrophone();
  }, [acquireMicrophone]);

  const setupPeerConnection = useCallback(
    async (
      callId: string,
      iceServers: IceServerItem[],
      isCaller: boolean,
    ): Promise<RTCPeerConnection> => {
      // Preserve an already-acquired mic stream obtained inside the user click gesture
      // and any early ICE candidates that arrived while ICE servers were being fetched.
      const preAcquiredStream = localStreamRef.current;
      localStreamRef.current = null;
      cleanup(callId);
      localStreamRef.current = preAcquiredStream;
      activeCallIdRef.current = callId;
      isCallerRef.current = isCaller;

      const stream = await acquireMicrophone();
      const rtcIceServers = toRtcIceServers(iceServers);
      const hasTurnServer = rtcIceServers.some((server) => {
        const urls = Array.isArray(server.urls) ? server.urls : [server.urls];
        return urls.some((u) => u.startsWith('turn:') || u.startsWith('turns:'));
      });

      const pc = new RTCPeerConnection({
        iceServers: rtcIceServers,
      });
      pcRef.current = pc;

      for (const track of stream.getTracks()) {
        pc.addTrack(track, stream);
      }

      pc.onicecandidate = (event) => {
        if (event.candidate && activeCallIdRef.current === callId) {
          if (event.candidate.type) {
            gatheredCandidateTypesRef.current.add(event.candidate.type);
          }
          void invokeSendIceCandidate(callId, JSON.stringify(event.candidate.toJSON())).catch(
            () => {
              // Ignore transient ICE relay failures.
            },
          );
        }
      };

      pc.onicecandidateerror = (event) => {
        if (activeCallIdRef.current !== callId) {
          return;
        }
        console.warn('[VoiceCall] ICE candidate error:', {
          errorCode: event.errorCode,
          errorText: event.errorText,
          url: event.url,
        });
      };

      pc.ontrack = (event) => {
        const audioEl = remoteAudioRef.current;
        if (!audioEl) {
          return;
        }
        const [remoteStream] = event.streams;
        if (remoteStream) {
          audioEl.srcObject = remoteStream;
        } else {
          const fallbackStream = new MediaStream([event.track]);
          audioEl.srcObject = fallbackStream;
        }
        void audioEl.play().catch(() => {
          // Autoplay may be blocked until user interaction on Safari/iOS.
        });
      };

      connectingTimerRef.current = window.setTimeout(() => {
        connectingTimerRef.current = null;
        if (activeCallIdRef.current !== callId) {
          return;
        }
        if (
          pc.connectionState !== 'connected' &&
          pc.iceConnectionState !== 'connected' &&
          pc.iceConnectionState !== 'completed'
        ) {
          console.warn('[VoiceCall] WebRTC connecting timeout:', {
            callId,
            connectionState: pc.connectionState,
            iceConnectionState: pc.iceConnectionState,
            iceGatheringState: pc.iceGatheringState,
            hasTurnServer,
            gatheredCandidateTypes: Array.from(gatheredCandidateTypesRef.current),
          });
          onConnectionFailed();
        }
      }, CONNECTING_TIMEOUT_MS);

      const scheduleFailureOrRestart = () => {
        if (activeCallIdRef.current !== callId) {
          return;
        }
        onReconnecting();

        if (!iceRestartAttemptedRef.current && isCallerRef.current) {
          iceRestartAttemptedRef.current = true;
          void pc
            .createOffer({ iceRestart: true })
            .then(async (offer) => {
              if (activeCallIdRef.current !== callId || !offer.sdp) {
                return;
              }
              await pc.setLocalDescription(offer);
              await invokeSendOffer(callId, offer.sdp);
            })
            .catch(() => {
              // Fall back to grace timer.
            });
        }

        if (disconnectTimerRef.current === null) {
          disconnectTimerRef.current = window.setTimeout(() => {
            disconnectTimerRef.current = null;
            if (activeCallIdRef.current === callId) {
              onConnectionFailed();
            }
          }, RECONNECT_GRACE_MS);
        }
      };

      pc.onconnectionstatechange = () => {
        if (activeCallIdRef.current !== callId) {
          return;
        }
        if (pc.connectionState === 'connected') {
          clearConnectingTimer();
          clearDisconnectTimer();
          iceRestartAttemptedRef.current = false;
          onConnected();
        } else if (pc.connectionState === 'disconnected' || pc.connectionState === 'failed') {
          scheduleFailureOrRestart();
        }
      };

      pc.oniceconnectionstatechange = () => {
        if (activeCallIdRef.current !== callId) {
          return;
        }
        if (pc.iceConnectionState === 'connected' || pc.iceConnectionState === 'completed') {
          clearConnectingTimer();
          clearDisconnectTimer();
          iceRestartAttemptedRef.current = false;
          onConnected();
        } else if (pc.iceConnectionState === 'failed') {
          scheduleFailureOrRestart();
        }
      };

      return pc;
    },
    [acquireMicrophone, cleanup, clearConnectingTimer, clearDisconnectTimer, onConnected, onConnectionFailed, onReconnecting, remoteAudioRef],
  );

  const createAndSendOffer = useCallback(
    async (callId: string, iceServers: IceServerItem[]) => {
      const pc = await setupPeerConnection(callId, iceServers, true);
      const offer = await pc.createOffer({ offerToReceiveAudio: true });
      await pc.setLocalDescription(offer);
      if (!offer.sdp) {
        throw new Error('Không tạo được SDP offer.');
      }
      await invokeSendOffer(callId, offer.sdp);
    },
    [setupPeerConnection],
  );

  const handleRemoteOffer = useCallback(
    async (callId: string, sdp: string, iceServers: IceServerItem[]) => {
      let pc = pcRef.current;
      if (!pc || activeCallIdRef.current !== callId) {
        pc = await setupPeerConnection(callId, iceServers, false);
      }

      await pc.setRemoteDescription(new RTCSessionDescription({ type: 'offer', sdp }));
      await flushPendingCandidates(pc);

      const answer = await pc.createAnswer();
      await pc.setLocalDescription(answer);
      if (!answer.sdp) {
        throw new Error('Không tạo được SDP answer.');
      }
      await invokeSendAnswer(callId, answer.sdp);
    },
    [flushPendingCandidates, setupPeerConnection],
  );

  const handleRemoteAnswer = useCallback(
    async (callId: string, sdp: string) => {
      const pc = pcRef.current;
      if (!pc || activeCallIdRef.current !== callId) {
        return;
      }
      await pc.setRemoteDescription(new RTCSessionDescription({ type: 'answer', sdp }));
      await flushPendingCandidates(pc);
    },
    [flushPendingCandidates],
  );

  const handleRemoteIceCandidate = useCallback(async (callId: string, rawCandidate: string) => {
    let parsed: RTCIceCandidateInit;
    try {
      parsed = JSON.parse(rawCandidate) as RTCIceCandidateInit;
    } catch {
      return;
    }

    const pc = pcRef.current;
    if (!pc || activeCallIdRef.current !== callId || !pc.remoteDescription) {
      if (pendingCandidatesCallIdRef.current !== callId) {
        pendingCandidatesRef.current = [];
        pendingCandidatesCallIdRef.current = callId;
      }
      pendingCandidatesRef.current.push(parsed);
      return;
    }

    try {
      await pc.addIceCandidate(parsed);
    } catch {
      // Ignore stale ICE candidates.
    }
  }, []);

  const setTrackMuted = useCallback((muted: boolean) => {
    const stream = localStreamRef.current;
    if (!stream) {
      return;
    }
    for (const track of stream.getAudioTracks()) {
      track.enabled = !muted;
    }
  }, []);

  return useMemo(
    () => ({
      ensureMicrophone,
      createAndSendOffer,
      handleRemoteOffer,
      handleRemoteAnswer,
      handleRemoteIceCandidate,
      setTrackMuted,
      cleanup,
    }),
    [
      cleanup,
      createAndSendOffer,
      ensureMicrophone,
      handleRemoteAnswer,
      handleRemoteIceCandidate,
      handleRemoteOffer,
      setTrackMuted,
    ],
  );
}
