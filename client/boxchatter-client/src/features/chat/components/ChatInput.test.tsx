import { MantineProvider } from '@mantine/core';
import { act, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { ChatInput } from '@/features/chat/components/ChatInput';
import { invokeSendTyping } from '@/hooks/useSignalR';
import type { MessageItem } from '@/types/chat';

vi.mock('@/hooks/useSignalR', () => ({
  invokeSendTyping: vi.fn(),
}));

vi.mock('@/hooks/useResponsive', () => ({
  useIsMobile: () => false,
}));

const SAMPLE_REPLY_TARGET: MessageItem = {
  id: 'msg-target-1',
  conversationId: 'conv-1',
  sender: { id: 'u-2', username: 'johndoe', fullName: 'John Doe', avatarUrl: null },
  content: 'Tin nhắn cần trả lời',
  mediaUrl: null,
  messageType: 'Text',
  isDeleted: false,
  deletedAt: null,
  createdAt: '2026-12-17T10:00:00Z',
};

describe('ChatInput', () => {
  beforeEach(() => {
    vi.useFakeTimers();
    vi.clearAllMocks();
    vi.mocked(invokeSendTyping).mockResolvedValue(true);
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('emits SendTyping heartbeat while typing continuously over 3s and stops when cleared', async () => {
    render(
      <MantineProvider>
        <ChatInput conversationId="conv-1" onSend={vi.fn().mockResolvedValue(undefined)} />
      </MantineProvider>,
    );

    const textarea = screen.getByPlaceholderText('Nhập tin nhắn...');

    await act(async () => {
      fireEvent.change(textarea, { target: { value: 'a' } });
      await Promise.resolve();
    });

    expect(invokeSendTyping).toHaveBeenCalledWith('conv-1', true);

    await act(async () => {
      vi.advanceTimersByTime(1500);
      fireEvent.change(textarea, { target: { value: 'ab' } });
      vi.advanceTimersByTime(1600);
      await Promise.resolve();
    });

    const trueCalls = vi
      .mocked(invokeSendTyping)
      .mock.calls.filter(([id, flag]) => id === 'conv-1' && flag === true);
    expect(trueCalls.length).toBeGreaterThanOrEqual(2);

    await act(async () => {
      fireEvent.change(textarea, { target: { value: '' } });
      await Promise.resolve();
    });

    expect(invokeSendTyping).toHaveBeenCalledWith('conv-1', false);
  });

  it('submits replyToMessageId when replyingTo is active and cancels reply on Escape', async () => {
    const onSend = vi.fn().mockResolvedValue(undefined);
    const onCancelReply = vi.fn();

    render(
      <MantineProvider>
        <ChatInput
          conversationId="conv-1"
          replyingTo={SAMPLE_REPLY_TARGET}
          onCancelReply={onCancelReply}
          onSend={onSend}
        />
      </MantineProvider>,
    );

    expect(screen.getByText('Đang trả lời John Doe')).toBeInTheDocument();

    const textarea = screen.getByPlaceholderText('Nhập tin nhắn...');

    await act(async () => {
      fireEvent.keyDown(textarea, { key: 'Escape' });
    });
    expect(onCancelReply).toHaveBeenCalledTimes(1);

    await act(async () => {
      fireEvent.change(textarea, { target: { value: 'Đã hiểu!' } });
      fireEvent.keyDown(textarea, { key: 'Enter' });
      await Promise.resolve();
    });

    expect(onSend).toHaveBeenCalledWith({
      messageType: 'Text',
      content: 'Đã hiểu!',
      replyToMessageId: 'msg-target-1',
    });
    expect(invokeSendTyping).toHaveBeenCalledWith('conv-1', false);
  });
});
