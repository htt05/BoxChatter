import {
  ActionIcon,
  Badge,
  Box,
  Divider,
  Group,
  Loader,
  Mark,
  ScrollArea,
  Stack,
  Text,
  UnstyledButton,
} from '@mantine/core';
import { UserPlus } from 'lucide-react';
import { UserAvatar } from '@/components/ui/UserAvatar';
import classes from '@/features/layout/components/MainLayout.module.css';
import { useIsMobile } from '@/hooks/useResponsive';
import type { UserSearchItem } from '@/types/user';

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

interface SearchResultsPanelProps {
  query: string;
  trimmedDebounced: string;
  canQuery: boolean;
  isFetching: boolean;
  results: UserSearchItem[];
  pendingUserId?: string | null;
  onSelectUser: (userId: string) => void;
  onSendFriendRequest: (userId: string) => void;
  onOpenSearchPage: () => void;
  maxHeight?: number | string;
}

export function SearchResultsPanel({
  query,
  trimmedDebounced,
  canQuery,
  isFetching,
  results,
  pendingUserId,
  onSelectUser,
  onSendFriendRequest,
  onOpenSearchPage,
  maxHeight = 340,
}: SearchResultsPanelProps) {
  const isMobile = useIsMobile();

  return (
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
        <ScrollArea.Autosize mah={maxHeight}>
          <Stack gap={4}>
            {results.map((item) => (
              <Group
                key={item.id}
                justify="space-between"
                wrap="nowrap"
                className={classes.searchResultRow}
                onClick={() => onSelectUser(item.id)}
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
                      <HighlightMatch text={item.fullName} query={trimmedDebounced} />
                    </Text>
                    <Text size="xs" c="dimmed" truncate>
                      @<HighlightMatch text={item.username} query={trimmedDebounced} />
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
                    size={isMobile ? 40 : 'md'}
                    title="Thêm bạn bè"
                    aria-label={`Thêm bạn bè ${item.fullName}`}
                    loading={pendingUserId === item.id}
                    onClick={(event) => {
                      event.stopPropagation();
                      onSendFriendRequest(item.id);
                    }}
                  >
                    <UserPlus size={15} />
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
            onClick={onOpenSearchPage}
            ta="center"
            py={6}
            style={{ borderRadius: 'var(--mantine-radius-sm)' }}
          >
            <Text size="xs" fw={600} c="blue">
              Xem tất cả kết quả cho &ldquo;{query.trim()}&rdquo;
            </Text>
          </UnstyledButton>
        </>
      )}
    </Stack>
  );
}
