import { beforeEach, describe, expect, it, vi } from 'vitest';
import { pushApi } from '@/api/pushApi';
import {
  clearSyncedPushSession,
  isIosDevice,
  isStandalonePwa,
  isWebPushActiveAndSubscribed,
  requestAndSubscribeWebPush,
  showBrowserMessageNotification,
  unsubscribeWebPush,
  urlBase64ToUint8Array,
} from '@/features/notifications/utils/browserNotification';

describe('browserNotification utils', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
    clearSyncedPushSession();
    window.sessionStorage.clear();
  });

  it('converts URL-safe base64 VAPID key to Uint8Array', () => {
    const bytes = urlBase64ToUint8Array('SGVsbG8');
    expect(Array.from(bytes)).toEqual([72, 101, 108, 108, 111]);
  });

  it('detects iPhone and iPadOS MacIntel touch devices as iOS', () => {
    Object.defineProperty(navigator, 'userAgent', {
      configurable: true,
      value: 'Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X)',
    });
    expect(isIosDevice()).toBe(true);

    Object.defineProperty(navigator, 'userAgent', {
      configurable: true,
      value: 'Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7)',
    });
    Object.defineProperty(navigator, 'platform', {
      configurable: true,
      value: 'MacIntel',
    });
    Object.defineProperty(navigator, 'maxTouchPoints', {
      configurable: true,
      value: 5,
    });
    expect(isIosDevice()).toBe(true);

    Object.defineProperty(navigator, 'maxTouchPoints', {
      configurable: true,
      value: 0,
    });
    expect(isIosDevice()).toBe(false);
  });

  it('detects standalone PWA mode', () => {
    Object.defineProperty(window, 'matchMedia', {
      configurable: true,
      value: vi.fn().mockReturnValue({ matches: true }),
    });
    expect(isStandalonePwa()).toBe(true);
  });

  it('subscribes Web Push and sends keys to server, then unsubscribes server-first', async () => {
    const fakeSub = {
      endpoint: 'https://fcm.googleapis.com/fcm/send/abc',
      toJSON: () => ({
        keys: { p256dh: 'p256dh-val', auth: 'auth-val' },
      }),
      getKey: () => null,
      unsubscribe: vi.fn().mockResolvedValue(true),
    };

    const fakeRegistration = {
      pushManager: {
        getSubscription: vi.fn().mockResolvedValueOnce(null).mockResolvedValue(fakeSub),
        subscribe: vi.fn().mockResolvedValue(fakeSub),
      },
      showNotification: vi.fn().mockResolvedValue(undefined),
    };

    Object.defineProperty(window, 'PushManager', {
      configurable: true,
      value: function PushManager() {},
    });
    Object.defineProperty(window, 'Notification', {
      configurable: true,
      value: {
        permission: 'default',
        requestPermission: vi.fn().mockResolvedValue('granted'),
      },
    });
    Object.defineProperty(navigator, 'serviceWorker', {
      configurable: true,
      value: {
        register: vi.fn().mockResolvedValue(fakeRegistration),
        getRegistration: vi.fn().mockResolvedValue(fakeRegistration),
      },
    });

    vi.spyOn(pushApi, 'getConfig').mockResolvedValue({
      enabled: true,
      publicKey: 'SGVsbG8',
    });
    const subscribeSpy = vi.spyOn(pushApi, 'subscribe').mockResolvedValue();
    const unsubscribeSpy = vi.spyOn(pushApi, 'unsubscribe').mockResolvedValue();

    const result = await requestAndSubscribeWebPush('user-1');

    expect(result).toBe('granted');
    expect(subscribeSpy).toHaveBeenCalledWith({
      endpoint: fakeSub.endpoint,
      p256dh: 'p256dh-val',
      auth: 'auth-val',
    });
    expect(isWebPushActiveAndSubscribed()).toBe(true);

    // Fallback OS notification should be suppressed while Web Push is active
    await showBrowserMessageNotification({
      title: 'Alice',
      body: 'Hi',
      conversationId: 'conv-1',
    });
    expect(fakeRegistration.showNotification).not.toHaveBeenCalled();

    await unsubscribeWebPush();
    expect(unsubscribeSpy).toHaveBeenCalledWith(fakeSub.endpoint);
    expect(fakeSub.unsubscribe).toHaveBeenCalled();
    expect(isWebPushActiveAndSubscribed()).toBe(false);
  });
});
