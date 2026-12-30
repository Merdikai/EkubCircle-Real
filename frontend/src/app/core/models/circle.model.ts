import { CircleMember } from './member.model';

export type CircleStatus = 'Draft' | 'Forming' | 'Active' | 'Paused' | 'Completed' | 'Cancelled';

export interface Circle {
  id: number;
  name: string;
  description?: string | null;
  category?: string;
  isPublic?: boolean;
  inviteCode?: string | null;
  gracePeriodHours?: number;
  lateFeePercent?: number;
  organizerFeePercent?: number;
  meetingLocation?: string | null;
  rules?: string | null;
  contributionAmount: number; // In ETB / Birr
  meetingLabel: string; // e.g. "Weekly", "Monthly", descriptive label only
  status: CircleStatus;
  createdByUserId: number;
  createdByUserName?: string;
  createdAt: string;
  startedAt?: string | null;
  pausedAt?: string | null;
  cancelledAt?: string | null;
  completedAt?: string | null;
  maxMembers?: number;
  isCurrentUserMember?: boolean;
  hasPendingJoinRequest?: boolean;
  
  // Computed / UI metadata fields
  memberCount?: number;
  targetAmount?: number;
  totalSaved?: number;
  totalRounds?: number;
  currentRoundNumber?: number;
  nextDueDate?: string | null;
  nextContributionDays?: number;
  bannerImage?: string;
  accentColor?: 'burgundy' | 'blue' | 'charcoal';
  members?: CircleMember[];
}

export interface CreateCircleRequest {
  name: string;
  description?: string;
  category?: string;
  isPublic?: boolean;
  maxMembers?: number;
  gracePeriodHours?: number;
  lateFeePercent?: number;
  organizerFeePercent?: number;
  meetingLocation?: string;
  rules?: string;
  contributionAmount: number;
  meetingLabel: string;
}

export interface StartCircleResponse {
  id?: number;
  circleId?: number;
  name?: string;
  status: CircleStatus;
  startedAt?: string;
  totalRounds?: number;
  message?: string;
}

export interface CircleSummaryRound {
  roundNumber: number;
  status: string;
  receiverName: string;
  potAmount: number;
  paidOutAt?: string | null;
}

export interface CircleSummaryMember {
  memberId: number;
  fullName: string;
  email: string;
  memberOrder: number;
  hasReceived: boolean;
  totalContributionsPaid: number;
}

export interface CircleSummary {
  circleId: number;
  name: string;
  status: string;
  contributionAmount: number;
  meetingLabel: string;
  totalMembers: number;
  totalRounds: number;
  completedRoundsCount: number;
  totalPotDisbursed: number;
  createdAt: string;
  startedAt?: string | null;
  completedAt?: string | null;
  rounds: CircleSummaryRound[];
  members: CircleSummaryMember[];
}
