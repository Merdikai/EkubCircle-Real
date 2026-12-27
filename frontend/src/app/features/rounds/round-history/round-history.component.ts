import { Component, inject, signal, computed, input, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { CircleService, RoundService, PaymentService, LanguageService } from '../../../core/services';
import { Circle, Round, Payment } from '../../../core/models';
import { StatusBadgeComponent, EtbCurrencyPipe, EthiopianDatePipe, ToastService } from '../../../shared';

@Component({
  selector: 'app-round-history',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule, StatusBadgeComponent, EtbCurrencyPipe, EthiopianDatePipe],
  templateUrl: './round-history.component.html',
  styleUrls: ['./round-history.component.css']
})
export class RoundHistoryComponent implements OnInit {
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
  isExporting = signal<boolean>(false);

  selectedMonth = signal<string>('All Months');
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
    if (m === 'All Months') return this.payments();
    return this.payments().filter(p => {
      if (!p.paidAt) return false;
      const d = new Date(p.paidAt);
      return d.toLocaleDateString('en-US', { month: 'long', year: 'numeric' }) === m;
    });
  });

  ngOnInit(): void {
    this.loadHistory();
  }

  loadHistory(): void {
    const id = parseInt(this.circleId(), 10);
    this.isLoading.set(true);

    this.circleService.getCircleById(id).subscribe({
      next: (c) => this.circle.set(c)
    });

    this.roundService.getRounds(id).subscribe({
      next: (rList) => this.rounds.set(rList)
    });

    this.paymentService.getPayments({ circleId: id }).subscribe({
      next: (pList) => {
        this.payments.set(pList);
        this.isLoading.set(false);
      },
      error: () => this.isLoading.set(false)
    });
  }

  setTab(tab: 'contributions' | 'payouts'): void {
    this.selectedTab.set(tab);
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
        a.click();
        window.URL.revokeObjectURL(url);
        this.toastService.success('Export Complete', 'Payment ledger downloaded as CSV.');
      },
      error: () => {
        this.isExporting.set(false);
        this.toastService.error('Export Failed', 'Could not generate CSV export.');
      }
    });
  }
}
