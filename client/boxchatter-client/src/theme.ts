import {
  ActionIcon,
  Button,
  Card,
  createTheme,
  Indicator,
  Menu,
  Modal,
  Popover,
  TextInput,
} from '@mantine/core';

export const theme = createTheme({
  fontFamily:
    '-apple-system, BlinkMacSystemFont, "SF Pro Text", "Segoe UI", Roboto, Helvetica, Arial, sans-serif',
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
    ActionIcon: ActionIcon.extend({
      defaultProps: {
        radius: 'md',
      },
    }),
    Modal: Modal.extend({
      defaultProps: {
        radius: 'md',
        centered: true,
      },
    }),
    Menu: Menu.extend({
      defaultProps: {
        radius: 'md',
        shadow: 'md',
      },
    }),
    Popover: Popover.extend({
      defaultProps: {
        radius: 'md',
        shadow: 'md',
      },
    }),
    Indicator: Indicator.extend({
      defaultProps: {
        zIndex: 1,
      },
    }),
  },
});
