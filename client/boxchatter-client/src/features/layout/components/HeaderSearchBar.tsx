import { useState } from 'react';
import {
  ActionIcon,
  Badge,
  Box,
  Divider,
  Group,
  Loader,
  Mark,
  Popover,
  ScrollArea,
  Stack,
  Text,
  TextInput,
  UnstyledButton,
} from '@mantine/core';
import { useClickOutside, useDebouncedValue } from '@mantine/hooks';
import { Search, UserPlus, X } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { UserAvatar } from '@/components/ui/UserAvatar';
import { useSendFriendRequest } from '@/features/friends/hooks/useFriends';
import { useUserSearch } from '@/features/profile/hooks/useProfile';
import classes from '@/features/layout/components/MainLayout.module.css';

function HighlightMatch({ text, query }: { text: string; query: string }) {
  const trimmed = query.trim();
  if (trimmed.length < 2) {
    return <>{text}</>;
  }

  const escaped = trimmed.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
  const regex = new RegExp(`(${escaped})`, 'ig');
  const parts = text.split(regex);

  return (
    <>
      {parts.map((part, idx) =>
        part.toLowerCase() === trimmed.toLowerCase() ? (
          <Mark key={`${part}-${idx}`}>{part}</Mark>
        ) : (
          <span key={`${part}-${idx}`}>{part}</span>
        ),
      )}
    </>
  );
}

export function HeaderSearchBar() {
  const [query, setQuery] = useState('');
  const [opened, setOpened] = useState(false);
  const [debouncedQuery] = useDebouncedValue(query, 300);
  const navigate = useNavigate();

  const containerRef = useClickOutside(() => setOpened(false));
  const { data: results = [], isFetching } = useUserSearch(debouncedQuery, 10);
  const sendRequestMutation = useSendFriendRequest();

  const trimmed = debouncedQuery.trim();
  const canQuery = trimmed.length >= 2;

  const handleOpenSearchPage = () => {
    if (!query.trim()) {
      return;
    }
    setOpened(false);
    navigate(`/search?q=${encodeURIComponent(query.trim())}`);
  };

  return (
    <Box
      ref={containerRef}
      pos="relative"
      flex={{ base: 1, sm: 'initial' }}
      miw={110}
      w={{ base: '100%', sm: 260, md: 300 }}
      maw={{ base: 220, sm: 260, md: 300 }}
    >
      <Popover
        opened={opened && query.trim().length > 0}
        position="bottom-start"
        width="auto"
        shadow="md"
      >
        <Popover.Target>
          <TextInput
            id="header-global-search"
            name="headerSearch"
            placeholder="Tìm kiếm bạn bè..."
            size="sm"
            value={query}
            onFocus={() => setOpened(true)}
            onChange={(event) => {
              setQuery(event.currentTarget.value);
              setOpened(true);
            }}
            onKeyDown={(event) => {
              if (event.key === 'Enter') {
                event.preventDefault();
                handleOpenSearchPage();
              }
            }}
            leftSection={<Search size={15} />}
            rightSection={
              <Group gap={2} wrap="nowrap" pr={4}>
                {query.length > 0 && (
                  <ActionIcon
                    variant="subtle"
                    color="gray"
                    size="sm"
                    onClick={() => {
                      setQuery('');
                      setOpened(false);
                    }}
                    aria-label="Xóa từ khóa"
                  >
                    <X size={14} />
                  </ActionIcon>
                )}
              </Group>
            }
            rightSectionWidth={query.length > 0 ? 32 : 12}
          />
        </Popover.Target>

        <Popover.Dropdown p="xs" w={{ base: 'calc(100vw - 24px)', sm: 360 }}>
          <Stack gap="xs">
            <Group justify="space-between" px={4}>
              <Text size="xs" fw={600} c="dimmed">
                Gợi ý người dùng
              </Text>
              {canQuery && !isFetching && (
                <Text size="xs" c="dimmed">
                  {results.length} / 10 tối đa
                </Text>
              )}
            </Group>

            {!canQuery ? (
              <Text size="xs" c="dimmed" ta="center" py="sm">
                Nhập ít nhất 2 ký tự để tìm kiếm
              </Text>
            ) : isFetching ? (
              <Group justify="center" py="md">
                <Loader size="xs" />
                <Text size="xs" c="dimmed">
                  Đang tìm kiếm...
                </Text>
              </Group>
            ) : results.length === 0 ? (
              <Text size="xs" c="dimmed" ta="center" py="md">
                Không tìm thấy người dùng phù hợp
              </Text>
            ) : (
              <ScrollArea.Autosize mah={340}>
                <Stack gap={4}>
                  {results.map((item) => (
                    <Group
                      key={item.id}
                      justify="space-between"
                      wrap="nowrap"
                      className={classes.searchResultRow}
                      onClick={() => {
                        setOpened(false);
                        navigate(`/profile/${item.id}`);
                      }}
                    >
                      <Group gap="sm" wrap="nowrap" style={{ minWidth: 0 }}>
                        <UserAvatar
                          src={item.avatarUrl}
                          name={item.fullName}
                          size={36}
                          showStatus
                          isOnline={item.isOnline}
                        />
                        <Box style={{ minWidth: 0 }}>
                          <Text size="sm" fw={600} truncate>
                            <HighlightMatch text={item.fullName} query={trimmed} />
                          </Text>
                          <Text size="xs" c="dimmed" truncate>
                            @<HighlightMatch text={item.username} query={trimmed} />
                            {item.mutualFriendsCount > 0 ? ` · ${item.mutualFriendsCount} bạn chung` : ''}
                          </Text>
                        </Box>
                      </Group>

                      {item.relationshipStatus === 'Friends' ? (
                        <Badge size="xs" variant="light" color="green">
                          Bạn bè
                        </Badge>
                      ) : item.relationshipStatus === 'PendingSent' ? (
                        <Badge size="xs" variant="light" color="gray">
                          Đã gửi
                        </Badge>
                      ) : item.relationshipStatus === 'PendingReceived' ? (
                        <Badge size="xs" variant="light" color="blue">
                          Chờ duyệt
                        </Badge>
                      ) : item.relationshipStatus === 'None' ? (
                        <ActionIcon
                          variant="light"
                          color="blue"
                          size="sm"
                          title="Thêm bạn bè"
                          loading={sendRequestMutation.isPending && sendRequestMutation.variables === item.id}
                          onClick={(event) => {
                            event.stopPropagation();
                            sendRequestMutation.mutate(item.id);
                          }}
                        >
                          <UserPlus size={14} />
                        </ActionIcon>
                      ) : null}
                    </Group>
                  ))}
                </Stack>
              </ScrollArea.Autosize>
            )}

            {canQuery && (
              <>
                <Divider />
                <UnstyledButton
                  onClick={handleOpenSearchPage}
                  ta="center"
                  py={4}
                  style={{ borderRadius: 'var(--mantine-radius-sm)' }}
                >
                  <Text size="xs" fw={600} c="blue">
                    Xem tất cả kết quả cho &ldquo;{query.trim()}&rdquo;
                  </Text>
                </UnstyledButton>
              </>
            )}
          </Stack>
        </Popover.Dropdown>
      </Popover>
    </Box>
  );
}
