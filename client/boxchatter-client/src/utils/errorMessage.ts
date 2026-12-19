import type { AxiosError } from 'axios';

interface ProblemDetailsPayload {
  detail?: string;
  title?: string;
  errors?: Record<string, string[]>;
}

export function extractApiErrorMessage(error: unknown, fallback: string): string {
  const axiosError = error as AxiosError<ProblemDetailsPayload> | undefined;
  const status = axiosError?.response?.status;
  const data = axiosError?.response?.data;

  if (status === 429) {
    return data?.detail ?? 'Too many attempts. Please wait a minute and try again.';
  }

  if (data?.errors) {
    const firstFieldErrors = Object.values(data.errors)[0];
    if (firstFieldErrors && firstFieldErrors.length > 0) {
      return firstFieldErrors[0];
    }
  }

  if (data?.detail) {
    return data.detail;
  }

  if (data?.title) {
    return data.title;
  }

  return fallback;
}

export function extractHubErrorMessage(error: unknown, fallback: string): string {
  const raw = error instanceof Error ? error.message : typeof error === 'string' ? error : '';
  if (!raw.trim()) {
    return fallback;
  }

  // Strip SignalR's "An unexpected error occurred invoking 'X' on the server. HubException: " wrapper.
  const hubMarker = 'HubException:';
  const markerIndex = raw.indexOf(hubMarker);
  if (markerIndex !== -1) {
    const cleaned = raw.slice(markerIndex + hubMarker.length).trim();
    if (cleaned) {
      return cleaned;
    }
  }

  return raw.replace(/^An unexpected error occurred invoking ['"].*?['"] on the server\.\s*/i, '').trim() || fallback;
}
