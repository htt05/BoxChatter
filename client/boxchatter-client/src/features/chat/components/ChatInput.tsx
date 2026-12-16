import { useEffect, useRef, useState, type ChangeEvent, type KeyboardEvent } from 'react';
import { ActionIcon, Box, Group, Image, Paper, Text, Textarea, Tooltip } from '@mantine/core';
import { notifications } from '@mantine/notifications';
import { FileText, Lock, Paperclip, SendHorizontal, ShieldAlert, X } from 'lucide-react';
import { mediaApi } from '@/api/mediaApi';
import { EmojiPickerButton } from '@/components/ui/EmojiPickerButton';
import classes from '@/features/chat/components/Chat.module.css';
import { invokeSendTyping } from '@/hooks/useSignalR';
import { useIsMobile } from '@/hooks/useResponsive';
import type { SendMessageRequest } from '@/types/chat';
import type { MediaUploadResponse } from '@/types/media';
import { insertTextAtCursor } from '@/utils/cursorText';
import { extractApiErrorMessage } from '@/utils/errorMessage';

const MAX_UPLOAD_BYTES = 10 * 1024 * 1024;
const ACCEPTED_CHAT_FILES = '.jpg,.jpeg,.png,.webp,.gif,.pdf,.txt,.doc,.docx,.xls,.xlsx,.zip';

interface PendingAttachment {
  fileName: string;
  uploaded: MediaUploadResponse;
}

interface ChatInputProps {
  conversationId: string;
  disabled?: boolean;
  blockedMessage?: string;
  isAiConversation?: boolean;
  isAiStreaming?: boolean;
  isSending?: boolean;
  onSend: (payload: SendMessageRequest) => Promise<void>;
}

export function ChatInput({
  conversationId,
  disabled = false,
  blockedMessage,
  isAiConversation = false,
  isAiStreaming = false,
  isSending = false,
  onSend,
}: ChatInputProps) {
  const isMobile = useIsMobile();
  const [text, setText] = useState('');
  const [isUploading, setIsUploading] = useState(false);
  const [attachment, setAttachment] = useState<PendingAttachment | null>(null);

  const fileInputRef = useRef<HTMLInputElement | null>(null);
  const textareaRef = useRef<HTMLTextAreaElement | null>(null);
  const selectionRef = useRef<{ start: number; end: number }>({ start: 0, end: 0 });
  const typingTimeoutRef = useRef<number | null>(null);
  const isTypingRef = useRef(false);
  const isSubmittingRef = useRef(false);

  const syncSelection = () => {
    const el = textareaRef.current;
    if (el) {
      selectionRef.current = {
        start: el.selectionStart ?? text.length,
        end: el.selectionEnd ?? text.length,
      };
    }
  };

  const handleSelectEmoji = (emoji: string) => {
    const el = textareaRef.current;
    const start = el?.selectionStart ?? selectionRef.current.start ?? text.length;
    const end = el?.selectionEnd ?? selectionRef.current.end ?? start;
    const { nextValue, nextCursor } = insertTextAtCursor(text, emoji, start, end);
    handleTextChange(nextValue);
    selectionRef.current = { start: nextCursor, end: nextCursor };

    window.requestAnimationFrame(() => {
      if (textareaRef.current) {
        textareaRef.current.focus();
        textareaRef.current.setSelectionRange(nextCursor, nextCursor);
      }
    });
  };

  const stopTyping = () => {
    if (typingTimeoutRef.current !== null) {
      window.clearTimeout(typingTimeoutRef.current);
      typingTimeoutRef.current = null;
    }
    if (isTypingRef.current) {
      isTypingRef.current = false;
      void invokeSendTyping(conversationId, false);
    }
  };

  useEffect(() => {
    return () => {
      if (typingTimeoutRef.current !== null) {
        window.clearTimeout(typingTimeoutRef.current);
      }
      if (isTypingRef.current) {
        isTypingRef.current = false;
        void invokeSendTyping(conversationId, false);
      }
    };
  }, [conversationId]);

  const handleTextChange = (value: string) => {
    setText(value);

    if (value.trim().length === 0) {
      stopTyping();
      return;
    }

    if (!isTypingRef.current) {
      isTypingRef.current = true;
      void invokeSendTyping(conversationId, true);
    }

    if (typingTimeoutRef.current !== null) {
      window.clearTimeout(typingTimeoutRef.current);
    }

    typingTimeoutRef.current = window.setTimeout(() => {
      isTypingRef.current = false;
      typingTimeoutRef.current = null;
      void invokeSendTyping(conversationId, false);
    }, 2500);
  };

  const handleFileSelected = async (event: ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0];
    event.target.value = '';
    if (!file) {
      return;
    }

    if (file.size > MAX_UPLOAD_BYTES) {
      notifications.show({
        title: 'Tệp quá lớn',
        message: 'Dung lượng tệp tối đa là 10 MB.',
        color: 'red',
      });
      return;
    }

    setIsUploading(true);
    try {
      const uploaded = await mediaApi.upload(file, 'chat');
      setAttachment({ fileName: file.name, uploaded });
    } catch (error) {
      notifications.show({
        title: 'Tải tệp thất bại',
        message: extractApiErrorMessage(error, 'Định dạng tệp không được hỗ trợ hoặc quá 10 MB.'),
        color: 'red',
      });
    } finally {
      setIsUploading(false);
    }
  };

  const handleSubmit = async () => {
    const trimmed = text.trim();
    if ((!trimmed && !attachment) || isSending || isUploading || disabled || isSubmittingRef.current) {
      return;
    }

    isSubmittingRef.current = true;
    stopTyping();

    const payload: SendMessageRequest = attachment
      ? {
          messageType: attachment.uploaded.mediaType === 'image' ? 'Image' : 'File',
          mediaUrl: attachment.uploaded.url,
          mediaPublicId: attachment.uploaded.publicId,
          content:
            attachment.uploaded.mediaType === 'file'
              ? attachment.fileName
              : trimmed || null,
        }
      : {
          messageType: 'Text',
          content: trimmed,
        };

    try {
      await onSend(payload);
      setText('');
      setAttachment(null);
    } catch {
      // Error feedback and cache invalidation are handled by useSendMessage.
    } finally {
      isSubmittingRef.current = false;
    }
  };

  const handleKeyDown = (event: KeyboardEvent<HTMLTextAreaElement>) => {
    if (event.nativeEvent.isComposing || event.keyCode === 229 || event.repeat) {
      return;
    }

    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault();
      if (!disabled && !isAiStreaming && !isSending && !isSubmittingRef.current) {
        void handleSubmit();
      }
    }
  };

  return (
    <Box className={classes.chatComposer}>
      {isAiConversation && !blockedMessage && (
        <Group gap={6} mb={6} px={4} wrap="nowrap">
          <ShieldAlert size={13} style={{ flexShrink: 0, opacity: 0.7 }} />
          <Text size="xs" c="dimmed">
            Không chia sẻ mật khẩu hoặc thông tin nhạy cảm với trợ lý AI.
          </Text>
        </Group>
      )}

      {blockedMessage && (
        <Paper withBorder p="xs" mb="xs" radius="md">
          <Group gap="xs" justify="center" wrap="nowrap">
            <Lock size={14} />
            <Text size="xs" c="dimmed">
              {blockedMessage}
            </Text>
          </Group>
        </Paper>
      )}

      {attachment && (
        <Paper withBorder p={6} mb="xs" radius="md">
          <Group justify="space-between" wrap="nowrap">
            <Group gap="xs" wrap="nowrap" style={{ minWidth: 0 }}>
              {attachment.uploaded.mediaType === 'image' ? (
                <Image
                  src={attachment.uploaded.url}
                  alt={attachment.fileName}
                  w={40}
                  h={40}
                  radius="sm"
                  fit="cover"
                />
              ) : (
                <FileText size={20} />
              )}
              <Text size="xs" fw={500} truncate>
                {attachment.fileName}
              </Text>
            </Group>
            <ActionIcon
              variant="subtle"
              color="gray"
              size={isMobile ? 40 : 'sm'}
              onClick={() => setAttachment(null)}
              aria-label="Gỡ tệp đính kèm"
            >
              <X size={14} />
            </ActionIcon>
          </Group>
        </Paper>
      )}

      <input
        id={`chat-media-upload-${conversationId}`}
        name="chatMediaUpload"
        ref={fileInputRef}
        type="file"
        accept={ACCEPTED_CHAT_FILES}
        style={{ display: 'none' }}
        onChange={(event) => void handleFileSelected(event)}
      />

      <Group gap="xs" align="flex-end" wrap="nowrap">
        {!isAiConversation && (
          <Tooltip label="Đính kèm ảnh hoặc tệp">
            <ActionIcon
              variant="subtle"
              size={isMobile ? 40 : 'lg'}
              loading={isUploading}
              disabled={disabled}
              onClick={() => fileInputRef.current?.click()}
              aria-label="Đính kèm tệp"
            >
              <Paperclip size={18} />
            </ActionIcon>
          </Tooltip>
        )}

        <EmojiPickerButton
          size={isMobile ? 40 : 'lg'}
          iconSize={18}
          disabled={disabled}
          position="top-start"
          onSelectEmoji={handleSelectEmoji}
        />

        <Textarea
          ref={textareaRef}
          id={`chat-message-input-${conversationId}`}
          name="chatMessage"
          size={isMobile ? 'md' : 'sm'}
          flex={1}
          style={{ minWidth: 0 }}
          autosize
          minRows={1}
          maxRows={4}
          maxLength={isAiConversation ? 2000 : 5000}
          radius="xl"
          enterKeyHint="send"
          inputMode="text"
          autoComplete="off"
          placeholder={
            disabled && blockedMessage
              ? 'Không thể gửi tin nhắn'
              : isAiStreaming
                ? 'BoxChatter AI đang trả lời...'
                : isAiConversation
                  ? 'Hỏi BoxChatter AI (tối đa 2.000 ký tự)...'
                  : 'Nhập tin nhắn...'
          }
          value={text}
          disabled={disabled}
          onSelect={syncSelection}
          onClick={() => {
            if (!disabled && textareaRef.current && document.activeElement !== textareaRef.current) {
              textareaRef.current.focus();
            }
            syncSelection();
          }}
          onKeyUp={syncSelection}
          onBlur={syncSelection}
          onChange={(event) => handleTextChange(event.currentTarget.value)}
          onKeyDown={handleKeyDown}
        />

        <ActionIcon
          variant="filled"
          size={isMobile ? 40 : 'lg'}
          radius="xl"
          style={{ backgroundColor: 'var(--chat-theme, var(--mantine-color-blue-filled))' }}
          disabled={disabled || isAiStreaming || isUploading || (!text.trim() && !attachment)}
          loading={isSending || isAiStreaming}
          onClick={() => void handleSubmit()}
          aria-label="Gửi tin nhắn"
        >
          <SendHorizontal size={17} />
        </ActionIcon>
      </Group>
    </Box>
  );
}