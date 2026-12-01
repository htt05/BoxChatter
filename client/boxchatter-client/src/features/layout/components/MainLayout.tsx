import { AppShell, Box } from '@mantine/core';
import { useDisclosure } from '@mantine/hooks';
import { Outlet } from 'react-router-dom';
import { ChangePasswordModal } from '@/features/auth/components/ChangePasswordModal';
import { AppHeader } from '@/features/layout/components/AppHeader';
import { ContactsAside } from '@/features/layout/components/ContactsAside';
import { NavbarSidebar } from '@/features/layout/components/NavbarSidebar';

export function MainLayout() {
  const [mobileNavOpened, { toggle: toggleMobileNav, close: closeMobileNav }] =
    useDisclosure(false);
  const [changePasswordOpened, { open: openChangePassword, close: closeChangePassword }] =
    useDisclosure(false);

  return (
    <AppShell
      header={{ height: 60 }}
      navbar={{
        width: 260,
        breakpoint: 'lg',
        collapsed: { mobile: !mobileNavOpened },
      }}
      aside={{
        width: 280,
        breakpoint: 'md',
        collapsed: { mobile: true, desktop: false },
      }}
      padding="md"
    >
      <AppHeader
        mobileNavOpened={mobileNavOpened}
        onToggleMobileNav={toggleMobileNav}
        onOpenChangePassword={openChangePassword}
      />

      <NavbarSidebar onNavigate={closeMobileNav} />

      <AppShell.Main bg="light-dark(var(--mantine-color-gray-0), var(--mantine-color-dark-8))">
        <Box maw={960} mx="auto">
          <Outlet />
        </Box>
      </AppShell.Main>

      <ContactsAside />

      <ChangePasswordModal opened={changePasswordOpened} onClose={closeChangePassword} />
    </AppShell>
  );
}
