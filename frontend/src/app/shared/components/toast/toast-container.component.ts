import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ToastService, ToastMessage } from './toast.service';

@Component({
  selector: 'app-toast-container',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="toast-container" aria-live="polite">
      @for (t of toastService.toasts(); track t.id) {
        <div class="toast-item" [ngClass]="'toast-' + t.type" [attr.role]="t.type === 'error' ? 'alert' : 'status'" [attr.aria-live]="t.type === 'error' ? 'assertive' : 'polite'">
          <div class="toast-icon">
            @switch (t.type) {
              @case ('success') {
                <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2.5">
                  <polyline points="20 6 9 17 4 12"/>
                </svg>
              }
              @case ('error') {
                <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2.5">
                  <circle cx="12" cy="12" r="10"/>
                  <line x1="12" y1="8" x2="12" y2="12"/>
                  <line x1="12" y1="16" x2="12.01" y2="16"/>
                </svg>
              }
              @case ('warning') {
                <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2.5">
                  <path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z"/>
                  <line x1="12" y1="9" x2="12" y2="13"/>
                  <line x1="12" y1="17" x2="12.01" y2="17"/>
                </svg>
              }
              @default {
                <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2.5">
                  <circle cx="12" cy="12" r="10"/>
                  <line x1="12" y1="16" x2="12" y2="12"/>
                  <line x1="12" y1="8" x2="12.01" y2="8"/>
                </svg>
              }
            }
          </div>
          <div class="toast-content">
            <h5 class="toast-title">{{ t.title }}</h5>
            <p class="toast-desc">{{ t.message }}</p>
          </div>
          <button class="toast-close" (click)="toastService.dismiss(t.id)" aria-label="Close notification">
            &times;
          </button>
        </div>
      }
    </div>
  `,
  styles: [`
    .toast-container {
      position: fixed;
      top: 24px;
      right: 24px;
      z-index: var(--z-toast, 1200);
      display: flex;
      flex-direction: column;
      gap: 10px;
      max-width: 380px;
      pointer-events: none;
    }

    @media (max-width: 480px) {
      .toast-container {
        top: 12px;
        left: 12px;
        right: 12px;
        max-width: none;
      }
    }

    .toast-item {
      pointer-events: auto;
      background: var(--color-surface-glass);
      border: 1px solid var(--color-border-subtle);
      border-left: 4px solid transparent;
      border-radius: var(--radius-lg);
      box-shadow: var(--shadow-lg);
      padding: 13px 16px;
      display: flex;
      align-items: flex-start;
      gap: 12px;
      animation: toastSlideIn 0.24s var(--ease-out-snappy);
      backdrop-filter: blur(16px);
      -webkit-backdrop-filter: blur(16px);
    }

    @keyframes toastSlideIn {
      from { transform: translateX(100%) scale(0.96); opacity: 0; }
      to { transform: translateX(0) scale(1); opacity: 1; }
    }

    .toast-success { border-left-color: var(--color-status-success); }
    .toast-success .toast-icon { color: var(--color-status-success); }

    .toast-error { border-left-color: var(--color-status-danger); }
    .toast-error .toast-icon { color: var(--color-status-danger); }

    .toast-warning { border-left-color: var(--color-status-warning); }
    .toast-warning .toast-icon { color: var(--color-status-warning); }

    .toast-info { border-left-color: var(--color-status-info); }
    .toast-info .toast-icon { color: var(--color-status-info); }

    .toast-icon {
      margin-top: 1px;
      flex-shrink: 0;
    }

    .toast-content {
      flex: 1;
      min-width: 0;
    }

    .toast-title {
      font-size: 13.5px;
      font-weight: 700;
      color: var(--color-text-main);
      margin-bottom: 2px;
    }

    .toast-desc {
      font-size: 12.5px;
      color: var(--color-text-muted);
      line-height: 1.4;
      overflow-wrap: anywhere;
    }

    .toast-close {
      background: transparent;
      border: 1px solid transparent;
      border-radius: var(--radius-sm);
      font-size: 18px;
      color: var(--color-text-light);
      cursor: pointer;
      width: 28px;
      height: 28px;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      line-height: 1;
      flex-shrink: 0;
      transition: background-color 0.15s ease, color 0.15s ease;
    }
    .toast-close:hover {
      background-color: var(--color-surface-muted);
      color: var(--color-text-main);
    }
  `]
})
export class ToastContainerComponent {
  toastService = inject(ToastService);
}
