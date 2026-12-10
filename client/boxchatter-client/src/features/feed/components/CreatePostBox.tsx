import { Button, Card, Divider, Group } from '@mantine/core';
import { useDisclosure } from '@mantine/hooks';
import { Image as ImageIcon } from 'lucide-react';
import { UserAvatar } from '@/components/ui/UserAvatar';
import { useAuthStore } from '@/stores/useAuthStore';
import { CreatePostModal } from './CreatePostModal';
import classes from './PostCard.module.css';

export function CreatePostBox() {
  const user = useAuthStore((state) => state.user);
  const [opened, { open, close }] = useDisclosure(false);

  if (!user) {
    return null;
  }

  return (
    <>
      <Card p={{ base: 'sm', sm: 'md' }}>
        <Group gap="sm" wrap="nowrap">
          <UserAvatar src={user.avatarUrl} name={user.fullName} size={40} />
          <button type="button" className={classes.composerTrigger} onClick={open}>
            {user.fullName} ơi, bạn đang nghĩ gì thế?
          </button>
        </Group>

        <Divider my="sm" />

        <Group justify="flex-end">
          <Button
            variant="subtle"
            size="xs"
            leftSection={<ImageIcon size={16} />}
            onClick={open}
          >
            Ảnh / Khoảnh khắc
          </Button>
        </Group>
      </Card>

      <CreatePostModal opened={opened} onClose={close} />
    </>
  );
}
