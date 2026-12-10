import { useState } from 'react';
import { Button, Card, Group, Skeleton, Stack, Tabs, Text } from '@mantine/core';
import { useDisclosure } from '@mantine/hooks';
import { FileText, UserX, Users } from 'lucide-react';
import { useNavigate, useParams } from 'react-router-dom';
import { EmptyState } from '@/components/ui/EmptyState';
import { CreatePostBox } from '@/features/feed/components/CreatePostBox';
import { PostFeedList } from '@/features/feed/components/PostFeedList';
import { useUserPosts } from '@/features/feed/hooks/usePosts';
import { EditProfileModal } from '@/features/profile/components/EditProfileModal';
import { ImageLightboxModal } from '@/features/profile/components/ImageLightboxModal';
import classes from '@/features/profile/components/Profile.module.css';
import { ProfileFriendsGrid } from '@/features/profile/components/ProfileFriendsGrid';
import { ProfileHeader } from '@/features/profile/components/ProfileHeader';
import { useUserProfile } from '@/features/profile/hooks/useProfile';
import { useAuthStore } from '@/stores/useAuthStore';

export function ProfilePage() {
  const { userId } = useParams<{ userId: string }>();
  const currentUser = useAuthStore((state) => state.user);
  const resolvedUserId = userId ?? currentUser?.id;
  const navigate = useNavigate();

  const { data: profile, isLoading, isError } = useUserProfile(resolvedUserId);
  const [editOpened, { open: openEdit, close: closeEdit }] = useDisclosure(false);
  const [lightbox, setLightbox] = useState<{ url: string; title: string } | null>(null);
  const [activeTab, setActiveTab] = useState<string | null>('posts');
  const userPostsQuery = useUserPosts(
    profile?.id ?? '',
    Boolean(profile?.id) && profile?.relationshipStatus !== 'BlockedByMe' && activeTab === 'posts'
  );

  if (isLoading) {
    return (
      <Stack gap="md">
        <Card p={0}>
          <Skeleton h={{ base: 160, sm: 210, md: 260 }} />
          <Stack p="lg" gap="sm">
            <Skeleton height={24} width={220} />
            <Skeleton height={14} width={160} />
          </Stack>
        </Card>
      </Stack>
    );
  }

  if (isError || !profile) {
    return (
      <EmptyState
        icon={<UserX size={26} />}
        title="Trang này không khả dụng"
        description="Liên kết có thể bị hỏng hoặc người dùng đã xóa/hạn chế quyền truy cập trang cá nhân."
        action={
          <Button variant="light" onClick={() => navigate('/')}>
            Quay về Trang chủ
          </Button>
        }
      />
    );
  }

  return (
    <Stack gap="md">
      <ProfileHeader
        profile={profile}
        onOpenEditModal={openEdit}
        onPreviewImage={(url, title) => setLightbox({ url, title })}
      />

      {profile.relationshipStatus !== 'BlockedByMe' && (
        <Tabs value={activeTab} onChange={setActiveTab} variant="outline" keepMounted={false}>
          <Card p="xs" mb="sm">
            <Tabs.List className={classes.tabsListScrollable}>
              <Tabs.Tab value="posts" leftSection={<FileText size={16} />}>
                Bài viết
              </Tabs.Tab>
              <Tabs.Tab value="friends" leftSection={<Users size={16} />}>
                <Group gap={6}>
                  <span>Bạn bè</span>
                  <Text span size="xs" c="dimmed">
                    ({profile.friendsCount})
                  </Text>
                </Group>
              </Tabs.Tab>
            </Tabs.List>
          </Card>

          <Tabs.Panel value="posts">
            <Stack gap="md">
              {profile.relationshipStatus === 'Self' && <CreatePostBox />}
              <PostFeedList
                query={userPostsQuery}
                emptyState={
                  <EmptyState
                    icon={<FileText size={24} />}
                    title="Chưa có bài viết nào"
                    description={
                      profile.relationshipStatus === 'Self'
                        ? 'Hãy chia sẻ khoảnh khắc đầu tiên lên trang cá nhân của bạn!'
                        : 'Người dùng này chưa có bài viết nào hiển thị với bạn.'
                    }
                  />
                }
              />
            </Stack>
          </Tabs.Panel>

          <Tabs.Panel value="friends">
            <ProfileFriendsGrid
              userId={profile.id}
              enabled={activeTab === 'friends'}
            />
          </Tabs.Panel>
        </Tabs>
      )}

      {profile.relationshipStatus === 'Self' && (
        <EditProfileModal opened={editOpened} onClose={closeEdit} profile={profile} />
      )}

      <ImageLightboxModal
        opened={Boolean(lightbox)}
        onClose={() => setLightbox(null)}
        imageUrl={lightbox?.url}
        title={lightbox?.title}
      />
    </Stack>
  );
}
