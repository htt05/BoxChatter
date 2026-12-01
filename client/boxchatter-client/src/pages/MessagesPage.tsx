import { MessageCircle } from 'lucide-react';
import { EmptyState } from '@/components/ui/EmptyState';

export function MessagesPage() {
  return (
    <EmptyState
      icon={<MessageCircle size={26} />}
      title="Tin nhắn Real-time"
      description="Hệ thống chat 1-1 và Group Chat qua SignalR sẽ được hoàn thiện trong Phase 4."
    />
  );
}
