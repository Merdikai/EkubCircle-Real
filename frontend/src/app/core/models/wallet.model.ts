export interface WalletTransaction {
  id: number;
  transactionType: 'Deposit' | 'Withdrawal' | 'Contribution' | 'Payout' | string;
  amount: number;
  balanceAfter: number;
  channel: string;
  category: string;
  title: string;
  referenceCode: string;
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
  transactions: WalletTransaction[];
}

export interface WalletActionRequest {
  amount: number;
  channel: string;
  notes?: string;
}
