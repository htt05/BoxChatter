import type { CallStatus } from '@/types/call';

export function formatCallDuration(totalSeconds: number): string {
  const clamped = Math.max(0, Math.floor(totalSeconds));
  const hours = Math.floor(clamped / 3600);
  const minutes = Math.floor((clamped % 3600) / 60);
  const seconds = clamped % 60;

  const mm = String(minutes).padStart(2, '0');
  const ss = String(seconds).padStart(2, '0');
  if (hours > 0) {
    return `${String(hours).padStart(2, '0')}:${mm}:${ss}`;
  }

  return `${mm}:${ss}`;
}

export function getCallStatusLabel(status: CallStatus, durationSeconds: number): string {
  switch (status) {
    case 'Ended':
      return formatCallDuration(durationSeconds);
    case 'Missed':
      return 'Cuộc gọi nhỡ';
    case 'Rejected':
      return 'Đã từ chối';
    case 'Cancelled':
      return 'Đã hủy';
    case 'Busy':
      return 'Máy bận';
    case 'Active':
      return 'Đang gọi';
    case 'Ringing':
      return 'Đang đổ chuông';
    default:
      return 'Đã kết thúc';
  }
}

export function getCallAudioErrorMessage(error: unknown): string {
  const err = error as { name?: string; message?: string } | null;
  const name = err?.name ?? '';
  const message = (err?.message ?? '').toLowerCase();

  if (name === 'NotAllowedError' || name === 'PermissionDeniedError') {
    if (message.includes('system')) {
      return 'Windows đang chặn quyền micro cho trình duyệt. Hãy kiểm tra Settings → Privacy → Microphone.';
    }
    return 'Vui lòng cấp quyền micro cho trang web (biểu tượng ổ khóa trên thanh địa chỉ) để gọi thoại.';
  }
  if (name === 'NotFoundError' || name === 'DevicesNotFoundError') {
    return 'Không tìm thấy micro trên thiết bị của bạn.';
  }
  if (name === 'NotReadableError' || name === 'TrackStartError') {
    return 'Micro đang được sử dụng bởi ứng dụng khác.';
  }
  return 'Không thể truy cập micro để gọi thoại.';
}
