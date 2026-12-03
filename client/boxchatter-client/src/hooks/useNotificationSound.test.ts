import { act, renderHook } from '@testing-library/react';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { playMessageNotificationSound, useNotificationSound } from '@/hooks/useNotificationSound';
import { SOUND_MUTED_STORAGE_KEY, useNotificationStore } from '@/stores/useNotificationStore';

describe('useNotificationSound', () => {
  beforeEach(() => {
    window.localStorage.clear();
    useNotificationStore.getState().setSoundMuted(false);
    vi.restoreAllMocks();
  });

  it('persists mute toggle to localStorage and suppresses playback when muted', () => {
    const playSpy = vi.fn().mockResolvedValue(undefined);
    vi.stubGlobal(
      'Audio',
      class MockAudio {
        currentTime = 0;
        preload = 'auto';
        volume = 1;
        play = playSpy;
      },
    );

    const { result } = renderHook(() => useNotificationSound());

    expect(result.current.isMuted).toBe(false);

    act(() => {
      result.current.toggleMuted();
    });

    expect(result.current.isMuted).toBe(true);
    expect(window.localStorage.getItem(SOUND_MUTED_STORAGE_KEY)).toBe('true');

    playMessageNotificationSound();
    expect(playSpy).not.toHaveBeenCalled();

    act(() => {
      result.current.toggleMuted();
    });

    expect(result.current.isMuted).toBe(false);
    expect(window.localStorage.getItem(SOUND_MUTED_STORAGE_KEY)).toBe('false');
  });

  it('swallows Autoplay Policy play rejection without throwing', async () => {
    const playSpy = vi.fn().mockRejectedValue(new DOMException('NotAllowedError'));
    vi.stubGlobal(
      'Audio',
      class MockAudio {
        currentTime = 0;
        preload = 'auto';
        volume = 1;
        play = playSpy;
      },
    );

    expect(() => playMessageNotificationSound()).not.toThrow();
  });
});
