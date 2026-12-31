import { Component, input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { EkubIconComponent } from '../icon/ekub-icon.component';

@Component({
  selector: 'app-circle-nav-tabs',
  standalone: true,
  imports: [CommonModule, RouterModule, EkubIconComponent],
  template: `
    <nav class="circle-tabs-bar no-print" aria-label="Circle sections">
      <a [routerLink]="['/circles', circleId()]" routerLinkActive="active" [routerLinkActiveOptions]="{ exact: true }" class="c-tab">
        <app-ekub-icon name="home" [size]="15"></app-ekub-icon>
        <span>Overview</span>
      </a>
      <a [routerLink]="['/circles', circleId(), 'members']" routerLinkActive="active" class="c-tab">
        <app-ekub-icon name="users" [size]="15"></app-ekub-icon>
        <span>Members</span>
      </a>
      <a [routerLink]="['/circles', circleId(), 'round']" routerLinkActive="active" class="c-tab">
        <app-ekub-icon name="credit-card" [size]="15"></app-ekub-icon>
        <span>Active Round</span>
      </a>
      <a [routerLink]="['/circles', circleId(), 'history']" routerLinkActive="active" class="c-tab">
        <app-ekub-icon name="clock" [size]="15"></app-ekub-icon>
        <span>History</span>
      </a>
      <a [routerLink]="['/circles', circleId(), 'summary']" routerLinkActive="active" class="c-tab">
        <app-ekub-icon name="shield" [size]="15"></app-ekub-icon>
        <span>Audit Report</span>
      </a>
    </nav>
  `,
  styles: [`
    .circle-tabs-bar {
      display: flex;
      gap: 6px;
      overflow-x: auto;
      padding: 6px;
      background: var(--color-surface-glass);
      backdrop-filter: blur(12px);
      -webkit-backdrop-filter: blur(12px);
      border: 1px solid var(--color-border-subtle);
      border-radius: var(--radius-xl);
      box-shadow: var(--shadow-sm), inset 0 1px 0 rgba(255, 255, 255, 0.5);
      -webkit-overflow-scrolling: touch;
    }
    .c-tab {
      display: inline-flex;
      align-items: center;
      gap: 7px;
      padding: 9px 15px;
      border-radius: var(--radius-lg);
      font-size: 13px;
      font-weight: 600;
      color: var(--color-text-muted);
      white-space: nowrap;
      transition: all 0.18s var(--ease-out-snappy);
    }
    .c-tab:hover {
      background: var(--color-surface-muted);
      color: var(--color-text-main);
    }
    .c-tab.active {
      background: var(--gradient-hero);
      color: #ffffff;
      font-weight: 700;
      box-shadow: var(--shadow-btn-primary);
    }
  `]
})
export class CircleNavTabsComponent {
  circleId = input.required<string | number>();
}
