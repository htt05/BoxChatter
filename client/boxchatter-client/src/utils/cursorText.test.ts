import { describe, expect, it } from 'vitest';
import { insertTextAtCursor } from '@/utils/cursorText';

describe('insertTextAtCursor', () => {
  it('inserts emoji in the middle of text at caret position', () => {
    const result = insertTextAtCursor('Hello world', '🚀', 5, 5);
    expect(result.nextValue).toBe('Hello🚀 world');
    expect(result.nextCursor).toBe(5 + '🚀'.length);
  });

  it('replaces selected text range with emoji', () => {
    const result = insertTextAtCursor('Hello there', '😊', 6, 11);
    expect(result.nextValue).toBe('Hello 😊');
    expect(result.nextCursor).toBe(6 + '😊'.length);
  });

  it('appends to end when selection offsets are omitted', () => {
    const result = insertTextAtCursor('BoxChatter', '🔥');
    expect(result.nextValue).toBe('BoxChatter🔥');
    expect(result.nextCursor).toBe('BoxChatter🔥'.length);
  });
});
