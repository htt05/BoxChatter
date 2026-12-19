import { ActionIcon, Box, Group, Text, Tooltip } from '@mantine/core';
import { ArrowLeft, Info, Minus, Phone, Users, X } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { UserAvatar } from '@/components/ui/UserAvatar';
import { requestStartVoiceCall } from '@/features/call/utils/callSignalBus';
import classes from '@/features/chat/components/Chat.module.css';
import { formatConversationStatus } from '@/features/chat/utils/chatHelpers';
import { useIsMobile } from '@/hooks/useResponsive';
import { useCallStore } from '@/stores/useCallStore';
import { useChatStore } from '@/stores/useChatStore';
import type { ConversationItem } from '@/types/chat';

interface ChatHeaderProps {
  conversation: ConversationItem;
  currentUserId: string;
  variant: 'page' | 'popup';
  infoPanelOpen?: boolean;
  onToggleInfoPanel?: () => void;
  onOpenGroupDrawer?: () => void;
  onMinimize?: () => void;
  onClose?: () => void;
  onMobileBack?: () => void;
}

export function ChatHeader({
  conversation,
  currentUserId,
  variant,
  infoPanelOpen = false,
  onToggleInfoPanel,
  onOpenGroupDrawer,
  onMinimize,
  onClose,
  onMobileBack,
}: ChatHeaderProps) {
  const navigate = useNavigate();
  const isMobile = useIsMobile();
  const onlineUserIds = useChatStore((state) => state.onlineUserIds);
  const lastSeenByUserId = useChatStore((state) => state.lastSeenByUserId);
  const isInCall = useCallStore((state) => state.phase !== 'idle');

  const counterpart =
    conversation.type === 'Direct'
      ? conversation.participants.find((p) => p.userId !== currentUserId)
      : null;

  const isDirectHumanChat =
    conversation.type === 'Direct' &&
    Boolean(counterpart) &&
    !conversation.isBot &&
    !counterpart?.isBot;
  const canCall = Boolean(conversation.canVoiceCall) && !isInCall;
  const callTooltip = isInCall
    ? 'Bạn đang trong một cuộc gọi khác'
    : !conversation.canVoiceCall
      ? 'Chỉ có thể gọi thoại cho bạn bè khi không bị chặn'
      : 'Gọi thoại';

  const isOnline =
    counterpart && !conversation.isBlocked
      ? onlineUserIds.has(counterpart.userId) || conversation.isOnline
      : false;
  const lastSeen =
    counterpart && !conversation.isBlocked
      ? (lastSeenByUserId[counterpart.userId] ?? counterpart.lastSeen ?? conversation.lastSeen)
      : null;

  const status = formatConversationStatus(conversation, isOnline, lastSeen);

  const handleOpenProfile = () => {
    if (counterpart) {
      navigate(`/profile/${counterpart.userId}`);
    }
  };

  return (
    <Group className={classes.chatHeader} justify="space-between" wrap="nowrap">
      <Group gap="xs" wrap="nowrap" style={{ minWidth: 0 }}>
        {variant === 'page' && onMobileBack && (
          <ActionIcon
            variant="subtle"
            size={40}
            hiddenFrom="sm"
            onClick={onMobileBack}
            aria-label="Quay lại danh sách"
          >
            <ArrowLeft size={20} />
          </ActionIcon>
        )}

        <UserAvatar
          src={conversation.displayAvatar}
          name={conversation.displayName}
          size={variant === 'popup' ? 32 : 38}
          showStatus={conversation.type === 'Direct' && !conversation.isBlocked}
          isOnline={status.isOnline}
          onClick={counterpart ? handleOpenProfile : undefined}
        />

        <Box style={{ minWidth: 0 }}>
          <Text
            size={variant === 'popup' ? 'sm' : 'md'}
            fw={600}
            truncate
            style={counterpart ? { cursor: 'pointer' } : undefined}
            onClick={counterpart ? handleOpenProfile : undefined}
          >
            {conversation.displayName}
          </Text>
          <Text size="xs" c={status.isOnline ? 'green' : 'dimmed'} truncate>
            {status.text}
          </Text>
        </Box>
      </Group>

      <Group gap={4} wrap="nowrap">
        {isDirectHumanChat && (
          <Tooltip label={callTooltip}>
            <Box component="span" style={{ display: 'inline-flex' }}>
              <ActionIcon
                variant="subtle"
                color="green"
                size={variant === 'popup' ? 'md' : isMobile ? 40 : 'lg'}
                disabled={!canCall}
                onClick={() => {
                  void requestStartVoiceCall(conversation.id);
                }}
                aria-label="Gọi thoại"
              >
                <Phone size={variant === 'popup' ? 16 : 18} />
              </ActionIcon>
            </Box>
          </Tooltip>
        )}

        {variant === 'popup' && conversation.type === 'Group' && onOpenGroupDrawer && (
          <Tooltip label="Thông tin nhóm">
            <ActionIcon variant="subtle" onClick={onOpenGroupDrawer} aria-label="Thông tin nhóm">
              <Users size={16} />
            </ActionIcon>
          </Tooltip>
        )}

        {variant === 'page' && onToggleInfoPanel && (
          <Tooltip label="Thông tin đoạn chat">
            <ActionIcon
              variant={infoPanelOpen ? 'light' : 'subtle'}
              size={isMobile ? 40 : 'lg'}
              onClick={onToggleInfoPanel}
              aria-label="Thông tin đoạn chat"
            >
              <Info size={18} />
            </ActionIcon>
          </Tooltip>
        )}

        {variant === 'popup' && onMinimize && (
          <Tooltip label="Thu nhỏ">
            <ActionIcon variant="subtle" color="gray" onClick={onMinimize} aria-label="Thu nhỏ">
              <Minus size={16} />
            </ActionIcon>
          </Tooltip>
        )}

        {variant === 'popup' && onClose && (
          <Tooltip label="Đóng">
            <ActionIcon variant="subtle" color="gray" onClick={onClose} aria-label="Đóng">
              <X size={16} />
            </ActionIcon>
          </Tooltip>
        )}
      </Group>
    </Group>
  );
}
