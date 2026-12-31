import { Component, inject, signal, computed, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { AuthService, CircleService, RoundService, PaymentService } from '../../core/services';
import { Circle, CurrentRound, CurrentRoundMember } from '../../core/models';
import { extractApiError } from '../../core/utils/api-error.util';
import { EtbCurrencyPipe, EthiopianDatePipe, StatusBadgeComponent, ToastService, EkubIconComponent, ProgressRingComponent } from '../../shared';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, EtbCurrencyPipe, EthiopianDatePipe, StatusBadgeComponent, EkubIconComponent, ProgressRingComponent],
  templateUrl: './dashboard.component.html',
  styleUrls: ['./dashboard.component.css']
})
export class DashboardComponent implements OnInit {
  authService = inject(AuthService);
  private circleService = inject(CircleService);
  private roundService = inject(RoundService);
  private paymentService = inject(PaymentService);
  private toastService = inject(ToastService);

  circles = signal<Circle[]>([]);
  selectedCircle = signal<Circle | null>(null);
  currentRound = signal<CurrentRound | null>(null);
  isLoading = signal<boolean>(true);
  loadError = signal<string | null>(null);
  isPaying = signal<boolean>(false);
  selectedPayMethod = signal<'Wallet' | 'Telebirr' | 'Chapa' | 'CBEBirr' | 'Cash'>('Wallet');
  quickPayRef = signal<string>('');

  // Active circle list
  activeCircles = computed(() => this.circles().filter(c => c.status === 'Active'));
  formingCircles = computed(() => this.circles().filter(c => c.status === 'Forming'));

  // Current user's member record in the active round
  currentUserMember = computed<CurrentRoundMember | null>(() => {
    const round = this.currentRound();
    const user = this.authService.currentUser();
    if (!round?.members || !user) return null;
    return round.members.find(m => m.userId === user.id || m.email.toLowerCase() === user.email.toLowerCase()) ?? null;
  });

  // Has current user contributed (verified) for this round?
  hasCurrentUserPaid = computed<boolean>(() => {
    const m = this.currentUserMember();
    return m?.hasPaidThisRound ?? false;
  });

  // Is current user's external payment waiting for organizer verification?
  isCurrentUserPending = computed<boolean>(() => {
    const m = this.currentUserMember();
    return !m?.hasPaidThisRound && (m?.paymentStatus ?? '').toLowerCase() === 'pending';
  });

  // Has current user received their pot payout?
  hasCurrentUserReceived = computed<boolean>(() => {
    const m = this.currentUserMember();
    return m?.hasReceived ?? false;
  });

  // Total saved metric across all circles
  totalSavedAcrossCircles = computed(() => {
    return this.circles().reduce((sum, c) => sum + (c.totalSaved ?? (c.contributionAmount * (c.memberCount ?? 1))), 0);
  });

  // Active round pot completion %
  potCompletionPercent = computed(() => {
    const r = this.currentRound();
    if (!r) return 0;
    const pot = r.currentPotAmount ?? r.potAmount ?? 0;
    const target = r.targetPotAmount ?? 0;
    if (target <= 0) {
      const total = r.totalMembers ?? 0;
      const paid = r.paidCount ?? 0;
      return total > 0 ? Math.round((paid / total) * 100) : 0;
    }
    return Math.min(100, Math.round((pot / target) * 100));
  });

  todayIso = new Date().toISOString();

  ngOnInit(): void {
    this.authService.refreshCurrentUser().subscribe({ error: () => {} });
    this.loadDashboardData();
  }

  loadDashboardData(): void {
    this.isLoading.set(true);
    this.loadError.set(null);
    this.circleService.getCircles().subscribe({
      next: (list) => {
        this.circles.set(list);
        
        // Prefer an active circle, or fallback to first circle
        const active = list.find(c => c.status === 'Active') || list[0] || null;
        this.selectedCircle.set(active);

        if (active && active.status === 'Active') {
          this.loadRoundForCircle(active.id);
        } else {
          this.currentRound.set(null);
          this.isLoading.set(false);
        }
      },
      error: (err) => {
        this.loadError.set(extractApiError(err, 'Unable to load your Ekub dashboard right now.'));
        this.isLoading.set(false);
      }
    });
  }

  loadRoundForCircle(circleId: number): void {
    this.roundService.getCurrentRound(circleId).subscribe({
      next: (r) => {
        this.currentRound.set(r);
        this.isLoading.set(false);
      },
      error: (err) => {
        this.currentRound.set(null);
        this.toastService.error('Round Unavailable', extractApiError(err, 'Could not load current round details.'));
        this.isLoading.set(false);
      }
    });
  }

  onSelectCircle(circle: Circle): void {
    this.selectedCircle.set(circle);
    if (circle.status === 'Active') {
      this.loadRoundForCircle(circle.id);
    } else {
      this.currentRound.set(null);
    }
  }

  // Quick One-Click Pay for the Logged-In Member
  payMyContribution(): void {
    const c = this.selectedCircle();
    const r = this.currentRound();
    const m = this.currentUserMember();

    if (!c || !r || !m) {
      this.toastService.warning('Action Blocked', 'You must be a registered member of this active round to contribute.');
      return;
    }

    if (m.hasPaidThisRound) {
      this.toastService.info('Already Paid', 'You have already paid your contribution for this round.');
      return;
    }

    if ((m.paymentStatus ?? '').toLowerCase() === 'pending') {
      this.toastService.info('Pending Verification', 'Your contribution receipt is awaiting organizer verification.');
      return;
    }

    const method = this.selectedPayMethod();
    const externalRef = this.quickPayRef().trim();
    if (method !== 'Wallet' && method !== 'Cash' && externalRef.length < 4) {
      this.toastService.warning('Reference Required', `Enter your ${method} transaction reference for organizer verification.`);
      return;
    }

    this.isPaying.set(true);
    const roundId = r.roundId || r.id || 0;

    this.paymentService.recordPayment({
      circleId: c.id,
      roundId: roundId,
      memberId: m.memberId,
      circleMemberId: m.memberId,
      amount: c.contributionAmount,
      paymentType: 'Normal',
      paymentMethod: method,
      notes: method !== 'Wallet' && externalRef ? `Ref: ${externalRef}` : undefined
    }).subscribe({
      next: (res) => {
        this.isPaying.set(false);
        this.quickPayRef.set('');
        if (method === 'Wallet') {
          this.authService.updateWalletBalance(-(res.amount + (res.penaltyAmount ?? 0)));
        }
        const ref = res.transactionReference ? ` (Ref: ${res.transactionReference})` : '';
        if (method === 'Wallet') {
          this.toastService.success('Contribution Confirmed', `ETB ${res.amount} deducted from Wallet for Round #${r.roundNumber}${ref}.`);
        } else {
          this.toastService.success('Submitted for Verification', `ETB ${res.amount} via ${method} submitted for Round #${r.roundNumber}${ref}.`);
        }
        this.loadRoundForCircle(c.id);
      },
      error: (err) => {
        this.isPaying.set(false);
        this.toastService.error('Payment Error', extractApiError(err, 'Could not record payment.'));
      }
    });
  }

  getGreeting(): string {
    const hour = new Date().getHours();
    if (hour < 12) return 'Good morning';
    if (hour < 18) return 'Good afternoon';
    return 'Good evening';
  }
}
