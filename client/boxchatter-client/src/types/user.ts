export type RelationshipStatus =
  | 'Self'
  | 'None'
  | 'PendingSent'
  | 'PendingReceived'
  | 'Friends'
  | 'BlockedByMe';

export interface UserProfile {
  id: string;
  username: string;
  fullName: string;
  avatarUrl?: string | null;
  coverUrl?: string | null;
  bio?: string | null;
  isOnline: boolean;
  lastSeen?: string | null;
  friendsCount: number;
  mutualFriendsCount: number;
  relationshipStatus: RelationshipStatus;
  friendshipId?: string | null;
}

export interface UserSearchItem {
  id: string;
  username: string;
  fullName: string;
  avatarUrl?: string | null;
  bio?: string | null;
  isOnline: boolean;
  relationshipStatus: RelationshipStatus;
  friendshipId?: string | null;
  mutualFriendsCount: number;
}

export interface UpdateProfileRequest {
  fullName: string;
  bio?: string | null;
  avatarUrl?: string | null;
  avatarPublicId?: string | null;
  coverUrl?: string | null;
  coverPublicId?: string | null;
}
