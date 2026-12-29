/* global self, clients, caches, fetch */

const STATIC_CACHE_NAME = 'boxchatter-static-v1';
const APP_SHELL_URLS = [
  '/',
  '/site.webmanifest',
  '/theme-init.js',
  '/apple-touch-icon.png',
  '/web-app-manifest-192x192.png',
];

self.addEventListener('install', (event) => {
  event.waitUntil(
    (async () => {
      try {
        const cache = await caches.open(STATIC_CACHE_NAME);
        await cache.addAll(APP_SHELL_URLS);
      } catch {
        // Ignore precache failures so SW installation never blocks push notifications.
      }
      await self.skipWaiting();
    })(),
  );
});

self.addEventListener('activate', (event) => {
  event.waitUntil(
    (async () => {
      try {
        const keys = await caches.keys();
        await Promise.all(
          keys
            .filter((key) => key.startsWith('boxchatter-static-') && key !== STATIC_CACHE_NAME)
            .map((key) => caches.delete(key)),
        );
      } catch {
        // Ignore cache cleanup errors.
      }
      await self.clients.claim();
    })(),
  );
});

self.addEventListener('fetch', (event) => {
  const { request } = event;
  if (request.method !== 'GET') {
    return;
  }

  let url;
  try {
    url = new URL(request.url);
  } catch {
    return;
  }

  if (url.origin !== self.location.origin) {
    return;
  }

  // Never cache dynamic API, SignalR, uploads, or the service worker script itself.
  if (
    url.pathname.startsWith('/api/') ||
    url.pathname.startsWith('/hubs/') ||
    url.pathname.startsWith('/uploads/') ||
    url.pathname === '/sw.js'
  ) {
    return;
  }

  // Hashed Vite assets are immutable: cache-first.
  if (url.pathname.startsWith('/assets/')) {
    event.respondWith(
      caches.open(STATIC_CACHE_NAME).then(async (cache) => {
        const cached = await cache.match(request);
        if (cached) {
          return cached;
        }
        const response = await fetch(request);
        if (response && response.ok) {
          cache.put(request, response.clone()).catch(() => {});
        }
        return response;
      }),
    );
    return;
  }

  // HTML navigations: network-first with cached app shell fallback.
  if (request.mode === 'navigate') {
    event.respondWith(
      fetch(request).catch(async () => {
        const cache = await caches.open(STATIC_CACHE_NAME);
        return (await cache.match('/')) || Response.error();
      }),
    );
    return;
  }

  // Lightweight static assets (manifest, icons, sounds): stale-while-revalidate.
  if (
    url.pathname === '/site.webmanifest' ||
    url.pathname === '/theme-init.js' ||
    url.pathname.startsWith('/sounds/') ||
    /\.(png|ico|svg)$/.test(url.pathname)
  ) {
    event.respondWith(
      caches.open(STATIC_CACHE_NAME).then(async (cache) => {
        const cached = await cache.match(request);
        const networkPromise = fetch(request)
          .then((response) => {
            if (response && response.ok) {
              cache.put(request, response.clone()).catch(() => {});
            }
            return response;
          })
          .catch(() => cached);
        return cached || networkPromise;
      }),
    );
  }
});

function parsePushPayload(event) {
  const fallback = {
    type: 'message',
    title: 'BoxChatter',
    body: 'Bạn có tin nhắn mới',
    icon: '/web-app-manifest-192x192.png',
    tag: 'boxchatter-message',
    conversationId: '',
    callId: '',
    requireInteraction: false,
    rejectUrl: '',
    rejectToken: '',
    actions: undefined,
    url: '/messages',
  };

  if (!event.data) {
    return fallback;
  }

  try {
    const data = event.data.json();
    return {
      type: data.type || fallback.type,
      title: data.title || fallback.title,
      body: data.body || fallback.body,
      icon: data.icon || fallback.icon,
      tag: data.tag || (data.conversationId ? `boxchatter-conv-${data.conversationId}` : fallback.tag),
      conversationId: data.conversationId || '',
      callId: data.callId || '',
      requireInteraction: Boolean(data.requireInteraction),
      rejectUrl: data.rejectUrl || '',
      rejectToken: data.rejectToken || '',
      actions: Array.isArray(data.actions) ? data.actions : undefined,
      url: data.url || (data.conversationId ? `/messages?conv=${encodeURIComponent(data.conversationId)}` : '/messages'),
    };
  } catch {
    try {
      const text = event.data.text();
      return {
        ...fallback,
        body: text || fallback.body,
      };
    } catch {
      return fallback;
    }
  }
}

function isClientViewingConversation(client, conversationId) {
  if (!client || !conversationId || !client.focused || client.visibilityState !== 'visible') {
    return false;
  }

  try {
    const parsedUrl = new URL(client.url);
    return parsedUrl.pathname.startsWith('/messages')
      && parsedUrl.searchParams.get('conv') === conversationId;
  } catch {
    return false;
  }
}

self.addEventListener('push', (event) => {
  const payload = parsePushPayload(event);

  event.waitUntil(
    (async () => {
      let isApplePush = false;
      try {
        const subscription = await self.registration.pushManager.getSubscription();
        isApplePush = Boolean(
          subscription &&
            subscription.endpoint &&
            subscription.endpoint.startsWith('https://web.push.apple.com/'),
        );
      } catch {
        isApplePush = false;
      }

      const windowClients = await self.clients.matchAll({
        type: 'window',
        includeUncontrolled: true,
      });

      if (payload.type === 'incoming-call') {
        const hasFocusedApp = windowClients.some(
          (client) => client && client.focused && client.visibilityState === 'visible',
        );
        if (hasFocusedApp) {
          return;
        }
      } else if (!isApplePush && payload.conversationId) {
        const activelyViewing = windowClients.some((client) =>
          isClientViewingConversation(client, payload.conversationId),
        );

        if (activelyViewing) {
          return;
        }
      }

      const notificationOptions = {
        body: payload.body,
        icon: payload.icon,
        tag: payload.tag,
        renotify: true,
        requireInteraction: payload.type === 'incoming-call' ? true : payload.requireInteraction,
        data: {
          type: payload.type,
          conversationId: payload.conversationId,
          callId: payload.callId,
          rejectUrl: payload.rejectUrl,
          rejectToken: payload.rejectToken,
          url: payload.url,
        },
      };

      if (payload.actions && payload.actions.length > 0) {
        notificationOptions.actions = payload.actions;
      }

      await self.registration.showNotification(payload.title, notificationOptions);
    })(),
  );
});

self.addEventListener('notificationclick', (event) => {
  event.notification.close();

  const data = event.notification.data || {};
  const action = event.action || '';
  const conversationId = data.conversationId || '';
  const callId = data.callId || '';

  if (data.type === 'incoming-call' && action === 'reject' && data.rejectUrl && data.rejectToken) {
    event.waitUntil(
      fetch(data.rejectUrl, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ token: data.rejectToken }),
      }).catch(() => {
        // Ignore silent reject network failures when call already timed out.
      }),
    );
    return;
  }

  const isCallAccept = data.type === 'incoming-call' && callId;
  const targetUrl = isCallAccept
    ? `/messages?conv=${encodeURIComponent(conversationId)}&call=${encodeURIComponent(callId)}&callAction=${action === 'accept' ? 'accept' : 'ring'}`
    : data.url || (conversationId ? `/messages?conv=${encodeURIComponent(conversationId)}` : '/messages');

  event.waitUntil(
    (async () => {
      const windowClients = await self.clients.matchAll({
        type: 'window',
        includeUncontrolled: true,
      });

      const reusableClient = windowClients.find((client) => {
        try {
          const parsed = new URL(client.url);
          return (
            parsed.origin === self.location.origin &&
            !parsed.pathname.startsWith('/login') &&
            !parsed.pathname.startsWith('/register')
          );
        } catch {
          return false;
        }
      });

      if (reusableClient && 'focus' in reusableClient) {
        await reusableClient.focus();
        if (isCallAccept) {
          reusableClient.postMessage({
            type: 'INCOMING_CALL_ACTION',
            callId,
            conversationId,
            action: action === 'accept' ? 'accept' : 'ring',
            url: targetUrl,
          });
        } else {
          reusableClient.postMessage({
            type: 'OPEN_CONVERSATION',
            conversationId,
            url: targetUrl,
          });
        }
        return;
      }

      if (self.clients.openWindow) {
        await self.clients.openWindow(targetUrl);
      }
    })(),
  );
});

self.addEventListener('pushsubscriptionchange', (event) => {
  event.waitUntil(
    (async () => {
      try {
        if (event.oldSubscription && event.oldSubscription.options) {
          await self.registration.pushManager.subscribe(event.oldSubscription.options);
        }
      } catch {
        // Ignore background resubscribe errors; client will re-sync on next app open.
      }

      const windowClients = await self.clients.matchAll({
        type: 'window',
        includeUncontrolled: true,
      });

      for (const client of windowClients) {
        client.postMessage({ type: 'PUSH_SUBSCRIPTION_CHANGED' });
      }
    })(),
  );
});
