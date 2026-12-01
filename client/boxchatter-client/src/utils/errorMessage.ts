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
