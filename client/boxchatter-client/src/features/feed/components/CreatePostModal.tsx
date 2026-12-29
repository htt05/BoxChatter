import '@mantine/dropzone/styles.css';
import { useEffect, useRef, useState } from 'react';
import {
  ActionIcon,
  Box,
  Button,
  Group,
  Image,
  Modal,
  Select,
  SimpleGrid,
  Stack,
  Text,
  Textarea,
} from '@mantine/core';
import { Dropzone, type FileRejection, IMAGE_MIME_TYPE } from '@mantine/dropzone';
import { useForm } from '@mantine/form';
import { zodResolver } from 'mantine-form-zod-resolver';
import { notifications } from '@mantine/notifications';
import { Globe, ImagePlus, Lock, Upload, Users, X } from 'lucide-react';
import { mediaApi } from '@/api/mediaApi';
import { EmojiPickerButton } from '@/components/ui/EmojiPickerButton';
import { UserAvatar } from '@/components/ui/UserAvatar';
import { useIsMobile } from '@/hooks/useResponsive';
import { useCreatePost, useUpdatePost } from '@/features/feed/hooks/usePosts';
import { postFormSchema, type PostFormValues } from '@/features/feed/schemas/postSchemas';
import { useAuthStore } from '@/stores/useAuthStore';
import type { PostItem, PostMediaItemRequest, PostPrivacy } from '@/types/post';
import { insertTextAtCursor } from '@/utils/cursorText';
import { extractApiErrorMessage } from '@/utils/errorMessage';
import {
  compressImageForUpload,
  IMAGE_COMPRESSION_PRESETS,
} from '@/utils/imageCompression';
import { getOptimizedImageUrl } from '@/utils/mediaUrl';

const MAX_POST_IMAGES = 10;
const MAX_IMAGE_SIZE_BYTES = 20 * 1024 * 1024;
const UPLOAD_CONCURRENCY = 2;
const PREVIEW_IMAGE_WIDTH = 300;

interface DraftMediaEntry {
  key: string;
  previewUrl: string;
  uploaded: PostMediaItemRequest | null;
  localFile: File | null;
}

function revokeBlobUrl(url: string | null | undefined): void {
  if (url && url.startsWith('blob:')) {
    URL.revokeObjectURL(url);
  }
}

async function uploadImagesWithConcurrency(
  entries: DraftMediaEntry[],
  concurrency: number,
  onProgress: (completed: number, total: number) => void,
  onUploaded: (key: string, uploaded: PostMediaItemRequest) => void,
): Promise<{ succeeded: Map<string, PostMediaItemRequest>; failedCount: number; firstError: unknown }> {
  const succeeded = new Map<string, PostMediaItemRequest>();
  let failedCount = 0;
  let firstError: unknown = null;
  let completed = 0;
  let nextIndex = 0;

  const worker = async () => {
    while (nextIndex < entries.length) {
      const currentIndex = nextIndex;
      nextIndex += 1;
      const entry = entries[currentIndex];
      if (!entry?.localFile) {
        continue;
      }

      try {
        const prepared = await compressImageForUpload(
          entry.localFile,
          IMAGE_COMPRESSION_PRESETS.post,
        );
        const res = await mediaApi.upload(prepared, 'post');
        const uploadedItem: PostMediaItemRequest = {
          url: res.url,
          publicId: res.publicId,
          mediaType: 'Image',
          width: res.width ?? null,
          height: res.height ?? null,
          sortOrder: currentIndex,
        };
        succeeded.set(entry.key, uploadedItem);
        onUploaded(entry.key, uploadedItem);
      } catch (err) {
        failedCount += 1;
        if (firstError === null) {
          firstError = err;
        }
      } finally {
        completed += 1;
        onProgress(completed, entries.length);
      }
    }
  };

  const workerCount = Math.min(concurrency, entries.length);
  await Promise.all(Array.from({ length: workerCount }, () => worker()));

  return { succeeded, failedCount, firstError };
}

interface CreatePostModalProps {
  opened: boolean;
  onClose: () => void;
  editingPost?: PostItem | null;
}

const privacyOptions = [
  { value: 'Public', label: 'Công khai' },
  { value: 'Friends', label: 'Bạn bè' },
  { value: 'OnlyMe', label: 'Chỉ mình tôi' },
];

function renderPrivacyIcon(privacy: PostPrivacy) {
  switch (privacy) {
    case 'Friends':
      return <Users size={14} />;
    case 'OnlyMe':
      return <Lock size={14} />;
    default:
      return <Globe size={14} />;
  }
}

function CreatePostModalBody({
  onClose,
  editingPost,
}: {
  onClose: () => void;
  editingPost?: PostItem | null;
}) {
  const user = useAuthStore((state) => state.user);
  const createMutation = useCreatePost();
  const updateMutation = useUpdatePost();

  const [mediaEntries, setMediaEntries] = useState<DraftMediaEntry[]>(() =>
    editingPost
      ? editingPost.mediaItems.map((m, idx) => ({
          key: `existing-${m.id}`,
          previewUrl: getOptimizedImageUrl(m.url, PREVIEW_IMAGE_WIDTH),
          uploaded: {
            id: m.id,
            url: m.url,
            publicId: m.publicId,
            mediaType: m.mediaType,
            width: m.width,
            height: m.height,
            sortOrder: idx,
          },
          localFile: null,
        }))
      : [],
  );
  const [uploadProgress, setUploadProgress] = useState<{ done: number; total: number } | null>(
    null,
  );
  const entriesRef = useRef<DraftMediaEntry[]>(mediaEntries);

  useEffect(() => {
    entriesRef.current = mediaEntries;
  }, [mediaEntries]);

  useEffect(() => {
    return () => {
      for (const entry of entriesRef.current) {
        revokeBlobUrl(entry.previewUrl);
      }
    };
  }, []);

  const form = useForm<PostFormValues>({
    initialValues: {
      content: editingPost?.content ?? '',
      privacy: editingPost?.privacy ?? 'Public',
    },
    validate: zodResolver(postFormSchema),
  });
  const textareaRef = useRef<HTMLTextAreaElement | null>(null);
  const selectionRef = useRef<{ start: number; end: number }>({ start: 0, end: 0 });

  const syncSelection = () => {
    const el = textareaRef.current;
    if (el) {
      const len = (form.values.content ?? '').length;
      selectionRef.current = {
        start: el.selectionStart ?? len,
        end: el.selectionEnd ?? len,
      };
    }
  };

  const handleSelectEmoji = (emoji: string) => {
    const currentValue = form.values.content ?? '';
    const el = textareaRef.current;
    const start = el?.selectionStart ?? selectionRef.current.start ?? currentValue.length;
    const end = el?.selectionEnd ?? selectionRef.current.end ?? start;
    const { nextValue, nextCursor } = insertTextAtCursor(currentValue, emoji, start, end);
    form.setFieldValue('content', nextValue);
    selectionRef.current = { start: nextCursor, end: nextCursor };

    window.requestAnimationFrame(() => {
      if (textareaRef.current) {
        textareaRef.current.focus();
        textareaRef.current.setSelectionRange(nextCursor, nextCursor);
      }
    });
  };

  const remainingSlots = Math.max(0, MAX_POST_IMAGES - mediaEntries.length);

  const handleDropFiles = (files: File[]) => {
    if (remainingSlots <= 0 || files.length > remainingSlots) {
      notifications.show({
        title: 'Vượt quá giới hạn ảnh',
        message: `Chỉ được upload tối đa ${MAX_POST_IMAGES} ảnh cho mỗi bài viết.`,
        color: 'red',
      });
      return;
    }

    const addedEntries: DraftMediaEntry[] = files.map((file, idx) => ({
      key: `local-${Date.now()}-${idx}-${Math.random().toString(36).slice(2, 8)}`,
      previewUrl: URL.createObjectURL(file),
      uploaded: null,
      localFile: file,
    }));

    setMediaEntries((prev) => [...prev, ...addedEntries]);
  };

  const handleRemoveMedia = (index: number) => {
    setMediaEntries((prev) => {
      const removed = prev[index];
      if (removed) {
        revokeBlobUrl(removed.previewUrl);
        // Clean up newly uploaded draft asset if post wasn't saved yet.
        if (removed.uploaded && !removed.uploaded.id && removed.uploaded.publicId) {
          void mediaApi.deleteAsset(removed.uploaded.publicId);
        }
      }
      return prev.filter((_, i) => i !== index);
    });
  };

  const handleRejectFiles = (rejections: FileRejection[]) => {
    const hasTooManyFiles = rejections.some((rejection) =>
      rejection.errors.some((error) => error.code === 'too-many-files'),
    );

    if (hasTooManyFiles || rejections.length > remainingSlots) {
      notifications.show({
        title: 'Vượt quá giới hạn ảnh',
        message:
          mediaEntries.length > 0
            ? `Chỉ được upload tối đa ${MAX_POST_IMAGES} ảnh cho mỗi bài viết (hiện đã có ${mediaEntries.length}/${MAX_POST_IMAGES} ảnh).`
            : `Chỉ được upload tối đa ${MAX_POST_IMAGES} ảnh cho mỗi bài viết.`,
        color: 'red',
      });
      return;
    }

    const firstError = rejections[0]?.errors[0];
    let message = 'Tệp được chọn không hợp lệ.';

    if (firstError?.code === 'file-too-large') {
      message = 'Kích thước mỗi ảnh gốc tối đa là 20MB.';
    } else if (firstError?.code === 'file-invalid-type') {
      message = 'Chỉ hỗ trợ ảnh định dạng JPG, PNG, WebP, GIF.';
    } else if (firstError?.message) {
      message = firstError.message;
    }

    notifications.show({
      title: 'Không thể chọn ảnh',
      message,
      color: 'red',
    });
  };

  const handleSubmit = form.onSubmit(async (values) => {
    const trimmedContent = values.content?.trim() ?? '';
    if (!trimmedContent && mediaEntries.length === 0) {
      form.setFieldError('content', 'Vui lòng nhập nội dung hoặc thêm ít nhất 1 ảnh.');
      return;
    }

    if (mediaEntries.length > MAX_POST_IMAGES) {
      notifications.show({
        title: 'Vượt quá giới hạn ảnh',
        message: `Chỉ được upload tối đa ${MAX_POST_IMAGES} ảnh cho mỗi bài viết.`,
        color: 'red',
      });
      return;
    }

    const pendingLocalEntries = mediaEntries.filter((e) => !e.uploaded && e.localFile);
    const uploadedByKey = new Map<string, PostMediaItemRequest>();
    for (const entry of mediaEntries) {
      if (entry.uploaded) {
        uploadedByKey.set(entry.key, entry.uploaded);
      }
    }

    if (pendingLocalEntries.length > 0) {
      setUploadProgress({ done: 0, total: pendingLocalEntries.length });
      try {
        const { succeeded, failedCount, firstError } = await uploadImagesWithConcurrency(
          pendingLocalEntries,
          UPLOAD_CONCURRENCY,
          (done, total) => setUploadProgress({ done, total }),
          (key, uploadedItem) => {
            // Keep already-uploaded items in state so a retry won't re-upload or orphan them.
            setMediaEntries((prev) =>
              prev.map((item) =>
                item.key === key ? { ...item, uploaded: uploadedItem, localFile: null } : item,
              ),
            );
          },
        );

        for (const [key, item] of succeeded.entries()) {
          uploadedByKey.set(key, item);
        }

        if (failedCount > 0) {
          notifications.show({
            title: `${failedCount}/${pendingLocalEntries.length} ảnh tải lên thất bại`,
            message: extractApiErrorMessage(firstError, 'Vui lòng thử bấm đăng lại.'),
            color: 'red',
          });
          return;
        }
      } finally {
        setUploadProgress(null);
      }
    }

    const orderedMediaItems: PostMediaItemRequest[] = mediaEntries
      .map((entry) => uploadedByKey.get(entry.key))
      .filter((item): item is PostMediaItemRequest => Boolean(item))
      .map((item, idx) => ({ ...item, sortOrder: idx }));

    const payload = {
      content: trimmedContent || null,
      privacy: values.privacy as PostPrivacy,
      mediaItems: orderedMediaItems,
    };

    if (editingPost) {
      updateMutation.mutate(
        { postId: editingPost.id, payload },
        { onSuccess: () => onClose() },
      );
    } else {
      createMutation.mutate(payload, { onSuccess: () => onClose() });
    }
  });

  const isUploading = uploadProgress !== null;
  const isSubmitting = createMutation.isPending || updateMutation.isPending || isUploading;

  return (
    <form onSubmit={handleSubmit}>
      <Stack gap="md">
        {user && (
          <Group justify="space-between" align="center">
            <Group gap="sm">
              <UserAvatar src={user.avatarUrl} name={user.fullName} size={40} />
              <Stack gap={2}>
                <Text fw={600} size="sm">
                  {user.fullName}
                </Text>
                <Select
                  id="post-privacy"
                  name="privacy"
                  size="xs"
                  w={150}
                  data={privacyOptions}
                  leftSection={renderPrivacyIcon(form.values.privacy as PostPrivacy)}
                  allowDeselect={false}
                  {...form.getInputProps('privacy')}
                />
              </Stack>
            </Group>
          </Group>
        )}

        <Stack gap={6}>
          <Textarea
            ref={textareaRef}
            id="post-content"
            name="content"
            placeholder="Bạn đang nghĩ gì?"
            autosize
            minRows={3}
            maxRows={8}
            onSelect={syncSelection}
            onClick={syncSelection}
            onKeyUp={syncSelection}
            onBlur={syncSelection}
            {...form.getInputProps('content')}
          />
          <Group justify="flex-end">
            <EmojiPickerButton
              size="md"
              iconSize={18}
              position="bottom-end"
              tooltipLabel="Chèn biểu cảm vào bài viết"
              onSelectEmoji={handleSelectEmoji}
            />
          </Group>
        </Stack>

        {mediaEntries.length > 0 && (
          <SimpleGrid cols={{ base: 2, sm: 3 }} spacing="xs">
            {mediaEntries.map((entry, idx) => (
              <Box key={entry.key} pos="relative">
                <Image
                  src={entry.previewUrl}
                  alt={`Preview ${idx + 1}`}
                  h={120}
                  radius="md"
                  fit="cover"
                />
                <ActionIcon
                  variant="filled"
                  color="dark"
                  size="sm"
                  radius="xl"
                  pos="absolute"
                  top={6}
                  right={6}
                  disabled={isSubmitting}
                  onClick={() => handleRemoveMedia(idx)}
                  aria-label="Xóa ảnh"
                >
                  <X size={14} />
                </ActionIcon>
              </Box>
            ))}
          </SimpleGrid>
        )}

        {mediaEntries.length < MAX_POST_IMAGES && (
          <Dropzone
            onDrop={handleDropFiles}
            onReject={handleRejectFiles}
            accept={IMAGE_MIME_TYPE}
            maxSize={MAX_IMAGE_SIZE_BYTES}
            maxFiles={Math.max(1, remainingSlots)}
            disabled={remainingSlots <= 0 || isSubmitting}
            multiple
          >
            <Group justify="center" gap="sm" mih={72} style={{ pointerEvents: 'none' }}>
              <Dropzone.Accept>
                <Upload size={22} />
              </Dropzone.Accept>
              <Dropzone.Idle>
                <ImagePlus size={22} />
              </Dropzone.Idle>
              <Stack gap={2}>
                <Text size="sm" fw={500}>
                  Kéo thả hoặc chọn ảnh ({mediaEntries.length}/{MAX_POST_IMAGES})
                </Text>
                <Text size="xs" c="dimmed">
                  Ảnh sẽ tự động nén khi đăng (tối đa {MAX_POST_IMAGES} ảnh/bài)
                </Text>
              </Stack>
            </Group>
          </Dropzone>
        )}

        <Group justify="flex-end">
          <Button variant="subtle" onClick={onClose} disabled={isSubmitting}>
            Hủy
          </Button>
          <Button type="submit" loading={isSubmitting}>
            {uploadProgress
              ? `Đang tải ảnh ${uploadProgress.done}/${uploadProgress.total}...`
              : editingPost
                ? 'Lưu thay đổi'
                : 'Đăng bài'}
          </Button>
        </Group>
      </Stack>
    </form>
  );
}

export function CreatePostModal({ opened, onClose, editingPost }: CreatePostModalProps) {
  const isMobile = useIsMobile();

  return (
    <Modal
      opened={opened}
      onClose={onClose}
      title={editingPost ? 'Chỉnh sửa bài viết' : 'Tạo bài viết'}
      size="lg"
      fullScreen={isMobile}
    >
      {opened && (
        <CreatePostModalBody
          key={editingPost?.id ?? 'create-post'}
          onClose={onClose}
          editingPost={editingPost}
        />
      )}
    </Modal>
  );
}
