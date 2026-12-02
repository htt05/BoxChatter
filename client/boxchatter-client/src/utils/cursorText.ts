export interface CursorInsertResult {
  nextValue: string;
  nextCursor: number;
}

export function insertTextAtCursor(
  currentValue: string,
  insertion: string,
  selectionStart?: number | null,
  selectionEnd?: number | null,
): CursorInsertResult {
  const length = currentValue.length;
  const rawStart = typeof selectionStart === 'number' ? selectionStart : length;
  const rawEnd = typeof selectionEnd === 'number' ? selectionEnd : rawStart;

  const start = Math.max(0, Math.min(rawStart, length));
  const end = Math.max(start, Math.min(rawEnd, length));

  const nextValue = `${currentValue.slice(0, start)}${insertion}${currentValue.slice(end)}`;
  const nextCursor = start + insertion.length;

  return { nextValue, nextCursor };
}
