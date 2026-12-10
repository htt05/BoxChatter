import { useMediaQuery } from '@mantine/hooks';

/**
 * Shared responsive hooks aligned with Mantine v7 default breakpoints:
 * - sm: 48em (768px) -> mobile is < 768px (base & xs)
 * - md: 62em (992px) -> belowDesktop is < 992px (NavbarSidebar uses Drawer below md)
 * - lg: 75em (1200px) -> tabletOrBelow is < 1200px (ContactsAside & ChatInfoPanel collapse below lg)
 */
export function useIsMobile(): boolean {
  return Boolean(useMediaQuery('(max-width: 47.99em)'));
}

export function useIsCompact(): boolean {
  return Boolean(useMediaQuery('(max-width: 61.99em)'));
}

export function useIsTabletOrBelow(): boolean {
  return Boolean(useMediaQuery('(max-width: 74.99em)'));
}
