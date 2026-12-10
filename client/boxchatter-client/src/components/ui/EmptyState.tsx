import type { ReactNode } from 'react';
import { Card, Stack, Text, ThemeIcon, Title } from '@mantine/core';

interface EmptyStateProps {
  icon: ReactNode;
  title: string;
  description: string;
  action?: ReactNode;
}

export function EmptyState({ icon, title, description, action }: EmptyStateProps) {
  return (
    <Card p="xl">
      <Stack align="center" gap="sm" ta="center" py="md">
        <ThemeIcon size={52} radius="xl" variant="light" color="blue">
          {icon}
        </ThemeIcon>
        <Title order={4}>{title}</Title>
        <Text size="sm" c="dimmed" maw={380}>
          {description}
        </Text>
        {action}
      </Stack>
    </Card>
  );
}
