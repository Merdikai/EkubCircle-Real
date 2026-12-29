export interface CircleMessage {
  id: number;
  circleId: number;
  authorUserId: number;
  authorName: string;
  authorRole: string;
  authorAvatarUrl?: string | null;
  content: string;
  isAnnouncement: boolean;
  isPinned: boolean;
  pinnedAt?: string | null;
  updatedAt?: string | null;
  createdAt: string;
}

export interface PostCircleMessageRequest {
  content: string;
  isAnnouncement?: boolean;
  isPinned?: boolean;
}
