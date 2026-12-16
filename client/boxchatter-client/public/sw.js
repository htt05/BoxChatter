/* global self, clients */

self.addEventListener('install', (event) => {
  event.waitUntil(self.skipWaiting());
});

self.addEventListener('activate', (event) => {
  event.waitUntil(self.clients.claim());
});

function parsePushPayload(event) {
  const fallback = {
    title: 'BoxChatter',
    body: 'Bạn có tin nhắn mới',
    icon: '/web-app-manifest-192x192.png',
    tag: 'boxchatter-message',
    conversationId: '',
    url: '/messages',
  };

  if (!event.data) {
    return fallback;
  }

  try {
    const data = event.data.json();
    return {
      title: data.title || fallback.title,
      body: data.body || fallback.body,
      icon: data.icon || fallback.icon,
      tag: data.tag || (data.conversationId ? `boxchatter-conv-${data.conversationId}` : fallback.tag),
      conversationId: data.conversationId || '',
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

      if (!isApplePush && payload.conversationId) {
        const windowClients = await self.clients.matchAll({
          type: 'window',
          includeUncontrolled: true,
        });

        const activelyViewing = windowClients.some((client) =>
          isClientViewingConversation(client, payload.conversationId),
        );

        if (activelyViewing) {
          return;
        }
      }

      await self.registration.showNotification(payload.title, {
        body: payload.body,
        icon: payload.icon,
        tag: payload.tag,
        renotify: true,
        data: {
          conversationId: payload.conversationId,
          url: payload.url,
        },
      });
    })(),
  );
});

self.addEventListener('notificationclick', (event) => {
  event.notification.close();

  const data = event.notification.data || {};
  const conversationId = data.conversationId || '';
  const targetUrl = data.url || (conversationId ? `/messages?conv=${encodeURIComponent(conversationId)}` : '/messages');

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
        reusableClient.postMessage({
          type: 'OPEN_CONVERSATION',
          conversationId,
          url: targetUrl,
        });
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
