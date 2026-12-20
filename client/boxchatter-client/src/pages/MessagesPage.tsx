import { useEffect, useState } from 'react';
import { Box, Button, Group, Stack } from '@mantine/core';
import { useDisclosure } from '@mantine/hooks';
import { useQueryClient } from '@tanstack/react-query';
import { MessageCircle, SquarePen, Users } from 'lucide-react';
import { useSearchParams } from 'react-router-dom';
import { EmptyState } from '@/components/ui/EmptyState';
import classes from '@/features/chat/components/Chat.module.css';
import { ChatInfoPanel } from '@/features/chat/components/ChatInfoPanel';
import { ChatWindow } from '@/features/chat/components/ChatWindow';
import { ConversationList } from '@/features/chat/components/ConversationList';
import { CreateGroupModal } from '@/features/chat/components/CreateGroupModal';
import { NewMessageModal } from '@/features/chat/components/NewMessageModal';
import { useConversations } from '@/features/chat/hooks/useChat';
import { useIsTabletOrBelow } from '@/hooks/useResponsive';
import { useAuthStore } from '@/stores/useAuthStore';
import { useChatStore } from '@/stores/useChatStore';

export function MessagesPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const queryClient = useQueryClient();
  const currentUserId = useAuthStore((state) => state.user?.id ?? '');
  const activeConversationId = useChatStore((state) => state.activeConversationId);
  const setActiveConversation = useChatStore((state) => state.setActiveConversation);
  const setGlobalMobileThreadOpen = useChatStore((state) => state.setMobileThreadOpen);

  const isCompactInfoViewport = useIsTabletOrBelow();
  const [infoPanelOpen, setInfoPanelOpen] = useState(true);
  const [mobileOverlayInfoOpen, setMobileOverlayInfoOpen] = useState(false);
  const [mobileThreadOpen, setMobileThreadOpen] = useState(false);

  const [newMsgOpened, { open: openNewMsg, close: closeNewMsg }] = useDisclosure(false);
  const [createGroupOpened, { open: openCreateGroup, close: closeCreateGroup }] =
    useDisclosure(false);

  const { data: conversations = [], isLoading } = useConversations();

  const queryConvId = searchParams.get('conv');
  const resolvedActiveId =
    queryConvId ??
    (activeConversationId && conversations.some((c) => c.id === activeConversationId)
      ? activeConversationId
      : null);

  useEffect(() => {
    if (queryConvId && !isLoading && !conversations.some((c) => c.id === queryConvId)) {
      void queryClient.invalidateQueries({ queryKey: ['conversations'] });
    }
  }, [conversations, isLoading, queryClient, queryConvId]);

  const activeConversation = conversations.find((c) => c.id === resolvedActiveId) ?? null;
  const isMobileThreadVisible = Boolean(
    (queryConvId && resolvedActiveId) || (mobileThreadOpen && resolvedActiveId),
  );

  useEffect(() => {
    setGlobalMobileThreadOpen(isMobileThreadVisible);
    return () => {
      setGlobalMobileThreadOpen(false);
    };
  }, [isMobileThreadVisible, setGlobalMobileThreadOpen]);

  // Keep /messages pinned cleanly inside the iOS Safari / mobile visualViewport so the
  // composer never double-shifts above the soft keyboard when iOS scrolls vv.offsetTop.
  useEffect(() => {
    if (typeof window === 'undefined' || !window.visualViewport) {
      return;
    }

    const vv = window.visualViewport;
    let rafId: number | null = null;

    const applyViewportMetrics = () => {
      rafId = null;
      const root = document.documentElement;
      if (window.innerWidth >= 768) {
        root.style.removeProperty('--chat-vvh');
        root.style.removeProperty('--chat-vv-top');
        root.style.removeProperty('--chat-composer-pb');
        delete root.dataset.chatKeyboardOpen;
        return;
      }

      const height = Math.round(vv.height);
      const offsetTop = Math.max(0, Math.round(vv.offsetTop));
      const keyboardOpen = window.innerHeight - height > 120;

      root.style.setProperty('--chat-vvh', `${height}px`);
      root.style.setProperty('--chat-vv-top', `${offsetTop}px`);
      root.style.setProperty(
        '--chat-composer-pb',
        keyboardOpen ? '8px' : 'max(10px, env(safe-area-inset-bottom))',
      );

      if (keyboardOpen && isMobileThreadVisible) {
        root.dataset.chatKeyboardOpen = 'true';
        if (window.scrollY !== 0) {
          window.scrollTo(0, 0);
        }
      } else {
        delete root.dataset.chatKeyboardOpen;
      }
    };

    const syncViewportHeight = () => {
      if (rafId !== null) {
        return;
      }
      rafId = window.requestAnimationFrame(applyViewportMetrics);
    };

    applyViewportMetrics();
    vv.addEventListener('resize', syncViewportHeight);
    vv.addEventListener('scroll', syncViewportHeight);
    window.addEventListener('orientationchange', syncViewportHeight);

    return () => {
      if (rafId !== null) {
        window.cancelAnimationFrame(rafId);
      }
      vv.removeEventListener('resize', syncViewportHeight);
      vv.removeEventListener('scroll', syncViewportHeight);
      window.removeEventListener('orientationchange', syncViewportHeight);
      const root = document.documentElement;
      root.style.removeProperty('--chat-vvh');
      root.style.removeProperty('--chat-vv-top');
      root.style.removeProperty('--chat-composer-pb');
      delete root.dataset.chatKeyboardOpen;
    };
  }, [isMobileThreadVisible]);

  const handleSelectConversation = (conversationId: string) => {
    setActiveConversation(conversationId);
    if (queryConvId) {
      setSearchParams({}, { replace: true });
    }
    setMobileThreadOpen(true);
  };

  const handleMobileBack = () => {
    if (queryConvId) {
      setSearchParams({}, { replace: true });
    }
    setActiveConversation(null);
    setMobileThreadOpen(false);
    setMobileOverlayInfoOpen(false);
  };

  const handleToggleInfo = () => {
    if (isCompactInfoViewport) {
      setMobileOverlayInfoOpen((prev) => !prev);
    } else {
      setInfoPanelOpen((prev) => !prev);
    }
  };

  const showInfoPanel = activeConversation
    ? isCompactInfoViewport
      ? mobileOverlayInfoOpen
      : infoPanelOpen
    : false;

  return (
    <>
      <Box
        className={`${classes.messengerShell} ${
          !isMobileThreadVisible ? classes.messengerShellWithBottomNav : ''
        }`}
      >
        <Box
          className={`${classes.paneConversationsWrapper} ${
            isMobileThreadVisible ? classes.paneConversationsHiddenMobile : ''
          }`}
        >
          <ConversationList
            conversations={conversations}
            activeConversationId={resolvedActiveId}
            currentUserId={currentUserId}
            isLoading={isLoading}
            onSelectConversation={handleSelectConversation}
            onOpenNewMessage={openNewMsg}
            onOpenCreateGroup={openCreateGroup}
          />
        </Box>

        <Box
          className={`${classes.paneChat} ${
            !isMobileThreadVisible ? classes.paneChatHiddenMobile : ''
          }`}
        >
          {resolvedActiveId ? (
            <ChatWindow
              conversationId={resolvedActiveId}
              variant="page"
              infoPanelOpen={showInfoPanel}
              onToggleInfoPanel={handleToggleInfo}
              onMobileBack={handleMobileBack}
            />
          ) : (
            <Box
              flex={1}
              px="md"
              style={{ display: 'flex', alignItems: 'center', justifyContent: 'center' }}
            >
              <Stack align="center" gap="sm">
                <EmptyState
                  icon={<MessageCircle size={28} />}
                  title={
                    conversations.length === 0
                      ? 'Chưa có cuộc trò chuyện'
                      : 'Chọn một cuộc trò chuyện'
                  }
                  description={
                    conversations.length === 0
                      ? 'Bắt đầu nhắn tin với bạn bè hoặc tạo nhóm chat mới.'
                      : 'Chọn một cuộc trò chuyện ở danh sách bên trái hoặc bắt đầu đoạn chat mới.'
                  }
                />
                <Group gap="xs" wrap="wrap" justify="center">
                  <Button leftSection={<SquarePen size={15} />} onClick={openNewMsg}>
                    Tin nhắn mới
                  </Button>
                  <Button variant="light" leftSection={<Users size={15} />} onClick={openCreateGroup}>
                    Tạo nhóm chat
                  </Button>
                </Group>
              </Stack>
            </Box>
          )}
        </Box>

        {activeConversation && (isCompactInfoViewport || infoPanelOpen) && (
          <ChatInfoPanel
            conversation={activeConversation}
            currentUserId={currentUserId}
            isOverlay={isCompactInfoViewport}
            overlayOpened={mobileOverlayInfoOpen}
            onCloseOverlay={() => setMobileOverlayInfoOpen(false)}
            onLeftGroup={() => {
              setActiveConversation(null);
              setMobileThreadOpen(false);
              setMobileOverlayInfoOpen(false);
            }}
          />
        )}
      </Box>

      <NewMessageModal
        opened={newMsgOpened}
        onClose={closeNewMsg}
        onSelectConversation={handleSelectConversation}
      />

      <CreateGroupModal
        opened={createGroupOpened}
        onClose={closeCreateGroup}
        onCreated={handleSelectConversation}
      />
    </>
  );
}
