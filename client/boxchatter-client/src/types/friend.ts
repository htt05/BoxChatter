export interface FriendItem {
  id: string;
  username: string;
  fullName: string;
  avatarUrl?: string | null;
  bio?: string | null;
  isOnline: boolean;
  lastSeen?: string | null;
  mutualFriendsCount: number;
  friendsSince: string;
}

export interface FriendRequestItem {
  requestId: string;
  userId: string;
  username: string;
  fullName: string;
  avatarUrl?: string | null;
  mutualFriendsCount: number;
  createdAt: string;
}

export interface FriendSuggestionItem {
  id: string;
  username: string;
  fullName: string;
  avatarUrl?: string | null;
  bio?: string | null;
  mutualFriendsCount: number;
}

export interface BlockedUserItem {
  id: string;
  username: string;
  fullName: string;
  avatarUrl?: string | null;
  blockedAt: string;
}

export type FriendRequestType = 'received' | 'sent';
