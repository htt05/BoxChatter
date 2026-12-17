import { MantineProvider } from '@mantine/core';
import { act, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { ChatInput } from '@/features/chat/components/ChatInput';
import { useIsMobile } from '@/hooks/useResponsive';
import { invokeSendTyping } from '@/hooks/useSignalR';
import type { MessageItem } from '@/types/chat';

vi.mock('@/hooks/useSignalR', () => ({
  invokeSendTyping: vi.fn(),
}));

vi.mock('@/hooks/useResponsive', () => ({
  useIsMobile: vi.fn(() => false),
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
    vi.mocked(useIsMobile).mockReturnValue(false);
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

  it('sends rapid sequential messages without blocking while previous send is still pending', async () => {
    let resolveFirst!: () => void;
    let resolveSecond!: () => void;
    const onSend = vi
      .fn()
      .mockImplementationOnce(() => new Promise<void>((res) => { resolveFirst = res; }))
      .mockImplementationOnce(() => new Promise<void>((res) => { resolveSecond = res; }));

    const { rerender } = render(
      <MantineProvider>
        <ChatInput conversationId="conv-1" isSending={false} onSend={onSend} />
      </MantineProvider>,
    );

    const textarea = screen.getByPlaceholderText('Nhập tin nhắn...') as HTMLTextAreaElement;
    const sendBtn = screen.getByRole('button', { name: 'Gửi tin nhắn' });

    await act(async () => {
      fireEvent.change(textarea, { target: { value: 'Tin 1' } });
      fireEvent.click(sendBtn);
    });

    expect(onSend).toHaveBeenNthCalledWith(1, { messageType: 'Text', content: 'Tin 1' });
    expect(textarea.value).toBe('');

    // Simulate parent re-rendering with isSending={true} while first POST is still in flight
    rerender(
      <MantineProvider>
        <ChatInput conversationId="conv-1" isSending={true} onSend={onSend} />
      </MantineProvider>,
    );

    await act(async () => {
      fireEvent.change(textarea, { target: { value: 'Tin 2' } });
      fireEvent.click(sendBtn);
    });

    expect(onSend).toHaveBeenNthCalledWith(2, { messageType: 'Text', content: 'Tin 2' });
    expect(textarea.value).toBe('');

    await act(async () => {
      resolveFirst();
      resolveSecond();
      await Promise.resolve();
    });
  });

  it('inserts newline on Enter on mobile instead of auto-sending and submits via Send button', async () => {
    vi.mocked(useIsMobile).mockReturnValue(true);
    const onSend = vi.fn().mockResolvedValue(undefined);

    render(
      <MantineProvider>
        <ChatInput conversationId="conv-1" onSend={onSend} />
      </MantineProvider>,
    );

    const textarea = screen.getByPlaceholderText('Nhập tin nhắn...') as HTMLTextAreaElement;
    expect(textarea).toHaveAttribute('enterkeyhint', 'enter');

    await act(async () => {
      fireEvent.change(textarea, { target: { value: 'Dong 1' } });
      fireEvent.keyDown(textarea, { key: 'Enter', shiftKey: false });
      await Promise.resolve();
    });

    expect(onSend).not.toHaveBeenCalled();

    await act(async () => {
      fireEvent.click(screen.getByRole('button', { name: 'Gửi tin nhắn' }));
      await Promise.resolve();
    });

    expect(onSend).toHaveBeenCalledWith({ messageType: 'Text', content: 'Dong 1' });
  });
});
