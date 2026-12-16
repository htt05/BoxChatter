export interface UserSummary {
  id: string;
  username: string;
  email: string;
  fullName: string;
  avatarUrl?: string | null;
  coverUrl?: string | null;
  bio?: string | null;
  isOnline: boolean;
  lastSeen?: string | null;
  createdAt: string;
}

export interface AuthResponse {
  accessToken: string;
  refreshToken?: string | null;
  expiresAt: string;
  user: UserSummary;
}

export interface LoginRequest {
  identifier: string;
  password: string;
}

export interface RegisterRequest {
  username: string;
  email: string;
  password: string;
  fullName: string;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
  confirmNewPassword: string;
}
