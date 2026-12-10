import { useRef, useState } from 'react';
import {
  ActionIcon,
  Box,
  Button,
  Group,
  Image,
  Loader,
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

const MAX_POST_IMAGES = 10;
const MAX_IMAGE_SIZE_BYTES = 10 * 1024 * 1024;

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

  const [mediaItems, setMediaItems] = useState<PostMediaItemRequest[]>(() =>
    editingPost
      ? editingPost.mediaItems.map((m, idx) => ({
          id: m.id,
          url: m.url,
          publicId: m.publicId,
          mediaType: m.mediaType,
          width: m.width,
          height: m.height,
          sortOrder: idx,
        }))
      : []
  );
  const [uploadingCount, setUploadingCount] = useState(0);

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

  const remainingSlots = Math.max(0, MAX_POST_IMAGES - mediaItems.length - uploadingCount);

  const handleDropFiles = async (files: File[]) => {
    if (remainingSlots <= 0 || files.length > remainingSlots) {
      notifications.show({
        title: 'Vượt quá giới hạn ảnh',
        message: `Chỉ được upload tối đa ${MAX_POST_IMAGES} ảnh cho mỗi bài viết.`,
        color: 'red',
      });
      return;
    }

    setUploadingCount((c) => c + files.length);

    try {
      const results = await Promise.allSettled(
        files.map((file) => mediaApi.upload(file, 'post'))
      );

      const succeeded = results
        .filter((r): r is PromiseFulfilledResult<Awaited<ReturnType<typeof mediaApi.upload>>> =>
          r.status === 'fulfilled'
        )
        .map((r) => r.value);

      const failed = results.filter((r): r is PromiseRejectedResult => r.status === 'rejected');

      if (succeeded.length > 0) {
        setMediaItems((prev) => [
          ...prev,
          ...succeeded.map((res, idx) => ({
            url: res.url,
            publicId: res.publicId,
            mediaType: 'Image' as const,
            width: res.width ?? null,
            height: res.height ?? null,
            sortOrder: prev.length + idx,
          })),
        ]);
      }

      if (failed.length > 0) {
        const firstReason = extractApiErrorMessage(
          failed[0].reason,
          'Một số ảnh không thể tải lên.'
        );
        notifications.show({
          title:
            succeeded.length > 0
              ? `${failed.length}/${files.length} ảnh tải lên thất bại`
              : 'Tải ảnh thất bại',
          message: firstReason,
          color: 'red',
        });
      }
    } finally {
      setUploadingCount((c) => Math.max(0, c - files.length));
    }
  };

  const handleRemoveMedia = (index: number) => {
    setMediaItems((prev) =>
      prev.filter((_, i) => i !== index).map((item, i) => ({ ...item, sortOrder: i }))
    );
  };

  const handleRejectFiles = (rejections: FileRejection[]) => {
    const hasTooManyFiles = rejections.some((rejection) =>
      rejection.errors.some((error) => error.code === 'too-many-files')
    );

    if (hasTooManyFiles || rejections.length > remainingSlots) {
      notifications.show({
        title: 'Vượt quá giới hạn ảnh',
        message:
          mediaItems.length > 0
            ? `Chỉ được upload tối đa ${MAX_POST_IMAGES} ảnh cho mỗi bài viết (hiện đã có ${mediaItems.length}/${MAX_POST_IMAGES} ảnh).`
            : `Chỉ được upload tối đa ${MAX_POST_IMAGES} ảnh cho mỗi bài viết.`,
        color: 'red',
      });
      return;
    }

    const firstError = rejections[0]?.errors[0];
    let message = 'Tệp được chọn không hợp lệ.';

    if (firstError?.code === 'file-too-large') {
      message = 'Kích thước mỗi ảnh tối đa là 10MB.';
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

  const handleSubmit = form.onSubmit((values) => {
    const trimmedContent = values.content?.trim() ?? '';
    if (!trimmedContent && mediaItems.length === 0) {
      form.setFieldError('content', 'Vui lòng nhập nội dung hoặc thêm ít nhất 1 ảnh.');
      return;
    }

    if (mediaItems.length > MAX_POST_IMAGES) {
      notifications.show({
        title: 'Vượt quá giới hạn ảnh',
        message: `Chỉ được upload tối đa ${MAX_POST_IMAGES} ảnh cho mỗi bài viết.`,
        color: 'red',
      });
      return;
    }

    const payload = {
      content: trimmedContent || null,
      privacy: values.privacy as PostPrivacy,
      mediaItems: mediaItems.map((item, idx) => ({ ...item, sortOrder: idx })),
    };

    if (editingPost) {
      updateMutation.mutate(
        { postId: editingPost.id, payload },
        { onSuccess: () => onClose() }
      );
    } else {
      createMutation.mutate(payload, { onSuccess: () => onClose() });
    }
  });

  const isSubmitting = createMutation.isPending || updateMutation.isPending || uploadingCount > 0;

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

        {mediaItems.length > 0 && (
          <SimpleGrid cols={{ base: 2, sm: 3 }} spacing="xs">
            {mediaItems.map((item, idx) => (
              <Box key={`${item.url}-${idx}`} pos="relative">
                <Image src={item.url} alt={`Preview ${idx + 1}`} h={120} radius="md" fit="cover" />
                <ActionIcon
                  variant="filled"
                  color="dark"
                  size="sm"
                  radius="xl"
                  pos="absolute"
                  top={6}
                  right={6}
                  onClick={() => handleRemoveMedia(idx)}
                  aria-label="Xóa ảnh"
                >
                  <X size={14} />
                </ActionIcon>
              </Box>
            ))}
          </SimpleGrid>
        )}

        {mediaItems.length + uploadingCount < MAX_POST_IMAGES && (
          <Dropzone
            onDrop={handleDropFiles}
            onReject={handleRejectFiles}
            accept={IMAGE_MIME_TYPE}
            maxSize={MAX_IMAGE_SIZE_BYTES}
            maxFiles={Math.max(1, remainingSlots)}
            disabled={remainingSlots <= 0}
            loading={uploadingCount > 0}
            multiple
          >
            <Group justify="center" gap="sm" mih={72} style={{ pointerEvents: 'none' }}>
              <Dropzone.Accept>
                <Upload size={22} />
              </Dropzone.Accept>
              <Dropzone.Idle>
                {uploadingCount > 0 ? <Loader size="sm" /> : <ImagePlus size={22} />}
              </Dropzone.Idle>
              <Stack gap={2}>
                <Text size="sm" fw={500}>
                  Kéo thả hoặc chọn ảnh ({mediaItems.length}/{MAX_POST_IMAGES})
                </Text>
                <Text size="xs" c="dimmed">
                  Hỗ trợ JPG, PNG, WebP, GIF (tối đa 10MB/ảnh)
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
            {editingPost ? 'Lưu thay đổi' : 'Đăng bài'}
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
