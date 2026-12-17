import { useEffect, useRef, useState, type ChangeEvent, type KeyboardEvent } from 'react';
import { ActionIcon, Box, Group, Image, Paper, Text, Textarea, Tooltip } from '@mantine/core';
import { useMediaQuery } from '@mantine/hooks';
import { notifications } from '@mantine/notifications';
import { FileText, Lock, Paperclip, Reply, SendHorizontal, ShieldAlert, X } from 'lucide-react';
import { mediaApi } from '@/api/mediaApi';
import { EmojiPickerButton } from '@/components/ui/EmojiPickerButton';
import classes from '@/features/chat/components/Chat.module.css';
import { invokeSendTyping } from '@/hooks/useSignalR';
import { useIsMobile } from '@/hooks/useResponsive';
import type { MessageItem, SendMessageRequest } from '@/types/chat';
import type { MediaUploadResponse } from '@/types/media';
import { insertTextAtCursor } from '@/utils/cursorText';
import { extractApiErrorMessage } from '@/utils/errorMessage';

const MAX_UPLOAD_BYTES = 10 * 1024 * 1024;
const ACCEPTED_CHAT_FILES = '.jpg,.jpeg,.png,.webp,.gif,.pdf,.txt,.doc,.docx,.xls,.xlsx,.zip';
const TYPING_STOP_DELAY_MS = 2500;
const TYPING_HEARTBEAT_MS = 3000;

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
  replyingTo?: MessageItem | null;
  onCancelReply?: () => void;
  onRestoreReply?: (message: MessageItem) => void;
  onSend: (payload: SendMessageRequest) => Promise<void>;
}

export function ChatInput({
  conversationId,
  disabled = false,
  blockedMessage,
  isAiConversation = false,
  isAiStreaming = false,
  isSending = false,
  replyingTo = null,
  onCancelReply,
  onRestoreReply,
  onSend,
}: ChatInputProps) {
  const isMobile = useIsMobile();
  const isTouchPointer = Boolean(useMediaQuery('(pointer: coarse)'));
  const shouldInsertNewlineOnEnter = isMobile || isTouchPointer;
  const [text, setText] = useState('');
  const [isUploading, setIsUploading] = useState(false);
  const [attachment, setAttachment] = useState<PendingAttachment | null>(null);

  const fileInputRef = useRef<HTMLInputElement | null>(null);
  const textareaRef = useRef<HTMLTextAreaElement | null>(null);
  const selectionRef = useRef<{ start: number; end: number }>({ start: 0, end: 0 });
  const typingTimeoutRef = useRef<number | null>(null);
  const typingHeartbeatRef = useRef<number | null>(null);
  const isTypingRef = useRef(false);
  const typingStartPendingRef = useRef(false);
  const hasActiveTextRef = useRef(false);
  const prevReplyingIdRef = useRef<string | null>(null);
  const isSubmittingRef = useRef(false);
  const isComposingRef = useRef(false);
  const suppressCompositionEndRef = useRef(false);
  const submitEpochRef = useRef(0);

  const refocusTextarea = () => {
    const el = textareaRef.current;
    if (!el || disabled) {
      return;
    }
    el.focus({ preventScroll: true });
  };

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

  const emitTypingStart = () => {
    if (typingStartPendingRef.current) {
      return;
    }
    typingStartPendingRef.current = true;
    void invokeSendTyping(conversationId, true)
      .then((sent) => {
        if (sent && hasActiveTextRef.current) {
          isTypingRef.current = true;
        }
      })
      .finally(() => {
        typingStartPendingRef.current = false;
      });
  };

  const stopTyping = () => {
    hasActiveTextRef.current = false;
    if (typingTimeoutRef.current !== null) {
      window.clearTimeout(typingTimeoutRef.current);
      typingTimeoutRef.current = null;
    }
    if (typingHeartbeatRef.current !== null) {
      window.clearInterval(typingHeartbeatRef.current);
      typingHeartbeatRef.current = null;
    }
    if (isTypingRef.current || typingStartPendingRef.current) {
      isTypingRef.current = false;
      void invokeSendTyping(conversationId, false);
    }
  };

  useEffect(() => {
    const nextReplyId = replyingTo?.id ?? null;
    if (nextReplyId && nextReplyId !== prevReplyingIdRef.current && !disabled) {
      window.requestAnimationFrame(() => {
        textareaRef.current?.focus({ preventScroll: true });
      });
    }
    prevReplyingIdRef.current = nextReplyId;
  }, [disabled, replyingTo?.id]);

  useEffect(() => {
    return () => {
      hasActiveTextRef.current = false;
      if (typingTimeoutRef.current !== null) {
        window.clearTimeout(typingTimeoutRef.current);
        typingTimeoutRef.current = null;
      }
      if (typingHeartbeatRef.current !== null) {
        window.clearInterval(typingHeartbeatRef.current);
        typingHeartbeatRef.current = null;
      }
      if (isTypingRef.current || typingStartPendingRef.current) {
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

    hasActiveTextRef.current = true;

    if (!isTypingRef.current) {
      emitTypingStart();
    }

    if (typingHeartbeatRef.current === null) {
      typingHeartbeatRef.current = window.setInterval(() => {
        if (hasActiveTextRef.current) {
          emitTypingStart();
        }
      }, TYPING_HEARTBEAT_MS);
    }

    if (typingTimeoutRef.current !== null) {
      window.clearTimeout(typingTimeoutRef.current);
    }

    typingTimeoutRef.current = window.setTimeout(() => {
      stopTyping();
    }, TYPING_STOP_DELAY_MS);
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
    const currentText = textareaRef.current?.value ?? text;
    const trimmed = currentText.trim();
    if ((!trimmed && !attachment) || isUploading || disabled) {
      return;
    }

    if (isAiConversation && (isSending || isAiStreaming || isSubmittingRef.current)) {
      return;
    }

    // Keep focus on the textarea synchronously within the tap/click gesture so mobile soft keyboards stay open.
    refocusTextarea();
    if (isAiConversation) {
      isSubmittingRef.current = true;
    }
    suppressCompositionEndRef.current = isComposingRef.current;
    isComposingRef.current = false;
    const submitEpoch = ++submitEpochRef.current;
    stopTyping();

    const draftText = currentText;
    const draftAttachment = attachment;
    const draftReply = replyingTo;
    const replyToMessageId = draftReply?.id ?? null;
    const payload: SendMessageRequest = draftAttachment
      ? {
          messageType: draftAttachment.uploaded.mediaType === 'image' ? 'Image' : 'File',
          mediaUrl: draftAttachment.uploaded.url,
          mediaPublicId: draftAttachment.uploaded.publicId,
          content:
            draftAttachment.uploaded.mediaType === 'file'
              ? draftAttachment.fileName
              : trimmed || null,
          ...(replyToMessageId ? { replyToMessageId } : {}),
        }
      : {
          messageType: 'Text',
          content: trimmed,
          ...(replyToMessageId ? { replyToMessageId } : {}),
        };

    if (textareaRef.current) {
      textareaRef.current.value = '';
    }
    setText('');
    setAttachment(null);
    onCancelReply?.();
    selectionRef.current = { start: 0, end: 0 };

    try {
      await onSend(payload);
    } catch {
      // Restore unsent draft only if no newer message was submitted and input is still empty.
      if (submitEpochRef.current === submitEpoch && !textareaRef.current?.value) {
        setText(draftText);
        setAttachment(draftAttachment);
        if (draftReply) {
          onRestoreReply?.(draftReply);
        }
      }
      // Error feedback and cache invalidation are handled by useSendMessage.
    } finally {
      if (isAiConversation) {
        isSubmittingRef.current = false;
      }
    }
  };

  const handleKeyDown = (event: KeyboardEvent<HTMLTextAreaElement>) => {
    if (event.nativeEvent.isComposing || event.keyCode === 229 || event.repeat) {
      return;
    }

    if (event.key === 'Escape' && replyingTo && onCancelReply) {
      event.preventDefault();
      onCancelReply();
      return;
    }

    if (event.key === 'Enter' && !event.shiftKey && !shouldInsertNewlineOnEnter) {
      event.preventDefault();
      if (!disabled && (!isAiConversation || (!isAiStreaming && !isSending && !isSubmittingRef.current))) {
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

      {replyingTo && !blockedMessage && (
        <Paper withBorder p={8} mb="xs" radius="md" className={classes.replyPreviewBar}>
          <Group justify="space-between" wrap="nowrap" gap="xs">
            <Group gap="xs" wrap="nowrap" style={{ minWidth: 0, flex: 1 }}>
              <Reply size={15} style={{ flexShrink: 0, opacity: 0.8 }} />
              <Box style={{ minWidth: 0, flex: 1 }}>
                <Text size="xs" fw={600} truncate>
                  Đang trả lời {replyingTo.sender.fullName}
                </Text>
                <Text size="xs" c="dimmed" truncate>
                  {replyingTo.messageType === 'Image'
                    ? replyingTo.content?.trim() || 'Hình ảnh'
                    : replyingTo.messageType === 'File'
                      ? replyingTo.content || 'Tệp đính kèm'
                      : replyingTo.content}
                </Text>
              </Box>
            </Group>
            <ActionIcon
              variant="subtle"
              color="gray"
              size={isMobile ? 40 : 'sm'}
              onClick={onCancelReply}
              aria-label="Hủy trả lời"
            >
              <X size={14} />
            </ActionIcon>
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
          flex={1}
          autosize
          minRows={1}
          maxRows={4}
          maxLength={isAiConversation ? 2000 : 5000}
          enterKeyHint={shouldInsertNewlineOnEnter ? 'enter' : 'send'}
          radius="xl"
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
          onClick={syncSelection}
          onKeyUp={syncSelection}
          onBlur={syncSelection}
          onCompositionStart={() => {
            isComposingRef.current = true;
            suppressCompositionEndRef.current = false;
          }}
          onCompositionEnd={(event) => {
            isComposingRef.current = false;
            if (suppressCompositionEndRef.current) {
              suppressCompositionEndRef.current = false;
              event.currentTarget.value = '';
              setText('');
              stopTyping();
              return;
            }
            handleTextChange(event.currentTarget.value);
          }}
          onChange={(event) => handleTextChange(event.currentTarget.value)}
          onKeyDown={handleKeyDown}
        />

        <ActionIcon
          type="button"
          variant="filled"
          size={isMobile ? 40 : 'lg'}
          radius="xl"
          style={{ backgroundColor: 'var(--chat-theme, var(--mantine-color-blue-filled))' }}
          disabled={
            disabled ||
            isUploading ||
            (isAiConversation && (isAiStreaming || isSending)) ||
            (!text.trim() && !attachment)
          }
          loading={isAiConversation && (isSending || isAiStreaming)}
          onMouseDown={(event) => event.preventDefault()}
          onPointerDown={(event) => {
            if (event.pointerType !== 'touch') {
              event.preventDefault();
            }
          }}
          onClick={() => void handleSubmit()}
          aria-label="Gửi tin nhắn"
        >
          <SendHorizontal size={17} />
        </ActionIcon>
      </Group>
    </Box>
  );
}