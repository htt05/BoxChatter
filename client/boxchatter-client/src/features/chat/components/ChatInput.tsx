import { useEffect, useRef, useState, type ChangeEvent, type KeyboardEvent } from 'react';
import { ActionIcon, Box, Group, Image, Paper, Progress, Text, Textarea, Tooltip } from '@mantine/core';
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
import { compressImageForUpload } from '@/utils/imageCompression';

const MAX_UPLOAD_BYTES = 10 * 1024 * 1024;
const MAX_RAW_IMAGE_BYTES = 20 * 1024 * 1024;
const ACCEPTED_CHAT_FILES = '.jpg,.jpeg,.png,.webp,.gif,.pdf,.txt,.doc,.docx,.xls,.xlsx,.zip';
const TYPING_STOP_DELAY_MS = 2500;
const TYPING_HEARTBEAT_MS = 3000;

interface PendingAttachment {
  fileName: string;
  previewUrl: string | null;
  isImage: boolean;
  status: 'compressing' | 'uploading' | 'ready';
  progress: number;
  uploaded: MediaUploadResponse | null;
}

function revokePreviewUrl(url: string | null | undefined): void {
  if (url && url.startsWith('blob:')) {
    URL.revokeObjectURL(url);
  }
}

function isCanceledUploadError(error: unknown): boolean {
  const err = error as { name?: string; code?: string } | null;
  return err?.name === 'CanceledError' || err?.name === 'AbortError' || err?.code === 'ERR_CANCELED';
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
  const imeResetInputRef = useRef<HTMLInputElement | null>(null);
  const imeRefocusRafRef = useRef<number | null>(null);
  const lastSubmittedTextRef = useRef<string>('');
  const selectionRef = useRef<{ start: number; end: number }>({ start: 0, end: 0 });
  const typingTimeoutRef = useRef<number | null>(null);
  const typingHeartbeatRef = useRef<number | null>(null);
  const isTypingRef = useRef(false);
  const typingStartPendingRef = useRef(false);
  const hasActiveTextRef = useRef(false);
  const prevReplyingIdRef = useRef<string | null>(null);
  const isSubmittingRef = useRef(false);
  const isComposingRef = useRef(false);
  const suppressCompositionUntilRef = useRef(0);
  const submitEpochRef = useRef(0);
  const uploadAbortRef = useRef<AbortController | null>(null);
  const uploadTokenRef = useRef(0);
  const previewUrlRef = useRef<string | null>(null);

  const clearAttachment = (abortInFlight = true, deleteUploadedAsset = true) => {
    const uploadedPublicId = attachment?.status === 'ready' ? attachment.uploaded?.publicId : null;
    if (abortInFlight) {
      uploadTokenRef.current += 1;
      uploadAbortRef.current?.abort();
      uploadAbortRef.current = null;
      setIsUploading(false);
    }
    revokePreviewUrl(previewUrlRef.current);
    previewUrlRef.current = null;
    setAttachment(null);
    if (deleteUploadedAsset && uploadedPublicId) {
      void mediaApi.deleteAsset(uploadedPublicId);
    }
  };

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
      if (imeRefocusRafRef.current !== null) {
        window.cancelAnimationFrame(imeRefocusRafRef.current);
        imeRefocusRafRef.current = null;
      }
      uploadTokenRef.current += 1;
      uploadAbortRef.current?.abort();
      uploadAbortRef.current = null;
      revokePreviewUrl(previewUrlRef.current);
      previewUrlRef.current = null;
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

    const isImageFile =
      file.type.startsWith('image/') || /\.(jpe?g|png|webp|gif)$/i.test(file.name);
    const initialMaxBytes = isImageFile ? MAX_RAW_IMAGE_BYTES : MAX_UPLOAD_BYTES;

    if (file.size > initialMaxBytes) {
      notifications.show({
        title: 'Tệp quá lớn',
        message: isImageFile
          ? 'Dung lượng ảnh gốc tối đa là 20 MB.'
          : 'Dung lượng tệp tối đa là 10 MB.',
        color: 'red',
      });
      return;
    }

    clearAttachment(true);
    const token = ++uploadTokenRef.current;
    const abortController = new AbortController();
    uploadAbortRef.current = abortController;

    const localPreviewUrl = isImageFile ? URL.createObjectURL(file) : null;
    previewUrlRef.current = localPreviewUrl;

    setIsUploading(true);
    setAttachment({
      fileName: file.name,
      previewUrl: localPreviewUrl,
      isImage: isImageFile,
      status: isImageFile ? 'compressing' : 'uploading',
      progress: 0,
      uploaded: null,
    });

    try {
      const preparedFile = isImageFile
        ? await compressImageForUpload(file, { maxDimension: 1600, quality: 0.82 })
        : file;

      if (uploadTokenRef.current !== token) {
        return;
      }

      if (preparedFile.size > MAX_UPLOAD_BYTES) {
        clearAttachment(true);
        notifications.show({
          title: 'Tệp quá lớn',
          message: 'Dung lượng tệp sau khi tối ưu vẫn vượt giới hạn 10 MB.',
          color: 'red',
        });
        return;
      }

      setAttachment((prev) =>
        prev
          ? {
              ...prev,
              fileName: preparedFile.name,
              status: 'uploading',
              progress: 5,
            }
          : prev,
      );

      const uploaded = await mediaApi.upload(preparedFile, 'chat', {
        signal: abortController.signal,
        onProgress: (percent) => {
          if (uploadTokenRef.current !== token) {
            return;
          }
          setAttachment((prev) =>
            prev
              ? {
                  ...prev,
                  status: 'uploading',
                  progress: Math.max(prev.progress, percent),
                }
              : prev,
          );
        },
      });

      if (uploadTokenRef.current !== token) {
        return;
      }

      setAttachment((prev) =>
        prev
          ? {
              ...prev,
              status: 'ready',
              progress: 100,
              uploaded,
            }
          : prev,
      );
    } catch (error) {
      if (uploadTokenRef.current !== token || isCanceledUploadError(error)) {
        return;
      }
      clearAttachment(false, false);
      notifications.show({
        title: 'Tải tệp thất bại',
        message: extractApiErrorMessage(error, 'Định dạng tệp không được hỗ trợ hoặc quá 10 MB.'),
        color: 'red',
      });
    } finally {
      if (uploadTokenRef.current === token) {
        uploadAbortRef.current = null;
        setIsUploading(false);
      }
    }
  };

  const clearTextareaForIme = () => {
    const el = textareaRef.current;
    if (!el) {
      return;
    }

    el.value = '';
    try {
      el.setSelectionRange(0, 0);
    } catch {
      // Ignore selection range errors on detached elements.
    }

    if (shouldInsertNewlineOnEnter) {
      const imeResetEl = imeResetInputRef.current;
      if (imeResetEl && !disabled) {
        // Transfer first-responder for one frame through a hidden editable input inside the
        // user gesture. This forces iOS UIKit to tear down the stale Vietnamese Telex IME and
        // Shift/auto-capitalize session without collapsing the software keyboard.
        imeResetEl.focus({ preventScroll: true });
        if (imeRefocusRafRef.current !== null) {
          window.cancelAnimationFrame(imeRefocusRafRef.current);
        }
        imeRefocusRafRef.current = window.requestAnimationFrame(() => {
          imeRefocusRafRef.current = null;
          const active = document.activeElement;
          if (
            textareaRef.current &&
            !disabled &&
            (active === imeResetEl || !active || active === document.body)
          ) {
            textareaRef.current.focus({ preventScroll: true });
            try {
              textareaRef.current.setSelectionRange(0, 0);
            } catch {
              // Ignore selection range errors on detached elements.
            }
          }
        });
        return;
      }
    }

    refocusTextarea();
  };

  const handleSubmit = async () => {
    const currentText = textareaRef.current?.value ?? text;
    const trimmed = currentText.trim();
    const readyAttachment = attachment?.status === 'ready' && attachment.uploaded ? attachment : null;

    if ((!trimmed && !readyAttachment) || disabled) {
      return;
    }

    if (isAiConversation && (isSending || isAiStreaming || isSubmittingRef.current)) {
      return;
    }

    if (isAiConversation) {
      isSubmittingRef.current = true;
    }
    lastSubmittedTextRef.current = currentText;
    suppressCompositionUntilRef.current = isComposingRef.current ? Date.now() + 150 : 0;
    isComposingRef.current = false;
    const submitEpoch = ++submitEpochRef.current;
    stopTyping();

    const draftText = currentText;
    const draftAttachment = readyAttachment;
    const draftReply = replyingTo;
    const replyToMessageId = draftReply?.id ?? null;
    const payload: SendMessageRequest =
      readyAttachment && readyAttachment.uploaded
        ? {
            messageType: readyAttachment.uploaded.mediaType === 'image' ? 'Image' : 'File',
            mediaUrl: readyAttachment.uploaded.url,
            mediaPublicId: readyAttachment.uploaded.publicId,
            content:
              readyAttachment.uploaded.mediaType === 'file'
                ? readyAttachment.fileName
                : trimmed || null,
            ...(replyToMessageId ? { replyToMessageId } : {}),
          }
        : {
            messageType: 'Text',
            content: trimmed,
            ...(replyToMessageId ? { replyToMessageId } : {}),
          };

    clearTextareaForIme();
    setText('');
    if (readyAttachment) {
      previewUrlRef.current = null;
      setAttachment(null);
    }
    onCancelReply?.();
    selectionRef.current = { start: 0, end: 0 };

    try {
      await onSend(payload);
      if (readyAttachment) {
        revokePreviewUrl(readyAttachment.previewUrl);
      }
    } catch {
      // Restore unsent draft only if no newer message was submitted and input is still empty.
      if (submitEpochRef.current === submitEpoch && !textareaRef.current?.value) {
        setText(draftText);
        if (draftAttachment) {
          previewUrlRef.current = draftAttachment.previewUrl;
          setAttachment(draftAttachment);
        }
        if (draftReply) {
          onRestoreReply?.(draftReply);
        }
      } else if (draftAttachment) {
        revokePreviewUrl(draftAttachment.previewUrl);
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
          <Group justify="space-between" wrap="nowrap" gap="xs">
            <Group gap="xs" wrap="nowrap" style={{ minWidth: 0, flex: 1 }}>
              {attachment.isImage && attachment.previewUrl ? (
                <Image
                  src={attachment.previewUrl}
                  alt={attachment.fileName}
                  w={40}
                  h={40}
                  radius="sm"
                  fit="cover"
                  style={{
                    flexShrink: 0,
                    opacity: attachment.status === 'ready' ? 1 : 0.72,
                  }}
                />
              ) : (
                <FileText size={20} style={{ flexShrink: 0 }} />
              )}
              <Box style={{ minWidth: 0, flex: 1 }}>
                <Text size="xs" fw={500} truncate>
                  {attachment.fileName}
                </Text>
                {attachment.status !== 'ready' && (
                  <Group gap={6} mt={3} wrap="nowrap">
                    <Progress
                      value={attachment.status === 'compressing' ? 10 : attachment.progress}
                      size="xs"
                      radius="xl"
                      animated
                      style={{ flex: 1 }}
                    />
                    <Text size="xs" c="dimmed" style={{ flexShrink: 0 }}>
                      {attachment.status === 'compressing' ? 'Đang nén...' : `${attachment.progress}%`}
                    </Text>
                  </Group>
                )}
              </Box>
            </Group>
            <ActionIcon
              variant="subtle"
              color="gray"
              size={isMobile ? 40 : 'sm'}
              onClick={() => clearAttachment(true)}
              aria-label={attachment.status === 'ready' ? 'Gỡ tệp đính kèm' : 'Hủy tải lên'}
            >
              <X size={14} />
            </ActionIcon>
          </Group>
        </Paper>
      )}

      <input
        id={`chat-ime-reset-${conversationId}`}
        name="chatImeReset"
        ref={imeResetInputRef}
        type="text"
        tabIndex={-1}
        aria-hidden="true"
        autoCapitalize="sentences"
        autoCorrect="on"
        spellCheck
        enterKeyHint="enter"
        style={{
          position: 'absolute',
          top: 0,
          left: 0,
          width: 1,
          height: 1,
          opacity: 0,
          fontSize: 16,
          padding: 0,
          border: 0,
          pointerEvents: 'none',
        }}
      />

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
          autoCapitalize="sentences"
          autoCorrect="on"
          spellCheck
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
            suppressCompositionUntilRef.current = 0;
          }}
          onCompositionEnd={(event) => {
            isComposingRef.current = false;
            const committedValue = event.currentTarget.value;
            if (
              Date.now() <= suppressCompositionUntilRef.current &&
              committedValue === lastSubmittedTextRef.current
            ) {
              suppressCompositionUntilRef.current = 0;
              event.currentTarget.value = '';
              setText('');
              stopTyping();
              return;
            }
            suppressCompositionUntilRef.current = 0;
            handleTextChange(committedValue);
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
            (isAiConversation && (isAiStreaming || isSending)) ||
            (!text.trim() && !(attachment?.status === 'ready' && attachment.uploaded))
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