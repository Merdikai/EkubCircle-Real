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
      letter-spacing: 0.2px;
      text-transform: capitalize;
      white-space: nowrap;
      line-height: 1.2;
      box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.25);
    }
    .badge-dot {
      width: 6px;
      height: 6px;
      border-radius: 50%;
      background-color: currentColor;
      box-shadow: 0 0 0 2px currentColor;
      opacity: 0.9;
      flex-shrink: 0;
    }
    .badge-forming, .badge-pending, .badge-draft, .badge-paused, .badge-late {
      background: var(--color-status-warning-bg);
      color: var(--color-status-warning);
      border: 1px solid var(--color-status-warning-border);
    }
    .badge-active {
      background: var(--color-primary-subtle);
      color: var(--color-primary);
      border: 1px solid var(--color-primary-border);
    }
    .badge-completed, .badge-paid, .badge-paidout, .badge-paid-out, .badge-accepted, .badge-success, .badge-verified {
      background: var(--color-emerald-bg);
      color: var(--color-emerald);
      border: 1px solid var(--color-emerald-border);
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
