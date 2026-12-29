import { useEffect, useLayoutEffect, useRef, useState } from 'react';
import { Box, Button, Center, Group, Loader, Stack, Text } from '@mantine/core';
import { ArrowDown, Newspaper, Users } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { EmptyState } from '@/components/ui/EmptyState';
import { CreatePostBox } from '@/features/feed/components/CreatePostBox';
import { PostFeedList } from '@/features/feed/components/PostFeedList';
import { useFeedPosts, useRefreshFeedPosts } from '@/features/feed/hooks/usePosts';
import { isStandalonePwa } from '@/features/notifications/utils/browserNotification';
import { useFeedStore } from '@/stores/useFeedStore';

const PULL_REFRESH_THRESHOLD = 56;
const MAX_PULL_DISTANCE = 88;

function isInsideInteractiveOverlay(target: EventTarget | null): boolean {
  if (!(target instanceof Element)) {
    return false;
  }
  return Boolean(target.closest('[role="dialog"], [data-mantine-modal], .mantine-Drawer-content'));
}

export function HomePage() {
  const navigate = useNavigate();
  const feedQuery = useFeedPosts();
  const { refreshFeed, isRefreshing } = useRefreshFeedPosts();
  const pendingRefresh = useFeedStore((state) => state.pendingRefresh);

  const [pullDistance, setPullDistance] = useState(0);
  const pullDistanceRef = useRef(0);
  const feedContainerRef = useRef<HTMLDivElement | null>(null);
  const isRefreshingRef = useRef(isRefreshing);
  const isRestoringScrollRef = useRef(false);
  const isMountedRef = useRef(true);

  useEffect(() => {
    isRefreshingRef.current = isRefreshing;
  }, [isRefreshing]);

  useEffect(() => {
    isMountedRef.current = true;
    return () => {
      isMountedRef.current = false;
    };
  }, []);

  // Restore saved scroll position when returning to Feed from another tab, unless a Logo refresh was requested.
  useLayoutEffect(() => {
    if (useFeedStore.getState().consumePendingRefresh()) {
      window.scrollTo({ top: 0, behavior: 'instant' as ScrollBehavior });
      void refreshFeed();
      return;
    }

    const targetY = useFeedStore.getState().savedScrollY;
    if (targetY <= 0) {
      return;
    }

    isRestoringScrollRef.current = true;
    window.scrollTo({ top: targetY, behavior: 'instant' as ScrollBehavior });

    let frameCount = 0;
    let rafId = 0;

    const verifyRestore = () => {
      if (!isMountedRef.current || window.location.pathname !== '/') {
        isRestoringScrollRef.current = false;
        return;
      }

      const maxScrollable =
        document.documentElement.scrollHeight - document.documentElement.clientHeight;
      if (Math.abs(window.scrollY - targetY) > 4 && maxScrollable >= targetY) {
        window.scrollTo({ top: targetY, behavior: 'instant' as ScrollBehavior });
      }

      frameCount += 1;
      if (frameCount < 4 && Math.abs(window.scrollY - targetY) > 4) {
        rafId = window.requestAnimationFrame(verifyRestore);
      } else {
        isRestoringScrollRef.current = false;
      }
    };

    rafId = window.requestAnimationFrame(verifyRestore);
    return () => {
      window.cancelAnimationFrame(rafId);
      isRestoringScrollRef.current = false;
    };
  }, [refreshFeed]);

  // Handle Logo clicks while HomePage is already mounted.
  useEffect(() => {
    if (!pendingRefresh) {
      return;
    }
    if (useFeedStore.getState().consumePendingRefresh()) {
      window.scrollTo({ top: 0, behavior: 'smooth' });
      void refreshFeed();
    }
  }, [pendingRefresh, refreshFeed]);

  // Track current Feed scroll position so switching tabs and returning preserves the post being viewed.
  useEffect(() => {
    let rafId: number | null = null;

    const handleScroll = () => {
      if (
        !isMountedRef.current ||
        isRestoringScrollRef.current ||
        window.location.pathname !== '/'
      ) {
        return;
      }

      if (rafId !== null) {
        return;
      }

      rafId = window.requestAnimationFrame(() => {
        rafId = null;
        if (
          isMountedRef.current &&
          !isRestoringScrollRef.current &&
          window.location.pathname === '/'
        ) {
          useFeedStore.getState().setSavedScrollY(window.scrollY);
        }
      });
    };

    window.addEventListener('scroll', handleScroll, { passive: true });
    return () => {
      window.removeEventListener('scroll', handleScroll);
      if (rafId !== null) {
        window.cancelAnimationFrame(rafId);
      }
    };
  }, []);

  // Custom pull-to-refresh only in standalone PWA (where Safari/Chrome native pull-to-refresh is unavailable).
  useEffect(() => {
    const container = feedContainerRef.current;
    if (!container || !isStandalonePwa()) {
      return;
    }

    let tracking = false;
    let isPulling = false;
    let startX = 0;
    let startY = 0;

    const resetPull = () => {
      tracking = false;
      isPulling = false;
      pullDistanceRef.current = 0;
      setPullDistance(0);
    };

    const handleTouchStart = (event: TouchEvent) => {
      if (
        window.location.pathname !== '/' ||
        window.scrollY > 1 ||
        isRefreshingRef.current ||
        event.touches.length !== 1 ||
        isInsideInteractiveOverlay(event.target)
      ) {
        tracking = false;
        isPulling = false;
        return;
      }

      const touch = event.touches[0];
      tracking = true;
      isPulling = false;
      startX = touch.clientX;
      startY = touch.clientY;
    };

    const handleTouchMove = (event: TouchEvent) => {
      if (!tracking || event.touches.length !== 1) {
        return;
      }

      const touch = event.touches[0];
      const dx = touch.clientX - startX;
      const dy = touch.clientY - startY;

      if (!isPulling) {
        if (dy > 10 && dy > Math.abs(dx) * 1.2 && window.scrollY <= 1) {
          isPulling = true;
        } else if (dy < -5 || Math.abs(dx) > 10) {
          tracking = false;
          return;
        } else {
          return;
        }
      }

      if (dy <= 0) {
        resetPull();
        return;
      }

      if (event.cancelable) {
        event.preventDefault();
      }

      const damped = Math.min(MAX_PULL_DISTANCE, Math.max(0, dy * 0.45));
      pullDistanceRef.current = damped;
      setPullDistance(damped);
    };

    const handleTouchEnd = () => {
      if (!tracking) {
        return;
      }
      const shouldRefresh = isPulling && pullDistanceRef.current >= PULL_REFRESH_THRESHOLD;
      resetPull();
      if (shouldRefresh) {
        void refreshFeed();
      }
    };

    container.addEventListener('touchstart', handleTouchStart, { passive: true });
    container.addEventListener('touchmove', handleTouchMove, { passive: false });
    container.addEventListener('touchend', handleTouchEnd, { passive: true });
    container.addEventListener('touchcancel', resetPull, { passive: true });

    return () => {
      container.removeEventListener('touchstart', handleTouchStart);
      container.removeEventListener('touchmove', handleTouchMove);
      container.removeEventListener('touchend', handleTouchEnd);
      container.removeEventListener('touchcancel', resetPull);
    };
  }, [refreshFeed]);

  const isReadyToRelease = pullDistance >= PULL_REFRESH_THRESHOLD;
  const indicatorHeight = isRefreshing ? 40 : pullDistance > 0 ? Math.max(28, pullDistance) : 0;

  return (
    <Stack ref={feedContainerRef} gap="md" maw={680} mx="auto">
      {indicatorHeight > 0 && (
        <Box
          style={{
            height: indicatorHeight,
            overflow: 'hidden',
            transition: pullDistance > 0 ? 'none' : 'height 180ms ease',
          }}
        >
          <Center h="100%">
            <Group gap="xs" align="center">
              {isRefreshing ? (
                <>
                  <Loader size="xs" />
                  <Text size="xs" c="dimmed" fw={500}>
                    Đang tải lại bảng tin...
                  </Text>
                </>
              ) : (
                <>
                  <ArrowDown
                    size={15}
                    style={{
                      transform: isReadyToRelease ? 'rotate(180deg)' : 'rotate(0deg)',
                      transition: 'transform 150ms ease',
                      color: isReadyToRelease
                        ? 'var(--mantine-color-blue-filled)'
                        : 'var(--mantine-color-dimmed)',
                    }}
                  />
                  <Text size="xs" c={isReadyToRelease ? 'blue' : 'dimmed'} fw={500}>
                    {isReadyToRelease ? 'Thả ra để tải lại bảng tin' : 'Kéo xuống để làm mới'}
                  </Text>
                </>
              )}
            </Group>
          </Center>
        </Box>
      )}

      <CreatePostBox />

      <PostFeedList
        query={feedQuery}
        emptyState={
          <EmptyState
            icon={<Newspaper size={26} />}
            title="Bảng tin của bạn đang trống"
            description="Hãy đăng bài viết đầu tiên hoặc kết nối thêm bạn bè để xem những khoảnh khắc mới nhất."
            action={
              <Button leftSection={<Users size={15} />} onClick={() => navigate('/friends')}>
                Tìm bạn bè
              </Button>
            }
          />
        }
      />
    </Stack>
  );
}
