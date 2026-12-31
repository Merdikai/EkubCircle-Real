import { Component, inject, signal, computed, input, effect, HostListener } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { CircleService, MemberService, RoundService, PaymentService, AuthService } from '../../../core/services';
import { Circle, CircleMember, CurrentRoundMember, Round } from '../../../core/models';
import { extractApiError } from '../../../core/utils/api-error.util';
import { StatusBadgeComponent, EtbCurrencyPipe, EthiopianDatePipe, ToastService, ConfirmationModalComponent, EkubIconComponent, CircleNavTabsComponent, ProgressRingComponent } from '../../../shared';
import { PayoutConfirmationModalComponent } from '../payout-confirmation-modal/payout-confirmation-modal.component';

@Component({
  selector: 'app-round-status',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule, StatusBadgeComponent, EtbCurrencyPipe, EthiopianDatePipe, ConfirmationModalComponent, PayoutConfirmationModalComponent, EkubIconComponent, CircleNavTabsComponent, ProgressRingComponent],
  templateUrl: './round-status.component.html',
  styleUrls: ['./round-status.component.css']
})
export class RoundStatusComponent {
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
  loadError = signal<string | null>(null);
  verifyingPaymentIds = signal<Set<number>>(new Set());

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

  paidPercent = computed(() => {
    const r = this.currentRound();
    if (!r) return 0;
    const total = r.totalMembersCount ?? 0;
    if (total <= 0) return 0;
    return Math.min(100, Math.round(((r.paidMembersCount ?? 0) / total) * 100));
  });

  isOrganizer = computed(() =>
    this.authService.isOrganizerOf(this.circle())
  );

  selectableMembers = computed(() => {
    const list = this.roundMembers();
    if (this.isOrganizer()) return list;
    const myId = this.authService.currentUser()?.id;
    return list.filter(m => m.userId === myId);
  });

  canOpenTopPaymentButton = computed(() => {
    const r = this.currentRound();
    if (!r || r.status !== 'Open') return false;
    const c = this.circle();
    if (c && (c.status === 'Paused' || c.status === 'Cancelled')) return false;
    if (this.isOrganizer()) return true;
    const myId = this.authService.currentUser()?.id;
    const mine = this.roundMembers().find(m => m.userId === myId);
    return !!mine && !mine.hasPaidThisRound && mine.paymentStatus !== 'Pending';
  });

  // Record Payment Modal State
  isPaymentModalOpen = signal<boolean>(false);
  selectedMemberId = signal<number | null>(null);
  selectedPaymentMethod = signal<'Cash' | 'Wallet' | 'Telebirr' | 'Chapa' | 'CBEBirr'>('Telebirr');
  externalRef = signal<string>('');
  paymentNotes = signal<string>('');
  receiptUrl = signal<string>('');
  markAsLate = signal<boolean>(false);
  isSubmittingPayment = signal<boolean>(false);

  // Reject Payment Modal State
  memberToReject = signal<CurrentRoundMember | null>(null);
  rejectionReason = signal<string>('');
  isRejectingPayment = signal<boolean>(false);

  // Payout & Fair Draw Modal States
  isPayoutModalOpen = signal<boolean>(false);
  isSubmittingPayout = signal<boolean>(false);
  isConfirmingReceipt = signal<boolean>(false);
  isDrawModalOpen = signal<boolean>(false);
  isDrawingWinner = signal<boolean>(false);

  isCurrentUserReceiver = computed(() => {
    const r = this.currentRound();
    const myId = this.authService.currentUser()?.id;
    if (!r || !myId) return false;
    const receiver = this.roundMembers().find(m => m.memberId === r.receiverMemberId);
    return !!receiver && receiver.userId === myId;
  });

  canConfirmPayoutReceipt = computed(() => {
    const r = this.currentRound();
    if (!r) return false;
    const isPaidOut = r.status === 'PaidOut' || r.status === 'Paid Out';
    return isPaidOut && !r.winnerConfirmedAt && this.isCurrentUserReceiver();
  });

  constructor() {
    effect(() => {
      const id = this.circleId();
      if (id) {
        this.loadRoundData();
      }
    });
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    if (this.isPaymentModalOpen() && !this.isSubmittingPayment()) {
      this.closePaymentModal();
    }
  }

  loadRoundData(): void {
    const id = parseInt(this.circleId(), 10);
    if (!id) return;
    this.isLoading.set(true);
    this.loadError.set(null);

    this.circleService.getCircleById(id).subscribe({
      next: (c) => {
        this.circle.set(c);
        this.memberService.getCircleMembers(id).subscribe({
          next: (m) => this.members.set(m),
          error: () => {}
        });
        this.roundService.getCurrentRound(id).subscribe({
          next: (r) => {
            this.currentRound.set(r);
            this.isLoading.set(false);
          },
          error: (err) => {
            this.currentRound.set(null);
            if (err?.status !== 404) {
              this.loadError.set(extractApiError(err, 'Could not load current round details.'));
            }
            this.isLoading.set(false);
          }
        });
      },
      error: (err) => {
        this.circle.set(null);
        this.loadError.set(extractApiError(err, 'Could not load circle round.'));
        this.isLoading.set(false);
      }
    });
  }

  canPayFor(m: CurrentRoundMember): boolean {
    if (m.hasPaidThisRound || m.paymentStatus === 'Pending') return false;
    if (this.currentRound()?.status !== 'Open') return false;
    const c = this.circle();
    if (c && (c.status === 'Paused' || c.status === 'Cancelled')) return false;
    return this.isOrganizer() || m.userId === this.authService.currentUser()?.id;
  }

  isSafeReceiptUrl(url?: string | null): boolean {
    return !!url && /^https?:\/\//i.test(url.trim());
  }

  isVerifying(paymentId?: number | null): boolean {
    return !!paymentId && this.verifyingPaymentIds().has(paymentId);
  }

  isSelfSelectedMember(): boolean {
    const selId = this.selectedMemberId();
    const m = this.roundMembers().find(x => x.memberId === selId);
    return !!m && m.userId === this.authService.currentUser()?.id;
  }

  onSelectedMemberChange(memberId: number): void {
    this.selectedMemberId.set(memberId);
    if (!this.isSelfSelectedMember() && this.selectedPaymentMethod() === 'Wallet') {
      this.selectedPaymentMethod.set('Telebirr');
    }
  }

  openPaymentModal(memberId?: number): void {
    this.externalRef.set('');
    this.paymentNotes.set('');
    this.receiptUrl.set('');
    this.markAsLate.set(false);
    const list = this.roundMembers();
    if (memberId) {
      this.selectedMemberId.set(memberId);
    } else if (this.isOrganizer()) {
      const unpaid = list.find(m => !m.hasPaidThisRound && m.paymentStatus !== 'Pending');
      this.selectedMemberId.set(unpaid ? unpaid.memberId : (list[0]?.memberId ?? null));
    } else {
      const self = list.find(m => m.userId === this.authService.currentUser()?.id);
      this.selectedMemberId.set(self?.memberId ?? null);
    }
    // Never default organizer paying another member to Wallet (server forbids it)
    if (!this.isSelfSelectedMember() && this.selectedPaymentMethod() === 'Wallet') {
      this.selectedPaymentMethod.set('Telebirr');
    }
    this.isPaymentModalOpen.set(true);
  }

  closePaymentModal(): void {
    if (!this.isSubmittingPayment()) {
      this.isPaymentModalOpen.set(false);
    }
  }

  promptFairDraw(): void {
    this.isDrawModalOpen.set(true);
  }

  confirmFairDraw(): void {
    const r = this.currentRound();
    if (!r) return;

    const roundId = r.roundId || r.id;
    if (!roundId) return;

    this.isDrawingWinner.set(true);
    this.roundService.drawWinner(roundId).subscribe({
      next: (res) => {
        this.isDrawingWinner.set(false);
        this.isDrawModalOpen.set(false);
        this.toastService.success('Fair Draw Completed!', res.message);
        this.loadRoundData();
      },
      error: (err) => {
        this.isDrawingWinner.set(false);
        this.isDrawModalOpen.set(false);
        this.toastService.error('Draw Blocked', extractApiError(err, 'Could not conduct draw.'));
      }
    });
  }

  verifyMemberPayment(m: CurrentRoundMember): void {
    const pid = m.paymentId;
    if (!pid) return;
    this.verifyingPaymentIds.update(set => new Set(set).add(pid));
    this.paymentService.verifyPayment(pid).subscribe({
      next: () => {
        this.verifyingPaymentIds.update(set => {
          const next = new Set(set);
          next.delete(pid);
          return next;
        });
        this.toastService.success('Payment Verified', `${m.fullName}'s contribution is now confirmed.`);
        this.loadRoundData();
      },
      error: (err) => {
        this.verifyingPaymentIds.update(set => {
          const next = new Set(set);
          next.delete(pid);
          return next;
        });
        this.toastService.error('Verification Failed', extractApiError(err, 'Could not verify payment.'));
      }
    });
  }

  rejectMemberPayment(m: CurrentRoundMember): void {
    if (!m.paymentId) return;
    this.memberToReject.set(m);
    this.rejectionReason.set('Reference could not be verified.');
  }

  confirmRejectPayment(): void {
    const m = this.memberToReject();
    if (!m?.paymentId) return;
    this.isRejectingPayment.set(true);
    const reason = this.rejectionReason().trim() || 'Reference could not be verified.';
    this.paymentService.rejectPayment(m.paymentId, reason).subscribe({
      next: () => {
        this.isRejectingPayment.set(false);
        this.memberToReject.set(null);
        this.toastService.info('Payment Rejected', `${m.fullName} has been notified to resubmit.`);
        this.loadRoundData();
      },
      error: (err) => {
        this.isRejectingPayment.set(false);
        this.toastService.error('Rejection Failed', extractApiError(err, 'Could not reject payment.'));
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

    const paidMember = this.roundMembers().find(m => m.memberId === memId);
    this.isSubmittingPayment.set(true);
    const chosenMethod = this.selectedPaymentMethod();

    const extRef = chosenMethod !== 'Wallet' ? this.externalRef().trim() : '';
    const extraNote = this.paymentNotes().trim();
    const combinedNotes = [extRef ? `Ref: ${extRef}` : '', extraNote].filter(Boolean).join(' — ') || undefined;

    this.paymentService.recordPayment({
      circleId: c.id,
      roundId: roundId,
      memberId: memId,
      circleMemberId: memId,
      amount: c.contributionAmount,
      paymentType: 'Normal',
      paymentMethod: chosenMethod,
      notes: combinedNotes,
      receiptUrl: this.receiptUrl().trim() || undefined,
      isLate: this.isOrganizer() ? this.markAsLate() : false
    }).subscribe({
      next: (payment) => {
        this.isSubmittingPayment.set(false);
        this.isPaymentModalOpen.set(false);
        this.externalRef.set('');
        this.paymentNotes.set('');
        this.receiptUrl.set('');
        this.markAsLate.set(false);
        // Only deduct current user's wallet balance when paying for SELF
        if (chosenMethod === 'Wallet' && paidMember?.userId === this.authService.currentUser()?.id) {
          this.authService.updateWalletBalance(-(payment.amount + (payment.penaltyAmount ?? 0)));
        }
        const refText = payment.transactionReference ? ` (Ref: ${payment.transactionReference})` : '';
        const pendingMsg = payment.status === 'Pending'
          ? ' Submitted for organizer verification.'
          : '';
        this.toastService.success(
          payment.status === 'Pending' ? 'Payment Submitted' : 'Payment Recorded',
          `ETB ${payment.amount} via ${payment.paymentMethod || chosenMethod}${refText}.${pendingMsg}`
        );
        this.loadRoundData();
      },
      error: (err) => {
        this.isSubmittingPayment.set(false);
        this.toastService.error('Payment Error', extractApiError(err, 'Payment failed or was duplicate.'));
      }
    });
  }

  confirmPayoutReceipt(): void {
    const r = this.currentRound();
    const roundId = r?.roundId || r?.id;
    if (!roundId) return;
    this.isConfirmingReceipt.set(true);
    this.roundService.confirmPayoutReceipt(roundId).subscribe({
      next: (res) => {
        this.isConfirmingReceipt.set(false);
        this.toastService.success('Receipt Confirmed!', res.message || 'Thank you for confirming payout receipt.');
        this.loadRoundData();
      },
      error: (err) => {
        this.isConfirmingReceipt.set(false);
        this.toastService.error('Confirmation Failed', extractApiError(err, 'Could not confirm payout receipt.'));
      }
    });
  }

  getInitials(name?: string | null): string {
    if (!name?.trim()) return 'R';
    const parts = name.trim().split(/\s+/);
    return parts.length >= 2
      ? (parts[0][0] + parts[parts.length - 1][0]).toUpperCase()
      : parts[0].slice(0, 2).toUpperCase();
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
        this.toastService.error('Payout Blocked', extractApiError(err, 'Cannot disburse pot until all members have verified Paid contributions.'));
      }
    });
  }
}
