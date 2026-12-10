import { useMemo, useState } from 'react';
import {
  Accordion,
  ActionIcon,
  Box,
  Button,
  Group,
  Image,
  SimpleGrid,
  Stack,
  Text,
} from '@mantine/core';
import { Check, FileText, Palette, User, Users, X } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { UserAvatar } from '@/components/ui/UserAvatar';
import classes from '@/features/chat/components/Chat.module.css';
import { GroupManagementContent } from '@/features/chat/components/GroupManagementContent';
import { useMessages, useUpdateConversationTheme } from '@/features/chat/hooks/useChat';
import { formatConversationStatus } from '@/features/chat/utils/chatHelpers';
import { ImageLightboxModal } from '@/features/profile/components/ImageLightboxModal';
import { CHAT_THEME_COLORS, DEFAULT_CHAT_THEME, useChatStore } from '@/stores/useChatStore';
import type { ConversationItem } from '@/types/chat';

interface ChatInfoPanelProps {
  conversation: ConversationItem;
  currentUserId: string;
  isOverlay?: boolean;
  onCloseOverlay?: () => void;
  onLeftGroup?: () => void;
}

export function ChatInfoPanel({
  conversation,
  currentUserId,
  isOverlay = false,
  onCloseOverlay,
  onLeftGroup,
}: ChatInfoPanelProps) {
  const navigate = useNavigate();
  const [lightboxIndex, setLightboxIndex] = useState<number | null>(null);

  const localTheme = useChatStore((state) => state.themeColors[conversation.id]);
  const setThemeColor = useChatStore((state) => state.setThemeColor);
  const updateThemeMutation = useUpdateConversationTheme();
  const activeTheme = conversation.themeColor ?? localTheme ?? DEFAULT_CHAT_THEME;
  const onlineUserIds = useChatStore((state) => state.onlineUserIds);
  const lastSeenByUserId = useChatStore((state) => state.lastSeenByUserId);

  const { data: messagesData } = useMessages(conversation.id);
  const loadedMessages = useMemo(
    () => messagesData?.pages.flatMap((page) => page.items) ?? [],
    [messagesData],
  );

  const sharedImages = useMemo(
    () =>
      loadedMessages
        .filter((m) => !m.isDeleted && m.messageType === 'Image' && m.mediaUrl)
        .map((m) => ({ url: m.mediaUrl!, title: m.sender.fullName })),
    [loadedMessages],
  );

  const sharedFiles = useMemo(
    () =>
      loadedMessages.filter((m) => !m.isDeleted && m.messageType === 'File' && m.mediaUrl),
    [loadedMessages],
  );

  const counterpart =
    conversation.type === 'Direct'
      ? conversation.participants.find((p) => p.userId !== currentUserId)
      : null;

  const isOnline =
    counterpart && !conversation.isBlocked
      ? onlineUserIds.has(counterpart.userId) || conversation.isOnline
      : false;
  const lastSeen =
    counterpart && !conversation.isBlocked
      ? (lastSeenByUserId[counterpart.userId] ?? counterpart.lastSeen ?? conversation.lastSeen)
      : null;
  const status = formatConversationStatus(conversation, isOnline, lastSeen);

  return (
    <>
      <Box
        p="md"
        className={`${classes.paneInfo} ${isOverlay ? classes.paneInfoOverlay : ''}`}
      >
        {isOverlay && onCloseOverlay && (
          <Group justify="flex-end" mb="xs">
            <ActionIcon variant="subtle" color="gray" onClick={onCloseOverlay} aria-label="Đóng">
              <X size={16} />
            </ActionIcon>
          </Group>
        )}

        <Stack align="center" gap={6} mb="md">
          <UserAvatar
            src={conversation.displayAvatar}
            name={conversation.displayName}
            size={68}
            showStatus={conversation.type === 'Direct' && !conversation.isBlocked}
            isOnline={status.isOnline}
          />
          <Text fw={700} size="md" ta="center">
            {conversation.displayName}
          </Text>
          <Text size="xs" c={status.isOnline ? 'green' : 'dimmed'}>
            {status.text}
          </Text>

          {counterpart && (
            <Button
              size="xs"
              variant="light"
              mt={4}
              leftSection={<User size={14} />}
              onClick={() => navigate(`/profile/${counterpart.userId}`)}
            >
              Xem trang cá nhân
            </Button>
          )}
        </Stack>

        <Accordion
          multiple
          defaultValue={['customize', 'media', 'members']}
          variant="separated"
        >
          <Accordion.Item value="customize">
            <Accordion.Control icon={<Palette size={15} />}>
              <Text size="sm" fw={600}>
                Đổi màu đoạn chat
              </Text>
            </Accordion.Control>
            <Accordion.Panel>
              <Group gap="sm">
                {CHAT_THEME_COLORS.map((swatch) => {
                  const selected = activeTheme === swatch.hex;
                  return (
                    <button
                      key={swatch.hex}
                      type="button"
                      title={swatch.name}
                      aria-label={`Chọn màu ${swatch.name}`}
                      className={`${classes.themeSwatch} ${
                        selected ? classes.themeSwatchSelected : ''
                      }`}
                      style={{ backgroundColor: swatch.hex }}
                      onClick={() => {
                        setThemeColor(conversation.id, swatch.hex);
                        updateThemeMutation.mutate({
                          conversationId: conversation.id,
                          themeColor: swatch.hex,
                        });
                      }}
                    >
                      {selected && <Check size={14} />}
                    </button>
                  );
                })}
              </Group>
            </Accordion.Panel>
          </Accordion.Item>

          <Accordion.Item value="media">
            <Accordion.Control icon={<FileText size={15} />}>
              <Text size="sm" fw={600}>
                Ảnh & Tệp đã gửi
              </Text>
            </Accordion.Control>
            <Accordion.Panel>
              {sharedImages.length === 0 && sharedFiles.length === 0 ? (
                <Text size="xs" c="dimmed">
                  Chưa có ảnh hoặc tệp nào trong cuộc trò chuyện
                </Text>
              ) : (
                <Stack gap="sm">
                  {sharedImages.length > 0 && (
                    <SimpleGrid cols={3} spacing={6}>
                      {sharedImages.slice(0, 9).map((img, idx) => (
                        <Box
                          key={`${img.url}-${idx}`}
                          style={{ cursor: 'pointer', aspectRatio: '1 / 1', overflow: 'hidden' }}
                          onClick={() => setLightboxIndex(idx)}
                        >
                          <Image
                            src={img.url}
                            alt={img.title ? `Ảnh đính kèm từ ${img.title}` : 'Ảnh đã gửi'}
                            radius="sm"
                            h="100%"
                            w="100%"
                            fit="cover"
                          />
                        </Box>
                      ))}
                    </SimpleGrid>
                  )}

                  {sharedFiles.length > 0 && (
                    <Stack gap={6}>
                      {sharedFiles.slice(0, 6).map((fileMsg) => (
                        <a
                          key={fileMsg.id}
                          href={fileMsg.mediaUrl!}
                          target="_blank"
                          rel="noopener noreferrer"
                          download={fileMsg.content || undefined}
                          className={classes.msgFileCard}
                          style={{ minWidth: 0, maxWidth: '100%' }}
                        >
                          <FileText size={15} />
                          <Text size="xs" fw={500} truncate flex={1}>
                            {fileMsg.content || 'Tệp đính kèm'}
                          </Text>
                        </a>
                      ))}
                    </Stack>
                  )}
                </Stack>
              )}
            </Accordion.Panel>
          </Accordion.Item>

          {conversation.type === 'Group' && (
            <Accordion.Item value="members">
              <Accordion.Control icon={<Users size={15} />}>
                <Text size="sm" fw={600}>
                  Thành viên nhóm ({conversation.participants.length})
                </Text>
              </Accordion.Control>
              <Accordion.Panel>
                <GroupManagementContent
                  conversation={conversation}
                  currentUserId={currentUserId}
                  onLeftGroup={onLeftGroup}
                />
              </Accordion.Panel>
            </Accordion.Item>
          )}
        </Accordion>
      </Box>

      <ImageLightboxModal
        opened={lightboxIndex !== null}
        onClose={() => setLightboxIndex(null)}
        images={sharedImages}
        initialIndex={lightboxIndex ?? 0}
        title="Ảnh trong cuộc trò chuyện"
      />
    </>
  );
}
