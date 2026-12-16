import { beforeEach, describe, expect, it } from 'vitest';
import {
  BROWSER_NOTIFICATION_ENABLED_STORAGE_KEY,
  BROWSER_PROMPT_DISMISSED_STORAGE_KEY,
  IOS_INSTALL_HINT_DISMISSED_STORAGE_KEY,
  MESSAGE_TOAST_ENABLED_STORAGE_KEY,
  useNotificationStore,
} from '@/stores/useNotificationStore';

describe('useNotificationStore preferences and session state', () => {
  beforeEach(() => {
    window.localStorage.clear();
    useNotificationStore.setState({
      isSoundMuted: false,
      isMessageToastEnabled: true,
      isBrowserNotificationEnabled: true,
      isBrowserPromptDismissed: false,
      isIosInstallHintDismissed: false,
      isBellPopoverOpen: false,
      knownUnreadIds: new Set<string>(),
      initialUnreadNoticeUserId: null,
    });
  });

  it('persists toast, push, and prompt dismissal flags in localStorage', () => {
    const store = useNotificationStore.getState();

    store.toggleMessageToastEnabled();
    expect(useNotificationStore.getState().isMessageToastEnabled).toBe(false);
    expect(window.localStorage.getItem(MESSAGE_TOAST_ENABLED_STORAGE_KEY)).toBe('false');

    store.setBrowserNotificationEnabled(false);
    expect(window.localStorage.getItem(BROWSER_NOTIFICATION_ENABLED_STORAGE_KEY)).toBe('false');

    store.setBrowserPromptDismissed(true);
    expect(window.localStorage.getItem(BROWSER_PROMPT_DISMISSED_STORAGE_KEY)).toBe('true');

    store.setIosInstallHintDismissed(true);
    expect(window.localStorage.getItem(IOS_INSTALL_HINT_DISMISSED_STORAGE_KEY)).toBe('true');
  });

  it('resets session-only notification state on logout', () => {
    const store = useNotificationStore.getState();
    store.setInitialUnreadNoticeUserId('user-1');
    store.recordKnownUnreadIds(['n1', 'n2']);
    store.setBellPopoverOpen(true);

    store.resetNotificationSessionState();

    const state = useNotificationStore.getState();
    expect(state.initialUnreadNoticeUserId).toBeNull();
    expect(state.knownUnreadIds.size).toBe(0);
    expect(state.isBellPopoverOpen).toBe(false);
  });
});
