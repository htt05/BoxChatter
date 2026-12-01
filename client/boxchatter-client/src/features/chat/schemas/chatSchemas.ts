import { z } from 'zod';

export const createGroupSchema = z.object({
  name: z
    .string()
    .trim()
    .min(2, 'Tên nhóm phải có từ 2 ký tự trở lên')
    .max(100, 'Tên nhóm tối đa 100 ký tự'),
  participantIds: z
    .array(z.string().min(1))
    .min(2, 'Vui lòng chọn ít nhất 2 bạn bè để tạo nhóm'),
});

export const updateGroupSchema = z.object({
  name: z
    .string()
    .trim()
    .min(2, 'Tên nhóm phải có từ 2 ký tự trở lên')
    .max(100, 'Tên nhóm tối đa 100 ký tự'),
});
