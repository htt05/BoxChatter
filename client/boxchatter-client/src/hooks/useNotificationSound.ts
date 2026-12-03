import { useCallback } from 'react';
import { useNotificationStore } from '@/stores/useNotificationStore';

const MESSAGE_SOUND_SRC = '/sounds/message.wav';

let sharedAudio: HTMLAudioElement | null = null;

function getOrCreateAudio(): HTMLAudioElement | null {
  if (typeof window === 'undefined' || typeof Audio === 'undefined') {
    return null;
  }

  if (!sharedAudio) {
    sharedAudio = new Audio(MESSAGE_SOUND_SRC);
    sharedAudio.preload = 'auto';
    sharedAudio.volume = 0.65;
  }

  return sharedAudio;
}

export function playMessageNotificationSound(): void {
  if (useNotificationStore.getState().isSoundMuted) {
    return;
  }

  const audio = getOrCreateAudio();
  if (!audio) {
    return;
  }

  try {
    audio.currentTime = 0;
    const playPromise = audio.play();
    if (playPromise && typeof playPromise.catch === 'function') {
      playPromise.catch(() => {
        // Browser Autoplay Policy may block audio before first user gesture.
      });
    }
  } catch {
    // Ignore audio playback errors in restricted environments.
  }
}

export function useNotificationSound() {
  const isMuted = useNotificationStore((state) => state.isSoundMuted);
  const toggleMuted = useNotificationStore((state) => state.toggleSoundMuted);
  const setMuted = useNotificationStore((state) => state.setSoundMuted);

  const playMessageSound = useCallback(() => {
    playMessageNotificationSound();
  }, []);

  return {
    isMuted,
    toggleMuted,
    setMuted,
    playMessageSound,
  };
}
