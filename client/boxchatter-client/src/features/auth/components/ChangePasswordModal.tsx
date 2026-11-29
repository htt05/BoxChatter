import { Alert, Button, Group, Modal, PasswordInput, Stack } from '@mantine/core';
import { useForm } from '@mantine/form';
import { AlertCircle } from 'lucide-react';
import { zodResolver } from 'mantine-form-zod-resolver';
import { extractAuthErrorMessage, useChangePassword } from '@/features/auth/hooks/useAuth';
import {
  changePasswordSchema,
  type ChangePasswordFormValues,
} from '@/features/auth/schemas/authSchemas';

interface ChangePasswordModalProps {
  opened: boolean;
  onClose: () => void;
}

export function ChangePasswordModal({ opened, onClose }: ChangePasswordModalProps) {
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
    <Modal opened={opened} onClose={handleClose} title="Change Password" centered>
      <form onSubmit={form.onSubmit(handleSubmit)}>
        <Stack gap="md">
          {changePasswordMutation.isError && (
            <Alert color="red" variant="light" icon={<AlertCircle size={16} />}>
              {extractAuthErrorMessage(
                changePasswordMutation.error,
                'Unable to change password. Please verify your current password.',
              )}
            </Alert>
          )}

          <PasswordInput
            label="Current Password"
            placeholder="Enter current password"
            key={form.key('currentPassword')}
            {...form.getInputProps('currentPassword')}
          />

          <PasswordInput
            label="New Password"
            placeholder="Minimum 8 chars, upper, lower, digit"
            key={form.key('newPassword')}
            {...form.getInputProps('newPassword')}
          />

          <PasswordInput
            label="Confirm New Password"
            placeholder="Re-enter new password"
            key={form.key('confirmNewPassword')}
            {...form.getInputProps('confirmNewPassword')}
          />

          <Group justify="flex-end" mt="xs">
            <Button variant="default" onClick={handleClose} disabled={changePasswordMutation.isPending}>
              Cancel
            </Button>
            <Button type="submit" loading={changePasswordMutation.isPending}>
              Update Password
            </Button>
          </Group>
        </Stack>
      </form>
    </Modal>
  );
}
