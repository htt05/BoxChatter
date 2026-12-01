import { z } from 'zod';

export const postFormSchema = z.object({
  content: z
    .string()
    .max(5000, 'Nội dung bài viết tối đa 5000 ký tự.')
    .optional()
    .default(''),
  privacy: z.enum(['Public', 'Friends', 'OnlyMe']),
});

export type PostFormValues = z.infer<typeof postFormSchema>;

export const commentFormSchema = z.object({
  content: z
    .string()
    .trim()
    .min(1, 'Vui lòng nhập nội dung bình luận.')
    .max(1000, 'Bình luận tối đa 1000 ký tự.'),
});

export type CommentFormValues = z.infer<typeof commentFormSchema>;
