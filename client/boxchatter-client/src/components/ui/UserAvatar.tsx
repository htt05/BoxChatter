import { Avatar, Indicator, type MantineSize } from '@mantine/core';

interface UserAvatarProps {
  src?: string | null;
  name: string;
  size?: MantineSize | number;
  isOnline?: boolean;
  showStatus?: boolean;
  onClick?: () => void;
}

function getInitials(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) {
    return '?';
  }
  if (parts.length === 1) {
    return parts[0].slice(0, 2).toUpperCase();
  }
  return `${parts[0][0]}${parts[parts.length - 1][0]}`.toUpperCase();
}

export function UserAvatar({
  src,
  name,
  size = 'md',
  isOnline = false,
  showStatus = false,
  onClick,
}: UserAvatarProps) {
  const avatar = (
    <Avatar
      src={src || undefined}
      alt={name}
      size={size}
      radius="xl"
      color="blue"
      onClick={onClick}
      style={onClick ? { cursor: 'pointer' } : undefined}
    >
      {getInitials(name)}
    </Avatar>
  );

  if (!showStatus) {
    return avatar;
  }

  return (
    <Indicator
      inline
      size={10}
      offset={3}
      position="bottom-end"
      color={isOnline ? 'green' : 'gray'}
      withBorder
    >
      {avatar}
    </Indicator>
  );
}
