import { AppShell, Box, Drawer } from '@mantine/core';
import { useDisclosure } from '@mantine/hooks';
import { Outlet, useLocation } from 'react-router-dom';
import { ChangePasswordModal } from '@/features/auth/components/ChangePasswordModal';
import { FloatingChatDock } from '@/features/chat/components/FloatingChatDock';
import { AppHeader } from '@/features/layout/components/AppHeader';
import { ContactsAside } from '@/features/layout/components/ContactsAside';
import { NavbarContent, NavbarSidebar } from '@/features/layout/components/NavbarSidebar';
import { useSignalR } from '@/hooks/useSignalR';

export function MainLayout() {
  useSignalR();

  const location = useLocation();
  const isMessagesRoute = location.pathname.startsWith('/messages');

  const [mobileNavOpened, { toggle: toggleMobileNav, close: closeMobileNav }] =
    useDisclosure(false);
  const [changePasswordOpened, { open: openChangePassword, close: closeChangePassword }] =
    useDisclosure(false);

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
        breakpoint: 'md',
        collapsed: { mobile: true, desktop: isMessagesRoute },
      }}
      padding={isMessagesRoute ? 0 : 'md'}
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
        title="BOXCHATTER"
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
          <Box maw={960} mx="auto">
            <Outlet />
          </Box>
        )}
      </AppShell.Main>

      {!isMessagesRoute && <ContactsAside />}

      <FloatingChatDock />

      <ChangePasswordModal opened={changePasswordOpened} onClose={closeChangePassword} />
    </AppShell>
  );
}
