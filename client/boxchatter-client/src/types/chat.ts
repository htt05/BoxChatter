export type ConversationType = 'Direct' | 'Group';

export type ParticipantRole = 'Member' | 'Admin';

export type MessageType = 'Text' | 'Image' | 'File' | 'System' | 'Call';

export interface ConversationParticipant {
  userId: string;
  username: string;
  fullName: string;
  avatarUrl?: string | null;
  role: ParticipantRole;
  isOnline: boolean;
  isBot?: boolean;
  lastSeen?: string | null;
  joinedAt: string;
  lastReadMessageId?: string | null;
  lastReadAt?: string | null;
}

export interface MessageSummary {
  id: string;
  senderId: string;
  senderName: string;
  content?: string | null;
  messageType: MessageType;
  isDeleted: boolean;
  createdAt: string;
}

export interface ConversationItem {
  id: string;
  type: ConversationType;
  name?: string | null;
  avatarUrl?: string | null;
  themeColor?: string | null;
  displayName: string;
  displayAvatar?: string | null;
  isOnline: boolean;
  isBot?: boolean;
  lastSeen?: string | null;
  isBlocked?: boolean;
  blockedByMe?: boolean;
  canVoiceCall?: boolean;
  unreadCount: number;
  updatedAt: string;
  lastMessage?: MessageSummary | null;
  participants: ConversationParticipant[];
}

export interface MessageSender {
  id: string;
  username: string;
  fullName: string;
  avatarUrl?: string | null;
  isBot?: boolean;
}

export interface AiBotProfile {
  id: string;
  username: string;
  fullName: string;
  avatarUrl?: string | null;
  bio?: string | null;
  isOnline: boolean;
  isBot: boolean;
}

export interface AiStreamingState {
  tempMessageId: string;
  botUserId: string;
  content: string;
  isStreaming: boolean;
  error?: string | null;
}

export interface ReplyMessageSummary {
  id: string;
  senderId: string;
  senderName: string;
  content?: string | null;
  mediaUrl?: string | null;
  messageType: MessageType;
  isDeleted: boolean;
}

export interface MessageItem {
  id: string;
  conversationId: string;
  sender: MessageSender;
  content?: string | null;
  mediaUrl?: string | null;
  messageType: MessageType;
  isDeleted: boolean;
  deletedAt?: string | null;
  createdAt: string;
  replyToMessage?: ReplyMessageSummary | null;
  call?: import('@/types/call').CallMessageSummary | null;
}

export interface CreateGroupConversationRequest {
  name: string;
  participantIds: string[];
  avatarUrl?: string | null;
  avatarPublicId?: string | null;
}

export interface UpdateGroupConversationRequest {
  name: string;
  avatarUrl?: string | null;
  avatarPublicId?: string | null;
}

export interface SendMessageRequest {
  content?: string | null;
  mediaUrl?: string | null;
  mediaPublicId?: string | null;
  messageType: Exclude<MessageType, 'System'>;
  replyToMessageId?: string | null;
}
