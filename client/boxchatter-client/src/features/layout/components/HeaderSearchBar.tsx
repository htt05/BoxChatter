import { useState } from 'react';
import { ActionIcon, Box, Drawer, Popover, TextInput, Tooltip } from '@mantine/core';
import { useClickOutside, useDebouncedValue, useDisclosure } from '@mantine/hooks';
import { Search, X } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { useSendFriendRequest } from '@/features/friends/hooks/useFriends';
import { SearchResultsPanel } from '@/features/layout/components/SearchResultsPanel';
import { useUserSearch } from '@/features/profile/hooks/useProfile';
import { useIsMobile } from '@/hooks/useResponsive';

interface HeaderSearchBarProps {
  mode?: 'inline' | 'icon';
}

export function HeaderSearchBar({ mode = 'inline' }: HeaderSearchBarProps) {
  const isMobile = useIsMobile();
  const [query, setQuery] = useState('');
  const [popoverOpened, setPopoverOpened] = useState(false);
  const [drawerOpened, { open: openDrawer, close: closeDrawer }] = useDisclosure(false);
  const [debouncedQuery] = useDebouncedValue(query, 300);
  const navigate = useNavigate();

  const containerRef = useClickOutside(() => setPopoverOpened(false));
  const { data: results = [], isFetching } = useUserSearch(debouncedQuery, 10);
  const sendRequestMutation = useSendFriendRequest();

  const trimmed = debouncedQuery.trim();
  const canQuery = trimmed.length >= 2;

  const handleOpenSearchPage = () => {
    if (!query.trim()) {
      return;
    }
    setPopoverOpened(false);
    closeDrawer();
    navigate(`/search?q=${encodeURIComponent(query.trim())}`);
  };

  const handleSelectUser = (userId: string) => {
    setPopoverOpened(false);
    closeDrawer();
    navigate(`/profile/${userId}`);
  };

  const renderInput = (autoFocus = false) => (
    <TextInput
      id={mode === 'icon' ? 'mobile-global-search' : 'header-global-search'}
      name="headerSearch"
      placeholder="Tìm kiếm bạn bè..."
      size="sm"
      autoFocus={autoFocus}
      value={query}
      onFocus={() => setPopoverOpened(true)}
      onChange={(event) => {
        setQuery(event.currentTarget.value);
        setPopoverOpened(true);
      }}
      onKeyDown={(event) => {
        if (event.key === 'Enter') {
          event.preventDefault();
          handleOpenSearchPage();
        }
      }}
      leftSection={<Search size={15} />}
      rightSection={
        query.length > 0 ? (
          <ActionIcon
            variant="subtle"
            color="gray"
            size={isMobile ? 40 : 'sm'}
            onClick={() => {
              setQuery('');
              setPopoverOpened(false);
            }}
            aria-label="Xóa từ khóa"
          >
            <X size={14} />
          </ActionIcon>
        ) : null
      }
      rightSectionWidth={query.length > 0 ? (isMobile ? 44 : 32) : 12}
    />
  );

  if (mode === 'icon') {
    return (
      <>
        <Tooltip label="Tìm kiếm">
          <ActionIcon
            variant="default"
            size={40}
            onClick={openDrawer}
            aria-label="Tìm kiếm bạn bè"
          >
            <Search size={18} />
          </ActionIcon>
        </Tooltip>

        <Drawer
          opened={drawerOpened}
          onClose={closeDrawer}
          position="top"
          size="auto"
          title="Tìm kiếm"
          padding="md"
        >
          <Box pb="xs">
            {renderInput(true)}
          </Box>
          {query.trim().length > 0 && (
            <Box mt="xs">
              <SearchResultsPanel
                query={query}
                trimmedDebounced={trimmed}
                canQuery={canQuery}
                isFetching={isFetching}
                results={results}
                pendingUserId={
                  sendRequestMutation.isPending ? (sendRequestMutation.variables ?? null) : null
                }
                onSelectUser={handleSelectUser}
                onSendFriendRequest={(userId) => sendRequestMutation.mutate(userId)}
                onOpenSearchPage={handleOpenSearchPage}
                maxHeight="55dvh"
              />
            </Box>
          )}
        </Drawer>
      </>
    );
  }

  return (
    <Box
      ref={containerRef}
      pos="relative"
      w={{ sm: 190, md: 260, lg: 320 }}
      style={{ minWidth: 0 }}
    >
      <Popover
        opened={popoverOpened && query.trim().length > 0}
        position="bottom-start"
        width="auto"
        shadow="md"
      >
        <Popover.Target>{renderInput(false)}</Popover.Target>

        <Popover.Dropdown p="xs" w={360}>
          <SearchResultsPanel
            query={query}
            trimmedDebounced={trimmed}
            canQuery={canQuery}
            isFetching={isFetching}
            results={results}
            pendingUserId={
              sendRequestMutation.isPending ? (sendRequestMutation.variables ?? null) : null
            }
            onSelectUser={handleSelectUser}
            onSendFriendRequest={(userId) => sendRequestMutation.mutate(userId)}
            onOpenSearchPage={handleOpenSearchPage}
          />
        </Popover.Dropdown>
      </Popover>
    </Box>
  );
}
