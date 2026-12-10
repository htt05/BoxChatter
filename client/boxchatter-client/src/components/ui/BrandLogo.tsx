import { Group, Image, Stack, Text } from '@mantine/core';
import logoIcon64 from '@/assets/logo/logo-icon-64.png';
import logoIcon128 from '@/assets/logo/logo-icon-128.png';

type BrandLogoSize = 'sm' | 'md' | 'lg' | 'xl';

interface BrandLogoProps {
  size?: BrandLogoSize;
  variant?: 'horizontal' | 'stacked' | 'icon';
  heading?: 'h1' | 'h2' | 'h3';
}

const SIZE_CONFIG: Record<BrandLogoSize, { icon: number; fontSize: number; gap: number }> = {
  sm: { icon: 22, fontSize: 15, gap: 5 },
  md: { icon: 28, fontSize: 19, gap: 8 },
  lg: { icon: 36, fontSize: 22, gap: 8 },
  xl: { icon: 48, fontSize: 28, gap: 10 },
};

export function BrandLogo({ size = 'md', variant = 'horizontal', heading }: BrandLogoProps) {
  const { icon, fontSize, gap } = SIZE_CONFIG[size];
  const iconSrc = icon >= 36 ? logoIcon128 : logoIcon64;

  if (variant === 'icon') {
    return (
      <Image
        src={iconSrc}
        alt="BoxChatter"
        w={icon}
        h={icon}
        fit="contain"
        style={{ flexShrink: 0 }}
      />
    );
  }

  const wordmarkStyle = {
    fontSize,
    letterSpacing: '-0.5px',
    color: 'var(--mantine-color-text)',
    whiteSpace: 'nowrap' as const,
    margin: 0,
  };

  const wordmarkContent = (
    <>
      Box
      <Text span c="blue" inherit>
        Chatter
      </Text>
    </>
  );

  const wordmark = heading ? (
    <Text component={heading} fw={800} lh={1} style={wordmarkStyle}>
      {wordmarkContent}
    </Text>
  ) : (
    <Text span fw={800} lh={1} style={wordmarkStyle}>
      {wordmarkContent}
    </Text>
  );

  if (variant === 'stacked') {
    return (
      <Stack gap={gap} align="center">
        <Image src={logoIcon128} alt="BoxChatter" w={icon} h={icon} fit="contain" />
        {wordmark}
      </Stack>
    );
  }

  return (
    <Group gap={gap} wrap="nowrap" align="center">
      <Image
        src={iconSrc}
        alt="BoxChatter"
        w={icon}
        h={icon}
        fit="contain"
        style={{ flexShrink: 0 }}
      />
      {wordmark}
    </Group>
  );
}
