import { Component, inject, input, signal, effect } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MessageService, AuditService, AuthService, LanguageService } from '../../../core/services';
import { CircleMessage, AuditLog } from '../../../core/models';
import { extractApiError } from '../../../core/utils/api-error.util';
import { RelativeTimePipe, EthiopianDatePipe, ToastService } from '../../../shared';

@Component({
  selector: 'app-circle-activity-panel',
  standalone: true,
  imports: [CommonModule, FormsModule, RelativeTimePipe, EthiopianDatePipe],
  template: `
    <section class="ekub-card activity-panel animate-in">
      <div class="panel-tabs">
        <button class="tab-btn" [class.active]="tab() === 'discussion'" (click)="tab.set('discussion')">
          💬 {{ languageService.t().discussion }} ({{ messages().length }})
        </button>
        <button class="tab-btn" [class.active]="tab() === 'audit'" (click)="tab.set('audit'); loadAudit()">
          🛡 {{ languageService.t().auditLog }} ({{ auditLogs().length }})
        </button>
      </div>

      @if (tab() === 'discussion') {
        <div class="composer">
          <textarea
            rows="2"
            [ngModel]="newMessage()"
            (ngModelChange)="newMessage.set($event)"
            aria-label="Post a message to the circle"
            placeholder="Post an update, reminder, or encouragement to your circle..."
          ></textarea>
          <div class="composer-bar">
            @if (isOrganizer()) {
              <div style="display:flex; gap:14px; flex-wrap:wrap; align-items:center;">
                <label class="ann-check">
                  <input type="checkbox" [ngModel]="isAnnouncement()" (ngModelChange)="isAnnouncement.set($event)" />
                  <span>Announcement (notifies all)</span>
                </label>
                <label class="ann-check">
                  <input type="checkbox" [ngModel]="isPinned()" (ngModelChange)="isPinned.set($event)" />
                  <span>Pin to top</span>
                </label>
              </div>
            } @else {
              <span class="text-muted" style="font-size: 12px;">Visible to all circle members</span>
            }
            <button class="btn btn-primary btn-sm" [disabled]="isPosting() || !newMessage().trim()" (click)="post()">
              {{ isPosting() ? 'Posting...' : 'Post Message' }}
            </button>
          </div>
        </div>

        <div class="feed-list">
          @for (m of messages(); track m.id) {
            <article class="msg-item" [class.pinned]="m.isPinned || m.isAnnouncement">
              <div class="msg-head">
                <div class="msg-author">
                  <strong>{{ m.authorName }}</strong>
                  @if (m.isAnnouncement) {
                    <span class="badge badge-gold">📢 Announcement</span>
                  }
                  @if (m.isPinned) {
                    <span class="badge badge-info">Pinned</span>
                  }
                </div>
                <div class="msg-meta">
                  <span class="text-muted">{{ m.createdAt | relativeTime }}</span>
                  @if (m.authorUserId === authService.currentUser()?.id || isOrganizer()) {
                    <button type="button" class="del-btn" (click)="removeMessage(m.id)" aria-label="Delete message" title="Delete message">×</button>
                  }
                </div>
              </div>
              <p class="msg-content">{{ m.content }}</p>
            </article>
          } @empty {
            <p class="text-muted empty-hint">No messages yet. Start the conversation!</p>
          }
        </div>
      } @else {
        <div class="feed-list">
          @for (log of auditLogs(); track log.id) {
            <div class="audit-row">
              <span class="sev-dot" [ngClass]="'sev-' + log.severity.toLowerCase()"></span>
              <div class="audit-body">
                <div class="audit-top">
                  <strong>{{ log.action.replaceAll('_', ' ') }}</strong>
                  <span class="badge badge-gold">{{ log.severity }}</span>
                </div>
                <p>{{ log.summary }}</p>
                <span class="text-muted audit-time">{{ log.actorName }} • {{ log.createdAt | relativeTime }} • {{ log.createdAt | ethiopianDate }}</span>
              </div>
            </div>
          } @empty {
            <p class="text-muted empty-hint">No audit entries recorded for this circle yet.</p>
          }
        </div>
      }
    </section>
  `,
  styles: [`
    .activity-panel { display: flex; flex-direction: column; gap: 16px; margin-top: 20px; }
    .panel-tabs { display: flex; gap: 8px; border-bottom: 1px solid var(--color-border-subtle); padding-bottom: 12px; flex-wrap: wrap; }
    .tab-btn {
      padding: 8px 16px; border-radius: var(--radius-full); border: 1px solid var(--color-border-strong);
      background: var(--color-surface-muted); color: var(--color-text-muted); font-weight: 600; cursor: pointer;
    }
    .tab-btn.active { background: var(--color-primary); color: #fff; border-color: var(--color-primary); }
    .composer { display: flex; flex-direction: column; gap: 10px; }
    .composer textarea {
      width: 100%; padding: 10px 12px; border-radius: var(--radius-md); border: 1px solid var(--color-border-strong);
      background: var(--color-surface-muted); color: var(--color-text-main); resize: vertical;
    }
    .composer-bar { display: flex; justify-content: space-between; align-items: center; gap: 12px; flex-wrap: wrap; }
    .ann-check { display: flex; align-items: center; gap: 6px; font-size: 12.5px; cursor: pointer; }
    .feed-list { display: flex; flex-direction: column; gap: 10px; }
    .msg-item { padding: 14px 16px; border-radius: var(--radius-md); background: var(--color-surface-muted); border: 1px solid var(--color-border-subtle); }
    .msg-item.pinned { border-color: var(--color-accent-gold-border); background: var(--color-accent-gold-bg); }
    .msg-head { display: flex; justify-content: space-between; align-items: center; gap: 8px; margin-bottom: 6px; flex-wrap: wrap; }
    .msg-author, .msg-meta { display: flex; align-items: center; gap: 8px; font-size: 12.5px; }
    .msg-content { font-size: 14px; line-height: 1.5; white-space: pre-wrap; }
    .del-btn { background: none; border: none; color: var(--color-text-light); font-size: 18px; cursor: pointer; }
    .del-btn:hover { color: var(--color-status-danger); }
    .audit-row { display: flex; gap: 12px; padding: 12px 14px; border-radius: var(--radius-md); background: var(--color-surface-muted); border: 1px solid var(--color-border-subtle); align-items: flex-start; }
    .sev-dot { width: 10px; height: 10px; border-radius: 50%; margin-top: 6px; flex-shrink: 0; background: var(--color-status-info); }
    .sev-dot.sev-success { background: var(--color-status-success); }
    .sev-dot.sev-warning { background: var(--color-status-warning); }
    .sev-dot.sev-security { background: var(--color-status-danger); }
    .audit-body { flex: 1; display: flex; flex-direction: column; gap: 3px; }
    .audit-top { display: flex; justify-content: space-between; align-items: center; font-size: 13px; flex-wrap: wrap; gap: 6px; }
    .audit-time { font-size: 11.5px; }
    .empty-hint { padding: 18px 0; text-align: center; }
  `]
})
export class CircleActivityPanelComponent {
  circleId = input.required<number>();
  isOrganizer = input<boolean>(false);

  private messageService = inject(MessageService);
  private auditService = inject(AuditService);
  private toastService = inject(ToastService);
  authService = inject(AuthService);
  languageService = inject(LanguageService);

  tab = signal<'discussion' | 'audit'>('discussion');
  messages = signal<CircleMessage[]>([]);
  auditLogs = signal<AuditLog[]>([]);
  newMessage = signal('');
  isAnnouncement = signal(false);
  isPinned = signal(false);
  isPosting = signal(false);

  constructor() {
    effect(() => {
      const id = this.circleId();
      if (id) {
        this.loadMessages();
        this.loadAudit();
      }
    });
  }

  loadMessages(): void {
    this.messageService.getMessages(this.circleId()).subscribe({
      next: list => this.messages.set(list),
      error: () => {}
    });
  }

  loadAudit(): void {
    this.auditService.getCircleAuditLogs(this.circleId()).subscribe({
      next: list => this.auditLogs.set(list),
      error: () => {}
    });
  }

  post(): void {
    const content = this.newMessage().trim();
    if (!content) return;
    this.isPosting.set(true);
    this.messageService.postMessage(this.circleId(), {
      content,
      isAnnouncement: this.isAnnouncement(),
      isPinned: this.isPinned()
    }).subscribe({
      next: () => {
        this.isPosting.set(false);
        this.newMessage.set('');
        this.isAnnouncement.set(false);
        this.isPinned.set(false);
        this.loadMessages();
        this.toastService.success('Posted', 'Message shared with circle members.');
      },
      error: err => {
        this.isPosting.set(false);
        this.toastService.error('Error', extractApiError(err, 'Could not post message.'));
      }
    });
  }

  removeMessage(id: number): void {
    this.messageService.deleteMessage(this.circleId(), id).subscribe({
      next: () => {
        this.messages.update(list => list.filter(m => m.id !== id));
        this.toastService.info('Deleted', 'Message removed.');
      },
      error: err => {
        this.toastService.error('Error', extractApiError(err, 'Could not delete message.'));
      }
    });
  }
}
