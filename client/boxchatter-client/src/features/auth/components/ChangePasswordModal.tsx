import { Alert, Button, Group, Modal, PasswordInput, Stack } from '@mantine/core';
import { useForm } from '@mantine/form';
import { AlertCircle } from 'lucide-react';
import { zodResolver } from 'mantine-form-zod-resolver';
import { extractAuthErrorMessage, useChangePassword } from '@/features/auth/hooks/useAuth';
import {
  changePasswordSchema,
  type ChangePasswordFormValues,
} from '@/features/auth/schemas/authSchemas';
import { useIsMobile } from '@/hooks/useResponsive';

interface ChangePasswordModalProps {
  opened: boolean;
  onClose: () => void;
}

export function ChangePasswordModal({ opened, onClose }: ChangePasswordModalProps) {
  const isMobile = useIsMobile();

  const form = useForm<ChangePasswordFormValues>({
    mode: 'uncontrolled',
    initialValues: {
      currentPassword: '',
      newPassword: '',
      confirmNewPassword: '',
    },
    validate: zodResolver(changePasswordSchema),
  });

  const changePasswordMutation = useChangePassword(() => {
    form.reset();
    onClose();
  });

  const handleClose = () => {
    form.reset();
    changePasswordMutation.reset();
    onClose();
  };

  const handleSubmit = (values: ChangePasswordFormValues) => {
    changePasswordMutation.mutate(values);
  };

  return (
    <Modal opened={opened} onClose={handleClose} title="Đổi mật khẩu" centered>
      <form onSubmit={form.onSubmit(handleSubmit)}>
        <Stack gap="md">
          {changePasswordMutation.isError && (
            <Alert color="red" variant="light" icon={<AlertCircle size={16} />}>
              {extractAuthErrorMessage(
                changePasswordMutation.error,
                'Không thể đổi mật khẩu. Vui lòng kiểm tra lại mật khẩu hiện tại.',
              )}
            </Alert>
          )}

          <PasswordInput
            size={isMobile ? 'md' : 'sm'}
            label="Mật khẩu hiện tại"
            placeholder="Nhập mật khẩu hiện tại"
            key={form.key('currentPassword')}
            {...form.getInputProps('currentPassword')}
          />

          <PasswordInput
            size={isMobile ? 'md' : 'sm'}
            label="Mật khẩu mới"
            placeholder="Tối thiểu 8 ký tự, chữ hoa, thường và số"
            key={form.key('newPassword')}
            {...form.getInputProps('newPassword')}
          />

          <PasswordInput
            size={isMobile ? 'md' : 'sm'}
            label="Xác nhận mật khẩu mới"
            placeholder="Nhập lại mật khẩu mới"
            key={form.key('confirmNewPassword')}
            {...form.getInputProps('confirmNewPassword')}
          />

          <Group justify="flex-end" mt="xs">
            <Button
              variant="default"
              mih={{ base: 40, sm: 36 }}
              onClick={handleClose}
              disabled={changePasswordMutation.isPending}
            >
              Hủy
            </Button>
            <Button
              type="submit"
              mih={{ base: 40, sm: 36 }}
              loading={changePasswordMutation.isPending}
            >
              Cập nhật mật khẩu
            </Button>
          </Group>
        </Stack>
      </form>
    </Modal>
  );
}
