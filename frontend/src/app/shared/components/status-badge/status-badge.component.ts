import { Component, input } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-status-badge',
  standalone: true,
  imports: [CommonModule],
  template: `
    <span class="badge" [ngClass]="badgeClass">
      <span class="badge-dot" aria-hidden="true"></span>
      {{ displayLabel }}
    </span>
  `,
  styles: [`
    .badge {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      padding: 4px 11px;
      border-radius: var(--radius-full);
      font-size: 11.5px;
      font-weight: 700;
      letter-spacing: 0.25px;
      text-transform: capitalize;
      white-space: nowrap;
    }
    .badge-dot {
      width: 6px;
      height: 6px;
      border-radius: 50%;
      background-color: currentColor;
    }
    .badge-forming, .badge-pending, .badge-draft, .badge-paused {
      background: var(--color-status-warning-bg);
      color: var(--color-status-warning);
      border: 1px solid var(--color-status-warning-border);
    }
    .badge-active {
      background: var(--color-primary-subtle);
      color: var(--color-primary);
      border: 1px solid var(--color-primary-border);
    }
    .badge-completed, .badge-paid, .badge-paidout, .badge-paid-out, .badge-accepted, .badge-success {
      background: var(--color-status-success-bg);
      color: var(--color-status-success);
      border: 1px solid var(--color-status-success-border);
    }
    .badge-open, .badge-drawn, .badge-info {
      background: var(--color-status-info-bg);
      color: var(--color-status-info);
      border: 1px solid var(--color-status-info-border);
    }
    .badge-unpaid, .badge-rejected, .badge-failed, .badge-cancelled, .badge-security {
      background: var(--color-status-danger-bg);
      color: var(--color-status-danger);
      border: 1px solid var(--color-status-danger-border);
    }
    .badge-closed {
      background: var(--color-surface-muted);
      color: var(--color-text-muted);
      border: 1px solid var(--color-border-strong);
    }
  `]
})
export class StatusBadgeComponent {
  status = input.required<string>();

  get badgeClass(): string {
    const s = (this.status() || '').toLowerCase().replace(/\s+/g, '-');
    return `badge-${s}`;
  }

  get displayLabel(): string {
    const raw = this.status() || '';
    if (raw === 'PaidOut') return 'Paid Out';
    return raw;
  }
}
