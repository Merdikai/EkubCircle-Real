export interface PaymentMethodBreakdown {
  method: string;
  count: number;
  totalAmount: number;
  percentage: number;
}

export interface CircleProgressAnalytics {
  circleId: number;
  name: string;
  category: string;
  status: string;
  completedRounds: number;
  totalRounds: number;
  completionPercent: number;
  totalPotValue: number;
}

export interface MonthlyVolume {
  label: string;
  contributions: number;
  payouts: number;
}

export interface AnalyticsOverview {
  totalCircles: number;
  activeCircles: number;
  formingCircles: number;
  completedCircles: number;
  totalContributed: number;
  totalPayoutsDisbursed: number;
  totalReceivedByUser: number;
  onTimePaymentRate: number;
  totalPaymentsRecorded: number;
  latePaymentsCount: number;
  walletBalance: number;
  paymentMethods: PaymentMethodBreakdown[];
  circleProgress: CircleProgressAnalytics[];
  monthlyVolume: MonthlyVolume[];
}
