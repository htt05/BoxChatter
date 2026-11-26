import { Button, Card, createTheme, TextInput } from '@mantine/core';

export const theme = createTheme({
  fontFamily: 'Inter, -apple-system, BlinkMacSystemFont, Segoe UI, Roboto, sans-serif',
  primaryColor: 'blue',
  defaultRadius: 'md',
  components: {
    Card: Card.extend({
      defaultProps: {
        withBorder: true,
        shadow: 'xs',
      },
    }),
    Button: Button.extend({
      defaultProps: {
        radius: 'md',
      },
    }),
    TextInput: TextInput.extend({
      defaultProps: {
        radius: 'md',
      },
    }),
  },
});
