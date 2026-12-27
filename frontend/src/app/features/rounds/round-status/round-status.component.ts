import { Component, inject, signal, computed, input, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { CircleService, MemberService, RoundService, PaymentService, AuthService } from '../../../core/services';
import { Circle, CircleMember, CurrentRoundMember, Round } from '../../../core/models';
import { StatusBadgeComponent, EtbCurrencyPipe, EthiopianDatePipe, ToastService } from '../../../shared';
import { PayoutConfirmationModalComponent } from '../payout-confirmation-modal/payout-confirmation-modal.component';

@Component({
  selector: 'app-round-status',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule, StatusBadgeComponent, EtbCurrencyPipe, EthiopianDatePipe, PayoutConfirmationModalComponent],
  templateUrl: './round-status.component.html',
  styleUrls: ['./round-status.component.css']
})
export class RoundStatusComponent implements OnInit {
  circleId = input.required<string>();

  circleService = inject(CircleService);
  memberService = inject(MemberService);
  roundService = inject(RoundService);
  paymentService = inject(PaymentService);
  authService = inject(AuthService);
  toastService = inject(ToastService);

  circle = signal<Circle | null>(null);
  members = signal<CircleMember[]>([]);
  currentRound = signal<Round | null>(null);
  isLoading = signal<boolean>(true);

  // Merge real server payment state from currentRound.members (fixes paidThisRound always false bug!)
  roundMembers = computed<CurrentRoundMember[]>(() => {
    const r = this.currentRound();
    if (r?.members && r.members.length > 0) {
      return r.members;
    }
    return this.members().map(m => ({
      memberId: m.id,
      userId: m.userId,
      fullName: m.fullName ?? '',
      email: m.email ?? '',
      memberOrder: m.memberOrder,
      hasReceived: m.hasReceived,
      hasPaidThisRound: !!m.paidThisRound,
      isLate: false
    }));
  });

  // Record Payment Modal State
  isPaymentModalOpen = signal<boolean>(false);
  selectedMemberId = signal<number | null>(null);
  selectedPaymentMethod = signal<'Cash' | 'Wallet' | 'Telebirr' | 'Chapa' | 'CBEBirr'>('Telebirr');
  paymentNotes = signal<string>('');
  markAsLate = signal<boolean>(false);
  isSubmittingPayment = signal<boolean>(false);

  // Payout Modal State
  isPayoutModalOpen = signal<boolean>(false);
  isSubmittingPayout = signal<boolean>(false);
  isDrawingWinner = signal<boolean>(false);

  ngOnInit(): void {
    this.loadRoundData();
  }

  loadRoundData(): void {
    const id = parseInt(this.circleId(), 10);
    this.isLoading.set(true);

    this.circleService.getCircleById(id).subscribe({
      next: (c) => {
        this.circle.set(c);
        this.memberService.getCircleMembers(id).subscribe({
          next: (m) => this.members.set(m)
        });
        this.roundService.getCurrentRound(id).subscribe({
          next: (r) => {
            this.currentRound.set(r);
            this.isLoading.set(false);
          },
          error: () => this.isLoading.set(false)
        });
      },
      error: () => this.isLoading.set(false)
    });
  }

  canPayFor(m: CurrentRoundMember): boolean {
    if (m.hasPaidThisRound) return false;
    if (this.currentRound()?.status !== 'Open') return false;
    return this.authService.isOrganizerOf(this.circle()) ||
           this.authService.isAdmin() ||
           m.userId === this.authService.currentUser()?.id;
  }

  openPaymentModal(memberId?: number): void {
    const list = this.roundMembers();
    if (memberId) {
      this.selectedMemberId.set(memberId);
    } else if (this.authService.isOrganizerOf(this.circle()) || this.authService.isAdmin()) {
      const unpaid = list.find(m => !m.hasPaidThisRound);
      this.selectedMemberId.set(unpaid ? unpaid.memberId : (list[0]?.memberId ?? null));
    } else {
      const self = list.find(m => m.userId === this.authService.currentUser()?.id);
      this.selectedMemberId.set(self?.memberId ?? null);
    }
    this.isPaymentModalOpen.set(true);
  }

  closePaymentModal(): void {
    this.isPaymentModalOpen.set(false);
  }

  conductFairDraw(): void {
    const r = this.currentRound();
    if (!r) return;

    const roundId = r.roundId || r.id;
    if (!roundId) return;

    this.isDrawingWinner.set(true);
    this.roundService.drawWinner(roundId).subscribe({
      next: (res) => {
        this.isDrawingWinner.set(false);
        this.toastService.success('Fair Draw Completed!', res.message);
        this.loadRoundData();
      },
      error: (err) => {
        this.isDrawingWinner.set(false);
        this.toastService.error('Draw Blocked', err.error?.detail || err.error?.message || 'Could not conduct draw.');
      }
    });
  }

  submitPayment(): void {
    const r = this.currentRound();
    const c = this.circle();
    const memId = this.selectedMemberId();
    if (!r || !c || !memId) return;

    const roundId = r.roundId || r.id;
    if (!roundId) return;

    this.isSubmittingPayment.set(true);
    const chosenMethod = this.selectedPaymentMethod();

    this.paymentService.recordPayment({
      circleId: c.id,
      roundId: roundId,
      memberId: memId,
      circleMemberId: memId,
      amount: c.contributionAmount,
      paymentType: 'Normal',
      paymentMethod: chosenMethod,
      notes: this.paymentNotes().trim() || undefined,
      isLate: this.markAsLate()
    }).subscribe({
      next: (payment) => {
        this.isSubmittingPayment.set(false);
        this.isPaymentModalOpen.set(false);
        this.paymentNotes.set('');
        this.markAsLate.set(false);
        if (chosenMethod === 'Wallet') {
          this.authService.updateWalletBalance(-payment.amount);
        }
        const refText = payment.transactionReference ? ` (Ref: ${payment.transactionReference})` : '';
        this.toastService.success('Payment Recorded', `ETB ${payment.amount} recorded via ${payment.paymentMethod || chosenMethod}${refText}.`);
        this.loadRoundData();
      },
      error: (err) => {
        this.isSubmittingPayment.set(false);
        const errorDetail = err.error?.detail || err.error?.message || 'Payment failed or was duplicate.';
        this.toastService.error('Payment Error', errorDetail);
      }
    });
  }

  openPayoutModal(): void {
    this.isPayoutModalOpen.set(true);
  }

  closePayoutModal(): void {
    this.isPayoutModalOpen.set(false);
  }

  confirmPayout(): void {
    const r = this.currentRound();
    if (!r) return;

    const roundId = r.roundId || r.id;
    if (!roundId) return;

    this.isSubmittingPayout.set(true);

    this.roundService.payoutRound(roundId).subscribe({
      next: (res) => {
        this.isSubmittingPayout.set(false);
        this.isPayoutModalOpen.set(false);
        this.toastService.success('Payout Disbursed!', res.message);
        this.loadRoundData();
      },
      error: (err) => {
        this.isSubmittingPayout.set(false);
        this.toastService.error('Payout Blocked', err.error?.detail || err.error?.message || 'Cannot disburse pot until all members contribute.');
      }
    });
  }
}
