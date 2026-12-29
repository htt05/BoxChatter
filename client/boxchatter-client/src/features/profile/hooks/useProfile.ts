import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { notifications } from '@mantine/notifications';
import { mediaApi } from '@/api/mediaApi';
import { userApi } from '@/api/userApi';
import { useAuthStore } from '@/stores/useAuthStore';
import type { MediaCategory } from '@/types/media';
import type { UpdateProfileRequest } from '@/types/user';
import { extractApiErrorMessage } from '@/utils/errorMessage';
import {
  compressImageForUpload,
  IMAGE_COMPRESSION_PRESETS,
} from '@/utils/imageCompression';

export const userQueryKeys = {
  profile: (userId: string) => ['user', userId] as const,
  friends: (userId: string) => ['user', userId, 'friends'] as const,
  search: (query: string, limit = 20) => ['users', 'search', query, limit] as const,
};

export function useUserProfile(userId: string | undefined) {
  return useQuery({
    queryKey: userQueryKeys.profile(userId ?? ''),
    queryFn: () => userApi.getProfile(userId!),
    enabled: Boolean(userId),
    staleTime: 0,
    retry: false,
  });
}

export function useUserFriends(userId: string | undefined, enabled = true) {
  return useQuery({
    queryKey: userQueryKeys.friends(userId ?? ''),
    queryFn: () => userApi.getUserFriends(userId!),
    enabled: Boolean(userId) && enabled,
    retry: false,
  });
}

export function useUserSearch(query: string, limit = 10) {
  const trimmed = query.trim();
  return useQuery({
    queryKey: userQueryKeys.search(trimmed, limit),
    queryFn: () => userApi.searchUsers(trimmed, limit),
    enabled: trimmed.length >= 2,
  });
}

export function useUploadMedia() {
  return useMutation({
    mutationFn: async ({ file, category }: { file: File; category: MediaCategory }) => {
      const preset =
        category === 'avatar'
          ? IMAGE_COMPRESSION_PRESETS.avatar
          : category === 'cover'
            ? IMAGE_COMPRESSION_PRESETS.cover
            : IMAGE_COMPRESSION_PRESETS.post;
      const preparedFile = await compressImageForUpload(file, preset);
      return mediaApi.upload(preparedFile, category);
    },
    onError: (error) => {
      notifications.show({
        title: 'Tải ảnh lên thất bại',
        message: extractApiErrorMessage(error, 'Vui lòng kiểm tra định dạng và dung lượng tệp (< 5MB).'),
        color: 'red',
      });
    },
  });
}

export function useUpdateProfile(userId: string) {
  const queryClient = useQueryClient();
  const updateUser = useAuthStore((state) => state.updateUser);

  return useMutation({
    mutationFn: (payload: UpdateProfileRequest) => userApi.updateProfile(payload),
    onSuccess: (updatedProfile) => {
      updateUser({
        fullName: updatedProfile.fullName,
        avatarUrl: updatedProfile.avatarUrl,
        coverUrl: updatedProfile.coverUrl,
        bio: updatedProfile.bio,
      });
      queryClient.setQueryData(userQueryKeys.profile(userId), updatedProfile);
      void queryClient.invalidateQueries({ queryKey: ['user', userId] });
      void queryClient.invalidateQueries({ queryKey: ['friends'] });

      notifications.show({
        title: 'Đã lưu hồ sơ',
        message: 'Thông tin trang cá nhân của bạn đã được cập nhật.',
        color: 'green',
      });
    },
    onError: (error) => {
      notifications.show({
        title: 'Cập nhật thất bại',
        message: extractApiErrorMessage(error, 'Không thể cập nhật thông tin trang cá nhân.'),
        color: 'red',
      });
    },
  });
}
