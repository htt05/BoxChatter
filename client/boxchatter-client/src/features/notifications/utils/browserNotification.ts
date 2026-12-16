import { pushApi } from '@/api/pushApi';
import { useNotificationStore } from '@/stores/useNotificationStore';

const SYNCED_ENDPOINT_STORAGE_KEY = 'boxchatter_synced_push_endpoint';

let swRegistrationPromise: Promise<ServiceWorkerRegistration | null> | null = null;
let cachedWebPushSubscribed = false;

export function isBrowserNotificationSupported(): boolean {
  return typeof window !== 'undefined' && 'Notification' in window;
}

export function isWebPushSupported(): boolean {
  return (
    typeof window !== 'undefined' &&
    'serviceWorker' in navigator &&
    'PushManager' in window &&
    'Notification' in window
  );
}

export function isIosDevice(): boolean {
  if (typeof navigator === 'undefined') {
    return false;
  }

  const ua = navigator.userAgent || '';
  if (/iPad|iPhone|iPod/.test(ua)) {
    return true;
  }

  // iPadOS 13+ reports Macintosh in userAgent while exposing multi-touch capability
  return navigator.platform === 'MacIntel' && (navigator.maxTouchPoints ?? 0) > 1;
}

export function isStandalonePwa(): boolean {
  if (typeof window === 'undefined') {
    return false;
  }

  const matchesMedia =
    typeof window.matchMedia === 'function' &&
    window.matchMedia('(display-mode: standalone)').matches;
  const navigatorStandalone = (window.navigator as Navigator & { standalone?: boolean }).standalone === true;

  return matchesMedia || navigatorStandalone;
}

export function getBrowserNotificationPermission(): NotificationPermission | 'unsupported' {
  if (!isBrowserNotificationSupported()) {
    return 'unsupported';
  }

  return window.Notification.permission;
}

export function urlBase64ToUint8Array(base64String: string): Uint8Array {
  const padding = '='.repeat((4 - (base64String.length % 4)) % 4);
  const base64 = (base64String + padding).replace(/-/g, '+').replace(/_/g, '/');
  const rawData = window.atob(base64);
  const outputArray = new Uint8Array(rawData.length);

  for (let i = 0; i < rawData.length; i += 1) {
    outputArray[i] = rawData.charCodeAt(i);
  }

  return outputArray;
}

function arrayBufferToBase64Url(buffer: ArrayBuffer | null): string {
  if (!buffer) {
    return '';
  }

  const bytes = new Uint8Array(buffer);
  let binary = '';
  for (let i = 0; i < bytes.byteLength; i += 1) {
    binary += String.fromCharCode(bytes[i]);
  }

  return window.btoa(binary).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/g, '');
}

function extractSubscriptionKeys(subscription: PushSubscription): {
  endpoint: string;
  p256dh: string;
  auth: string;
} | null {
  const json = subscription.toJSON();
  const p256dh = json.keys?.p256dh || arrayBufferToBase64Url(subscription.getKey('p256dh'));
  const auth = json.keys?.auth || arrayBufferToBase64Url(subscription.getKey('auth'));

  if (!subscription.endpoint || !p256dh || !auth) {
    return null;
  }

  return {
    endpoint: subscription.endpoint,
    p256dh,
    auth,
  };
}

export async function registerNotificationServiceWorker(): Promise<ServiceWorkerRegistration | null> {
  if (typeof navigator === 'undefined' || !('serviceWorker' in navigator)) {
    return null;
  }

  if (!swRegistrationPromise) {
    swRegistrationPromise = navigator.serviceWorker
      .register('/sw.js', { updateViaCache: 'none' })
      .catch(() => {
        swRegistrationPromise = null;
        return null;
      });
  }

  return swRegistrationPromise;
}

function getSyncedSignature(userId: string, endpoint: string): string {
  return `${userId}::${endpoint}`;
}

function isAlreadySyncedInSession(userId: string, endpoint: string): boolean {
  try {
    return window.sessionStorage.getItem(SYNCED_ENDPOINT_STORAGE_KEY) === getSyncedSignature(userId, endpoint);
  } catch {
    return false;
  }
}

function markSyncedInSession(userId: string, endpoint: string): void {
  try {
    window.sessionStorage.setItem(SYNCED_ENDPOINT_STORAGE_KEY, getSyncedSignature(userId, endpoint));
  } catch {
    // Ignore storage restriction
  }
}

export function clearSyncedPushSession(): void {
  cachedWebPushSubscribed = false;
  try {
    window.sessionStorage.removeItem(SYNCED_ENDPOINT_STORAGE_KEY);
  } catch {
    // Ignore storage restriction
  }
}

export function isWebPushActiveAndSubscribed(): boolean {
  return cachedWebPushSubscribed;
}

export async function syncWebPushSubscription(userId: string, force = false): Promise<boolean> {
  if (!isWebPushSupported() || getBrowserNotificationPermission() !== 'granted') {
    cachedWebPushSubscribed = false;
    return false;
  }

  const registration = await registerNotificationServiceWorker();
  if (!registration || !registration.pushManager) {
    cachedWebPushSubscribed = false;
    return false;
  }

  let config;
  try {
    config = await pushApi.getConfig();
  } catch {
    return false;
  }

  if (!config.enabled || !config.publicKey) {
    cachedWebPushSubscribed = false;
    useNotificationStore.getState().setServerWebPushEnabled(false);
    return false;
  }

  useNotificationStore.getState().setServerWebPushEnabled(true);

  let subscription = await registration.pushManager.getSubscription();
  if (!subscription) {
    try {
      subscription = await registration.pushManager.subscribe({
        userVisibleOnly: true,
        applicationServerKey: urlBase64ToUint8Array(config.publicKey) as BufferSource,
      });
    } catch {
      cachedWebPushSubscribed = false;
      return false;
    }
  }

  const payload = extractSubscriptionKeys(subscription);
  if (!payload) {
    cachedWebPushSubscribed = false;
    return false;
  }

  cachedWebPushSubscribed = true;
  if (!force && isAlreadySyncedInSession(userId, payload.endpoint)) {
    return true;
  }

  try {
    await pushApi.subscribe(payload);
    markSyncedInSession(userId, payload.endpoint);
    return true;
  } catch {
    return false;
  }
}

export type SubscribeWebPushResult =
  | 'granted'
  | 'denied'
  | 'default'
  | 'unsupported'
  | 'server-disabled';

export async function requestAndSubscribeWebPush(userId?: string): Promise<SubscribeWebPushResult> {
  if (!isWebPushSupported()) {
    return 'unsupported';
  }

  const currentPermission = getBrowserNotificationPermission();
  if (currentPermission === 'denied') {
    return 'denied';
  }

  const permission =
    currentPermission === 'granted' ? 'granted' : await window.Notification.requestPermission();

  if (permission === 'denied') {
    return 'denied';
  }

  if (permission !== 'granted') {
    return 'default';
  }

  const registration = await registerNotificationServiceWorker();
  if (!registration || !registration.pushManager) {
    return 'unsupported';
  }

  try {
    const config = await pushApi.getConfig();
    if (!config.enabled || !config.publicKey) {
      cachedWebPushSubscribed = false;
      useNotificationStore.getState().setServerWebPushEnabled(false);
      return 'server-disabled';
    }

    useNotificationStore.getState().setServerWebPushEnabled(true);

    let subscription = await registration.pushManager.getSubscription();
    if (!subscription) {
      subscription = await registration.pushManager.subscribe({
        userVisibleOnly: true,
        applicationServerKey: urlBase64ToUint8Array(config.publicKey) as BufferSource,
      });
    }

    const payload = extractSubscriptionKeys(subscription);
    if (!payload) {
      return 'unsupported';
    }

    await pushApi.subscribe(payload);
    cachedWebPushSubscribed = true;
    if (userId) {
      markSyncedInSession(userId, payload.endpoint);
    }
    return 'granted';
  } catch {
    return 'server-disabled';
  }
}

export async function unsubscribeWebPush(): Promise<void> {
  clearSyncedPushSession();

  if (!isWebPushSupported()) {
    return;
  }

  try {
    const registration =
      (await navigator.serviceWorker.getRegistration('/')) ??
      (await navigator.serviceWorker.getRegistration());
    const subscription = await registration?.pushManager?.getSubscription();
    if (!subscription) {
      return;
    }

    const endpoint = subscription.endpoint;
    try {
      await Promise.race([
        pushApi.unsubscribe(endpoint),
        new Promise((resolve) => window.setTimeout(resolve, 2500)),
      ]);
    } catch {
      // Best-effort server cleanup; always continue browser unsubscribe so device stops receiving pushes.
    } finally {
      try {
        await subscription.unsubscribe();
      } catch {
        // Ignore browser unsubscribe failures
      }
    }
  } catch {
    // Ignore SW lookup failures
  }
}

export async function showBrowserMessageNotification({
  title,
  body,
  icon,
  conversationId,
}: {
  title: string;
  body: string;
  icon?: string | null;
  conversationId: string;
}): Promise<void> {
  if (
    cachedWebPushSubscribed ||
    !isBrowserNotificationSupported() ||
    getBrowserNotificationPermission() !== 'granted'
  ) {
    return;
  }

  const tag = `boxchatter-conv-${conversationId}`;
  const safeIcon = icon && icon.startsWith('https://') ? icon : '/web-app-manifest-192x192.png';
  const targetUrl = `/messages?conv=${encodeURIComponent(conversationId)}`;

  try {
    const registration = await registerNotificationServiceWorker();
    if (registration && typeof registration.showNotification === 'function') {
      await registration.showNotification(title, {
        body,
        icon: safeIcon,
        tag,
        data: { conversationId, url: targetUrl },
      });
      return;
    }
  } catch {
    // Fallback to Notification constructor below
  }

  try {
    const notification = new window.Notification(title, {
      body,
      icon: safeIcon,
      tag,
    });
    notification.onclick = () => {
      window.focus();
      notification.close();
    };
  } catch {
    // Some mobile browsers forbid direct Notification constructor without SW
  }
}
