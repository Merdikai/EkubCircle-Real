import { Component, inject, signal, OnInit, HostListener } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { AuthService, WalletService, LanguageService } from '../../../core/services';
import { WalletSummary, WalletTransaction } from '../../../core/models';
import { extractApiError } from '../../../core/utils/api-error.util';
import { EtbCurrencyPipe, ToastService, EthiopianDatePipe, RelativeTimePipe } from '../../../shared';

@Component({
  selector: 'app-wallet-transactions',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule, EtbCurrencyPipe, EthiopianDatePipe, RelativeTimePipe],
  templateUrl: './wallet-transactions.component.html',
  styleUrls: ['./wallet-transactions.component.css']
})
export class WalletTransactionsComponent implements OnInit {
  authService = inject(AuthService);
  languageService = inject(LanguageService);
  private walletService = inject(WalletService);
  private toastService = inject(ToastService);

  summary = signal<WalletSummary | null>(null);
  transactions = signal<WalletTransaction[]>([]);
  isLoading = signal(true);
  activeFilter = signal<'All' | 'Deposit' | 'Withdrawal' | 'Contribution' | 'Payout'>('All');

  isDepositModalOpen = signal(false);
  isWithdrawModalOpen = signal(false);
  amountInput = signal<number>(1000);
  selectedChannel = signal<string>('Telebirr');
  notesInput = signal<string>('');
  isSubmitting = signal(false);

  channels = ['Telebirr', 'Chapa', 'CBEBirr', 'BankTransfer', 'Cash'];

  ngOnInit(): void {
    this.loadWallet();
  }

  loadWallet(): void {
    this.isLoading.set(true);
    this.walletService.getSummary(this.activeFilter()).subscribe({
      next: res => {
        this.summary.set(res);
        this.transactions.set(res.transactions);
        this.authService.setWalletBalance(res.balance);
        this.isLoading.set(false);
      },
      error: () => {
        this.isLoading.set(false);
        this.toastService.error('Wallet Error', 'Could not load wallet ledger.');
      }
    });
  }

  setFilter(f: 'All' | 'Deposit' | 'Withdrawal' | 'Contribution' | 'Payout'): void {
    this.activeFilter.set(f);
    this.loadWallet();
  }

  openDeposit(): void {
    this.amountInput.set(1000);
    this.selectedChannel.set('Telebirr');
    this.notesInput.set('');
    this.isDepositModalOpen.set(true);
  }

  openWithdraw(): void {
    this.amountInput.set(500);
    this.selectedChannel.set('BankTransfer');
    this.notesInput.set('');
    this.isWithdrawModalOpen.set(true);
  }

  closeModals(): void {
    this.isDepositModalOpen.set(false);
    this.isWithdrawModalOpen.set(false);
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    if ((this.isDepositModalOpen() || this.isWithdrawModalOpen()) && !this.isSubmitting()) {
      this.closeModals();
    }
  }

  confirmDeposit(): void {
    const amt = Number(this.amountInput());
    if (!amt || amt <= 0) {
      this.toastService.warning('Validation', 'Please enter a valid deposit amount greater than 0 ETB.');
      return;
    }
    this.isSubmitting.set(true);

    this.walletService.deposit({
      amount: amt,
      channel: this.selectedChannel(),
      notes: this.notesInput().trim() || undefined
    }).subscribe({
      next: tx => {
        this.isSubmitting.set(false);
        this.closeModals();
        this.toastService.success('Deposit Confirmed', `ETB ${amt.toLocaleString()} added via ${tx.channel} (Ref: ${tx.referenceCode}).`);
        this.loadWallet();
      },
      error: err => {
        this.isSubmitting.set(false);
        this.toastService.error('Deposit Failed', extractApiError(err, 'Could not process deposit.'));
      }
    });
  }

  confirmWithdraw(): void {
    const amt = Number(this.amountInput());
    const available = this.summary()?.balance ?? 0;
    if (!amt || amt <= 0) {
      this.toastService.warning('Validation', 'Please enter a valid withdrawal amount greater than 0 ETB.');
      return;
    }
    if (amt > available) {
      this.toastService.warning('Insufficient Balance', `You can withdraw up to ETB ${available.toLocaleString()}.`);
      return;
    }
    this.isSubmitting.set(true);

    this.walletService.withdraw({
      amount: amt,
      channel: this.selectedChannel(),
      notes: this.notesInput().trim() || undefined
    }).subscribe({
      next: tx => {
        this.isSubmitting.set(false);
        this.closeModals();
        this.toastService.success('Withdrawal Processed', `ETB ${amt.toLocaleString()} sent to ${tx.channel} (Ref: ${tx.referenceCode}).`);
        this.loadWallet();
      },
      error: err => {
        this.isSubmitting.set(false);
        this.toastService.error('Withdrawal Failed', extractApiError(err, 'Insufficient funds or server error.'));
      }
    });
  }
}
