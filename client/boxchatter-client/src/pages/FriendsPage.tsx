import { Badge, Card, Group, Stack, Tabs, Title } from '@mantine/core';
import { Ban, Sparkles, UserPlus, Users } from 'lucide-react';
import { useSearchParams } from 'react-router-dom';
import { BlockedUserList } from '@/features/friends/components/BlockedUserList';
import { FriendList } from '@/features/friends/components/FriendList';
import { FriendRequestList } from '@/features/friends/components/FriendRequestList';
import { FriendSuggestionList } from '@/features/friends/components/FriendSuggestionList';
import { useFriendRequests, useFriends } from '@/features/friends/hooks/useFriends';
import classes from '@/features/profile/components/Profile.module.css';

type FriendsTabKey = 'requests' | 'suggestions' | 'all' | 'blocked';

const VALID_TABS: FriendsTabKey[] = ['requests', 'suggestions', 'all', 'blocked'];

export function FriendsPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const rawTab = searchParams.get('tab') as FriendsTabKey | null;
  const activeTab: FriendsTabKey = rawTab && VALID_TABS.includes(rawTab) ? rawTab : 'all';

  const { data: receivedRequests = [] } = useFriendRequests('received');
  const { data: allFriends = [] } = useFriends();

  const handleTabChange = (value: string | null) => {
    const nextTab = (value as FriendsTabKey | null) ?? 'all';
    setSearchParams({ tab: nextTab }, { replace: true });
  };

  return (
    <Stack gap="md">
      <Card p={{ base: 'sm', sm: 'lg' }}>
        <Stack gap="md">
          <Title order={3}>Bạn bè</Title>

          <Tabs value={activeTab} onChange={handleTabChange}>
            <Tabs.List mb="md" className={classes.tabsListScrollable}>
              <Tabs.Tab value="all" leftSection={<Users size={16} />}>
                <Group gap={6}>
                  <span>Tất cả bạn bè</span>
                  {allFriends.length > 0 && (
                    <Badge size="xs" variant="light">
                      {allFriends.length}
                    </Badge>
                  )}
                </Group>
              </Tabs.Tab>

              <Tabs.Tab value="requests" leftSection={<UserPlus size={16} />}>
                <Group gap={6}>
                  <span>Lời mời kết bạn</span>
                  {receivedRequests.length > 0 && (
                    <Badge size="xs" color="red" variant="filled">
                      {receivedRequests.length}
                    </Badge>
                  )}
                </Group>
              </Tabs.Tab>

              <Tabs.Tab value="suggestions" leftSection={<Sparkles size={16} />}>
                Gợi ý kết bạn
              </Tabs.Tab>

              <Tabs.Tab value="blocked" leftSection={<Ban size={16} />}>
                Danh sách chặn
              </Tabs.Tab>
            </Tabs.List>

            <Tabs.Panel value="all">
              <FriendList />
            </Tabs.Panel>

            <Tabs.Panel value="requests">
              <FriendRequestList />
            </Tabs.Panel>

            <Tabs.Panel value="suggestions">
              <FriendSuggestionList />
            </Tabs.Panel>

            <Tabs.Panel value="blocked">
              <BlockedUserList />
            </Tabs.Panel>
          </Tabs>
        </Stack>
      </Card>
    </Stack>
  );
}
