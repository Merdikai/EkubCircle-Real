export type PaymentStatus = 'Paid' | 'Completed' | 'Pending' | 'Failed' | 'Rejected';
export type PaymentType = 'Normal' | 'Extra' | 'Contribution' | 'Payout';

export interface Payment {
  id: number;
  roundId: number;
  roundNumber?: number;
  memberId?: number;
  circleMemberId?: number;
  memberName: string;
  amount: number;
  penaltyAmount?: number;
  paymentType: PaymentType | string;
  chanceCount?: number;
  status: PaymentStatus | string;
  paymentMethod?: string;
  transactionReference?: string | null;
  receiptUrl?: string | null;
  notes?: string | null;
  rejectionReason?: string | null;
  isLate?: boolean;
  paidAt: string;
  verifiedByUserId?: number | null;
  verifiedAt?: string | null;
  
  // UI helpers
  memberAvatar?: string;
  circleName?: string;
}

export interface RecordPaymentRequest {
  circleId?: number;
  roundId: number;
  memberId?: number;
  circleMemberId?: number;
  amount: number;
  paymentType?: PaymentType | string;
  paymentMethod?: string;
  notes?: string;
  receiptUrl?: string;
  isLate?: boolean;
}

export interface PaymentHistoryFilter {
  circleId?: number;
  roundId?: number;
  month?: string;
  status?: PaymentStatus;
}
