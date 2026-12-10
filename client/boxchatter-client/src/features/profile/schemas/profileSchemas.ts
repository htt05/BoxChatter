import { z } from 'zod';

export const editProfileSchema = z.object({
  fullName: z
    .string()
    .trim()
    .min(2, 'Họ và tên phải có ít nhất 2 ký tự')
    .max(100, 'Họ và tên không được vượt quá 100 ký tự'),
  bio: z
    .string()
    .max(500, 'Tiểu sử không được vượt quá 500 ký tự')
    .optional()
    .or(z.literal('')),
});

export type EditProfileFormValues = z.infer<typeof editProfileSchema>;
