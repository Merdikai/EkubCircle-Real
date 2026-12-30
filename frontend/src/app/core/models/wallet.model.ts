export interface WalletTransaction {
  id: number;
  transactionType: 'Deposit' | 'Withdrawal' | 'Contribution' | 'Payout' | string;
  amount: number;
  balanceAfter: number;
  channel: string;
  category: string;
  title: string;
  referenceCode: string;
  destinationAccount?: string | null;
  notes?: string | null;
  relatedCircleId?: number | null;
  createdAt: string;
}

export interface WalletSummary {
  balance: number;
  totalDeposited: number;
  totalWithdrawn: number;
  totalContributed: number;
  totalPayoutsReceived: number;
  totalRefunded?: number;
  totalFeesPaidOrEarned?: number;
  transactions: WalletTransaction[];
}

export interface WalletActionRequest {
  amount: number;
  channel: string;
  destinationAccount?: string;
  notes?: string;
}
