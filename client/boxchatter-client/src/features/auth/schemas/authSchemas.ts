import { z } from 'zod';

const passwordSchema = z
  .string()
  .min(8, 'Mật khẩu phải có ít nhất 8 ký tự.')
  .regex(/[A-Z]/, 'Mật khẩu phải chứa ít nhất 1 chữ cái in hoa.')
  .regex(/[a-z]/, 'Mật khẩu phải chứa ít nhất 1 chữ cái thường.')
  .regex(/[0-9]/, 'Mật khẩu phải chứa ít nhất 1 chữ số.');

export const loginSchema = z.object({
  identifier: z.string().trim().min(1, 'Vui lòng nhập email hoặc tên đăng nhập.'),
  password: z.string().min(1, 'Vui lòng nhập mật khẩu.'),
});

export const registerSchema = z
  .object({
    fullName: z
      .string()
      .trim()
      .min(2, 'Họ và tên phải từ 2 đến 100 ký tự.')
      .max(100, 'Họ và tên phải từ 2 đến 100 ký tự.'),
    username: z
      .string()
      .trim()
      .min(3, 'Tên đăng nhập phải từ 3 đến 30 ký tự.')
      .max(30, 'Tên đăng nhập phải từ 3 đến 30 ký tự.')
      .regex(/^[a-zA-Z0-9_]+$/, 'Tên đăng nhập chỉ được chứa chữ cái, số và dấu gạch dưới.'),
    email: z
      .string()
      .trim()
      .min(1, 'Vui lòng nhập email.')
      .max(100, 'Email không được vượt quá 100 ký tự.')
      .email('Định dạng email không hợp lệ.'),
    password: passwordSchema,
    confirmPassword: z.string().min(1, 'Vui lòng xác nhận mật khẩu.'),
  })
  .refine((data) => data.password === data.confirmPassword, {
    message: 'Mật khẩu xác nhận không khớp.',
    path: ['confirmPassword'],
  });

export const changePasswordSchema = z
  .object({
    currentPassword: z.string().min(1, 'Vui lòng nhập mật khẩu hiện tại.'),
    newPassword: passwordSchema,
    confirmNewPassword: z.string().min(1, 'Vui lòng xác nhận mật khẩu mới.'),
  })
  .refine((data) => data.newPassword === data.confirmNewPassword, {
    message: 'Mật khẩu xác nhận không khớp với mật khẩu mới.',
    path: ['confirmNewPassword'],
  });

export type LoginFormValues = z.infer<typeof loginSchema>;
export type RegisterFormValues = z.infer<typeof registerSchema>;
export type ChangePasswordFormValues = z.infer<typeof changePasswordSchema>;
