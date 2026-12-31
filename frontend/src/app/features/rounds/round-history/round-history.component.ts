import { Component, inject, signal, computed, input, effect } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { CircleService, RoundService, PaymentService, LanguageService } from '../../../core/services';
import { Circle, Round, Payment } from '../../../core/models';
import { extractApiError } from '../../../core/utils/api-error.util';
import { StatusBadgeComponent, EtbCurrencyPipe, EthiopianDatePipe, ToastService, EkubIconComponent, CircleNavTabsComponent } from '../../../shared';

@Component({
  selector: 'app-round-history',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule, StatusBadgeComponent, EtbCurrencyPipe, EthiopianDatePipe, EkubIconComponent, CircleNavTabsComponent],
  templateUrl: './round-history.component.html',
  styleUrls: ['./round-history.component.css']
})
export class RoundHistoryComponent {
  circleId = input.required<string>();

  private circleService = inject(CircleService);
  private roundService = inject(RoundService);
  private paymentService = inject(PaymentService);
  private toastService = inject(ToastService);
  languageService = inject(LanguageService);

  circle = signal<Circle | null>(null);
  rounds = signal<Round[]>([]);
  payments = signal<Payment[]>([]);
  isLoading = signal<boolean>(true);
  loadError = signal<string | null>(null);
  isExporting = signal<boolean>(false);

  selectedMonth = signal<string>('All Months');
  searchQuery = signal<string>('');
  selectedTab = signal<'contributions' | 'payouts'>('contributions');

  monthsList = computed<string[]>(() => {
    const set = new Set<string>();
    for (const p of this.payments()) {
      if (p.paidAt) {
        const d = new Date(p.paidAt);
        if (!isNaN(d.getTime())) {
          set.add(d.toLocaleDateString('en-US', { month: 'long', year: 'numeric' }));
        }
      }
    }
    return ['All Months', ...Array.from(set)];
  });

  filteredPayments = computed<Payment[]>(() => {
    const m = this.selectedMonth();
    const q = this.searchQuery().trim().toLowerCase();
    return this.payments().filter(p => {
      const monthOk = m === 'All Months' || (!!p.paidAt && new Date(p.paidAt).toLocaleDateString('en-US', { month: 'long', year: 'numeric' }) === m);
      const searchOk = !q ||
        (p.memberName ?? '').toLowerCase().includes(q) ||
        (p.paymentMethod ?? '').toLowerCase().includes(q) ||
        (p.transactionReference ?? '').toLowerCase().includes(q) ||
        (p.notes ?? '').toLowerCase().includes(q);
      return monthOk && searchOk;
    });
  });

  filteredPaymentsTotal = computed<number>(() =>
    this.filteredPayments()
      .filter(p => (p.status || '').toLowerCase() === 'paid' || (p.status || '').toLowerCase() === 'completed')
      .reduce((sum, p) => sum + (p.amount || 0), 0)
  );

  paidOutRoundsCount = computed<number>(() =>
    this.rounds().filter(r => r.status === 'PaidOut' || r.status === 'Paid Out').length
  );

  constructor() {
    effect(() => {
      const id = this.circleId();
      if (id) {
        this.loadHistory();
      }
    });
  }

  loadHistory(): void {
    const id = parseInt(this.circleId(), 10);
    if (!id) return;
    this.isLoading.set(true);
    this.loadError.set(null);

    this.circleService.getCircleById(id).subscribe({
      next: (c) => this.circle.set(c),
      error: () => {}
    });

    this.roundService.getRounds(id).subscribe({
      next: (rList) => this.rounds.set(rList),
      error: (err) => this.toastService.error('Error', extractApiError(err, 'Could not load rounds history.'))
    });

    this.paymentService.getPayments({ circleId: id }).subscribe({
      next: (pList) => {
        this.payments.set(pList);
        this.isLoading.set(false);
      },
      error: (err) => {
        this.loadError.set(extractApiError(err, 'Could not load contribution history.'));
        this.isLoading.set(false);
      }
    });
  }

  printHistory(): void {
    window.print();
  }

  isSafeReceiptUrl(url?: string | null): boolean {
    return !!url && /^https?:\/\//i.test(url.trim());
  }

  setTab(tab: 'contributions' | 'payouts'): void {
    this.selectedTab.set(tab);
  }

  getInitials(name?: string | null): string {
    if (!name?.trim()) return 'M';
    const parts = name.trim().split(/\s+/);
    return parts.length >= 2
      ? (parts[0][0] + parts[parts.length - 1][0]).toUpperCase()
      : parts[0].slice(0, 2).toUpperCase();
  }

  exportCsv(): void {
    const id = parseInt(this.circleId(), 10);
    this.isExporting.set(true);
    this.paymentService.exportPaymentsCsv(id).subscribe({
      next: blob => {
        this.isExporting.set(false);
        const url = window.URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = `ekub-circle-${id}-payments.csv`;
        document.body.appendChild(a);
        a.click();
        a.remove();
        setTimeout(() => window.URL.revokeObjectURL(url), 1000);
        this.toastService.success('Export Complete', 'Payment ledger downloaded as CSV.');
      },
      error: (err) => {
        this.isExporting.set(false);
        this.toastService.error('Export Failed', extractApiError(err, 'Could not generate CSV export.'));
      }
    });
  }
}
