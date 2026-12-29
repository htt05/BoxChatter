import { useEffect } from 'react';
import { AppShell, Box, Drawer } from '@mantine/core';
import { useDisclosure, useMediaQuery } from '@mantine/hooks';
import { Outlet, useLocation } from 'react-router-dom';
import { BrandLogo } from '@/components/ui/BrandLogo';
import { ChangePasswordModal } from '@/features/auth/components/ChangePasswordModal';
import { CallManager } from '@/features/call/components/CallManager';
import { FloatingChatDock } from '@/features/chat/components/FloatingChatDock';
import { useConversationPresenceSync } from '@/features/chat/hooks/useChat';
import { AppHeader } from '@/features/layout/components/AppHeader';
import { ContactsAside } from '@/features/layout/components/ContactsAside';
import { MobileBottomNav } from '@/features/layout/components/MobileBottomNav';
import { NavbarContent, NavbarSidebar } from '@/features/layout/components/NavbarSidebar';
import { BrowserNotificationBanner } from '@/features/notifications/components/BrowserNotificationBanner';
import { useDocumentTitleUnreadBadge } from '@/features/notifications/hooks/useDocumentTitleUnreadBadge';
import { useInitialUnreadNotice } from '@/features/notifications/hooks/useInitialUnreadNotice';
import { useMessageNotifier } from '@/features/notifications/hooks/useMessageNotifier';
import { useIsMobile } from '@/hooks/useResponsive';
import { useSignalR } from '@/hooks/useSignalR';
import { useChatStore } from '@/stores/useChatStore';

export function MainLayout() {
  useSignalR();
  useConversationPresenceSync();
  useMessageNotifier();
  useDocumentTitleUnreadBadge();
  useInitialUnreadNotice();

  const location = useLocation();
  const isMobile = useIsMobile();
  const isDesktopAside = useMediaQuery('(min-width: 75em)') ?? false;
  const isMessagesRoute = location.pathname.startsWith('/messages');
  const isMobileThreadOpen = useChatStore((state) => state.isMobileThreadOpen);

  const [mobileNavOpened, { toggle: toggleMobileNav, close: closeMobileNav }] =
    useDisclosure(false);
  const [changePasswordOpened, { open: openChangePassword, close: closeChangePassword }] =
    useDisclosure(false);

  useEffect(() => {
    // Non-feed routes should start at top while '/' restores its saved feed scroll position.
    if (location.pathname !== '/') {
      window.scrollTo({ top: 0, behavior: 'instant' as ScrollBehavior });
    }
  }, [location.pathname]);

  return (
    <AppShell
      header={{ height: 60 }}
      navbar={{
        width: 260,
        breakpoint: 'md',
        collapsed: { mobile: true },
      }}
      aside={{
        width: 280,
        breakpoint: 'lg',
        collapsed: { mobile: true, desktop: isMessagesRoute },
      }}
      padding={isMessagesRoute ? 0 : { base: 'xs', sm: 'md' }}
    >
      <AppHeader
        mobileNavOpened={mobileNavOpened}
        onToggleMobileNav={toggleMobileNav}
        onOpenChangePassword={openChangePassword}
      />

      <NavbarSidebar onNavigate={closeMobileNav} />

      <Drawer
        opened={mobileNavOpened}
        onClose={closeMobileNav}
        title={<BrandLogo size={isMobile ? 'sm' : 'md'} />}
        size={270}
        padding="sm"
        hiddenFrom="md"
      >
        <NavbarContent onNavigate={closeMobileNav} />
      </Drawer>

      <AppShell.Main bg="light-dark(var(--mantine-color-gray-0), var(--mantine-color-dark-8))">
        {isMessagesRoute ? (
          <Outlet />
        ) : (
          <Box maw={960} mx="auto" pb={{ base: 'calc(72px + env(safe-area-inset-bottom, 0px))', sm: 0 }}>
            <BrowserNotificationBanner />
            <Outlet />
          </Box>
        )}
      </AppShell.Main>

      {!isMessagesRoute && isDesktopAside && <ContactsAside />}

      {isMobile && !(isMessagesRoute && isMobileThreadOpen) && <MobileBottomNav />}

      <FloatingChatDock />

      <CallManager />

      <ChangePasswordModal opened={changePasswordOpened} onClose={closeChangePassword} />
    </AppShell>
  );
}
