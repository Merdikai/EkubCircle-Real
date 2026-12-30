import { Component, inject, signal, input, effect } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { CircleService } from '../../../core/services';
import { CircleSummary } from '../../../core/models';
import { extractApiError } from '../../../core/utils/api-error.util';
import { StatusBadgeComponent, EtbCurrencyPipe, EthiopianDatePipe, EkubIconComponent, CircleNavTabsComponent } from '../../../shared';

@Component({
  selector: 'app-circle-summary',
  standalone: true,
  imports: [CommonModule, RouterModule, StatusBadgeComponent, EtbCurrencyPipe, EthiopianDatePipe, EkubIconComponent, CircleNavTabsComponent],
  templateUrl: './circle-summary.component.html',
  styleUrls: ['./circle-summary.component.css']
})
export class CircleSummaryComponent {
  circleId = input.required<string>();

  private circleService = inject(CircleService);

  summary = signal<CircleSummary | null>(null);
  isLoading = signal<boolean>(true);
  errorMessage = signal<string>('');

  constructor() {
    effect(() => {
      const id = this.circleId();
      if (id) {
        this.loadSummary();
      }
    });
  }

  loadSummary(): void {
    const id = parseInt(this.circleId(), 10);
    if (!id) return;
    this.isLoading.set(true);
    this.errorMessage.set('');

    this.circleService.getCircleSummary(id).subscribe({
      next: (data) => {
        this.summary.set(data);
        this.isLoading.set(false);
      },
      error: (err) => {
        this.summary.set(null);
        this.errorMessage.set(extractApiError(err, 'Could not load circle audit report.'));
        this.isLoading.set(false);
      }
    });
  }

  printReport(): void {
    window.print();
  }
}
