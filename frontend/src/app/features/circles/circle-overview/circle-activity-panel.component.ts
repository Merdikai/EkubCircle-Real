import { Component, inject, input, signal, effect } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MessageService, AuditService, AuthService, LanguageService } from '../../../core/services';
import { CircleMessage, AuditLog } from '../../../core/models';
import { extractApiError } from '../../../core/utils/api-error.util';
import { RelativeTimePipe, EthiopianDatePipe, ToastService, ConfirmationModalComponent, EkubIconComponent } from '../../../shared';

@Component({
  selector: 'app-circle-activity-panel',
  standalone: true,
  imports: [CommonModule, FormsModule, RelativeTimePipe, EthiopianDatePipe, ConfirmationModalComponent, EkubIconComponent],
  template: `
    <section class="ekub-card activity-panel animate-in">
      <div class="panel-top-row">
        <div class="panel-tabs" role="tablist" aria-label="Circle activity tabs">
          <button
            type="button"
            role="tab"
            [attr.aria-selected]="tab() === 'discussion'"
            class="tab-btn"
            [class.active]="tab() === 'discussion'"
            (click)="tab.set('discussion')"
          >
            <app-ekub-icon name="message" [size]="14"></app-ekub-icon>
            <span>{{ languageService.t().discussion }} ({{ messages().length }})</span>
          </button>
          <button
            type="button"
            role="tab"
            [attr.aria-selected]="tab() === 'audit'"
            class="tab-btn"
            [class.active]="tab() === 'audit'"
            (click)="tab.set('audit'); loadAudit()"
          >
            <app-ekub-icon name="shield" [size]="14"></app-ekub-icon>
            <span>{{ languageService.t().auditLog }} ({{ auditLogs().length }})</span>
          </button>
        </div>

        @if (tab() === 'audit') {
          <button
            type="button"
            class="btn btn-outline btn-sm no-print"
            [disabled]="isExportingAudit()"
            (click)="exportAuditCsv()"
          >
            @if (isExportingAudit()) {
              <span class="btn-spinner"></span>
              Exporting...
            } @else {
              <app-ekub-icon name="download" [size]="14"></app-ekub-icon>
              <span>Export Audit CSV</span>
            }
          </button>
        }
      </div>

      @if (tab() === 'discussion') {
        <div class="composer">
          <textarea
            class="ekub-textarea"
            rows="2"
            [ngModel]="newMessage()"
            (ngModelChange)="newMessage.set($event)"
            aria-label="Post a message to the circle"
            placeholder="Post an update, reminder, or encouragement to your circle..."
          ></textarea>
          <div class="composer-bar">
            @if (isOrganizer()) {
              <div class="composer-options">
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
              <span class="text-muted composer-hint">Visible to all circle members</span>
            }
            <button type="button" class="btn btn-primary btn-sm" [disabled]="isPosting() || !newMessage().trim()" (click)="post()">
              @if (isPosting()) {
                <span class="btn-spinner"></span>
                Posting...
              } @else {
                Post Message
              }
            </button>
          </div>
        </div>

        <div class="feed-list">
          @if (isLoadingMessages()) {
            <p class="text-muted empty-hint">Loading messages...</p>
          } @else {
          @for (m of messages(); track m.id) {
            <article class="msg-item" [class.pinned]="m.isPinned || m.isAnnouncement">
              <div class="msg-head">
                <div class="msg-author">
                  <span class="avatar-initials msg-avatar" [class.avatar-gold]="m.authorRole === 'Organizer'">
                    {{ (m.authorName || 'M').charAt(0).toUpperCase() }}
                  </span>
                  <strong>{{ m.authorName }}</strong>
                  @if (m.authorRole === 'Organizer') {
                    <span class="badge badge-active">Organizer</span>
                  }
                  @if (m.isAnnouncement) {
                    <span class="badge badge-gold"><app-ekub-icon name="megaphone" [size]="11"></app-ekub-icon> Announcement</span>
                  }
                  @if (m.isPinned) {
                    <span class="badge badge-info"><app-ekub-icon name="pin" [size]="11"></app-ekub-icon> Pinned</span>
                  }
                </div>
                <div class="msg-meta">
                  <span class="text-muted">
                    {{ m.createdAt | relativeTime }}
                    @if (m.updatedAt) { <em>(edited)</em> }
                  </span>
                  @if (isOrganizer()) {
                    <button
                      type="button"
                      class="btn btn-ghost btn-xs"
                      (click)="togglePin(m)"
                      [attr.aria-label]="m.isPinned ? 'Unpin message' : 'Pin message'"
                      [title]="m.isPinned ? 'Unpin message' : 'Pin message'"
                    >
                      {{ m.isPinned ? 'Unpin' : 'Pin' }}
                    </button>
                  }
                  @if (canEditMessage(m)) {
                    <button
                      type="button"
                      class="btn btn-ghost btn-xs"
                      (click)="startEdit(m)"
                      aria-label="Edit message"
                    >
                      Edit
                    </button>
                  }
                  @if (canDeleteMessage(m)) {
                    <button
                      type="button"
                      class="btn btn-ghost btn-xs msg-del-btn"
                      (click)="messageToDelete.set(m)"
                      aria-label="Delete message"
                    >
                      Delete
                    </button>
                  }
                </div>
              </div>

              @if (editingMessageId() === m.id) {
                <div class="edit-box">
                  <textarea
                    class="ekub-textarea"
                    rows="2"
                    [ngModel]="editContent()"
                    (ngModelChange)="editContent.set($event)"
                    aria-label="Edit message content"
                  ></textarea>
                  <div class="edit-actions">
                    <button type="button" class="btn btn-outline btn-xs" [disabled]="isSavingEdit()" (click)="cancelEdit()">Cancel</button>
                    <button type="button" class="btn btn-primary btn-xs" [disabled]="isSavingEdit() || !editContent().trim()" (click)="saveEdit(m)">
                      {{ isSavingEdit() ? 'Saving...' : 'Save' }}
                    </button>
                  </div>
                </div>
              } @else {
                <p class="msg-content">{{ m.content }}</p>
              }
            </article>
          } @empty {
            <p class="text-muted empty-hint">No messages yet. Start the conversation!</p>
          }
          }
        </div>
      } @else {
        <div class="audit-filter-bar">
          @for (sev of severities; track sev) {
            <button
              type="button"
              class="sev-chip"
              [class.active]="selectedSeverity() === sev"
              (click)="setSeverity(sev)"
            >
              {{ sev }}
            </button>
          }
        </div>

        <div class="feed-list">
          @if (isLoadingAudit()) {
            <p class="text-muted empty-hint">Loading audit entries...</p>
          } @else {
          @for (log of auditLogs(); track log.id) {
            <div class="audit-row">
              <span class="sev-dot" [ngClass]="'sev-' + log.severity.toLowerCase()"></span>
              <div class="audit-body">
                <div class="audit-top">
                  <strong>{{ log.action.replaceAll('_', ' ') }}</strong>
                  <span class="badge" [ngClass]="getSeverityBadgeClass(log.severity)">{{ log.severity }}</span>
                </div>
                <p class="audit-summary">{{ log.summary }}</p>
                <span class="text-muted audit-time">{{ log.actorName }} • {{ log.createdAt | relativeTime }} • {{ log.createdAt | ethiopianDate }}</span>
              </div>
            </div>
          } @empty {
            <p class="text-muted empty-hint">No audit entries match this filter.</p>
          }
          }
        </div>
      }
    </section>

    <app-confirmation-modal
      [isOpen]="!!messageToDelete()"
      title="Delete Message?"
      message="Remove this message permanently from the circle discussion board?"
      confirmText="Delete"
      variant="danger"
      [isLoading]="isDeletingMessage()"
      (confirm)="confirmDeleteMessage()"
      (cancel)="messageToDelete.set(null)"
    ></app-confirmation-modal>
  `,
  styles: [`
    .activity-panel { display: flex; flex-direction: column; gap: 16px; margin-top: 20px; }
    .panel-top-row {
      display: flex; justify-content: space-between; align-items: center; gap: 12px;
      border-bottom: 1px solid var(--color-border-subtle); padding-bottom: 12px; flex-wrap: wrap;
    }
    .panel-tabs { display: flex; gap: 8px; flex-wrap: wrap; }
    .tab-btn {
      display: inline-flex; align-items: center; gap: 6px;
      min-height: 36px; padding: 7px 16px; border-radius: var(--radius-full);
      border: 1px solid var(--color-border-strong); background: var(--color-surface-muted);
      color: var(--color-text-muted); font-weight: 650; font-size: 13px; cursor: pointer;
      transition: all 0.16s var(--ease-out-snappy);
    }
    .tab-btn:hover:not(.active) { border-color: var(--color-primary-border); color: var(--color-primary); }
    .tab-btn.active { background: var(--gradient-hero); color: #fff; border-color: transparent; box-shadow: var(--shadow-btn-primary); }
    .composer { display: flex; flex-direction: column; gap: 10px; }
    .composer-bar { display: flex; justify-content: space-between; align-items: center; gap: 12px; flex-wrap: wrap; }
    .composer-options { display: flex; gap: 14px; flex-wrap: wrap; align-items: center; }
    .composer-hint { font-size: 12px; }
    .ann-check { display: flex; align-items: center; gap: 6px; font-size: 12.5px; cursor: pointer; color: var(--color-text-main); }
    .feed-list { display: flex; flex-direction: column; gap: 10px; }
    .msg-item {
      padding: 14px 16px; border-radius: var(--radius-md); background: var(--color-surface-muted);
      border: 1px solid var(--color-border-subtle); display: flex; flex-direction: column; gap: 8px;
    }
    .audit-row {
      display: flex; gap: 12px; padding: 13px 16px; border-radius: var(--radius-md);
      background: var(--color-surface-elevated); border: 1px solid var(--color-border-subtle);
      border-left: 3px solid var(--color-status-info); align-items: flex-start;
      box-shadow: var(--shadow-sm);
    }
    .msg-item.pinned { border-color: var(--color-accent-gold-border); border-left: 4px solid var(--color-accent-gold); background: var(--color-accent-gold-bg); }
    .msg-head { display: flex; justify-content: space-between; align-items: center; gap: 8px; flex-wrap: wrap; }
    .msg-author, .msg-meta { display: flex; align-items: center; gap: 8px; font-size: 12.5px; flex-wrap: wrap; }
    .msg-avatar { width: 28px; height: 28px; font-size: 11px; }
    .msg-content { font-size: 13.5px; line-height: 1.5; white-space: pre-wrap; color: var(--color-text-main); }
    .msg-del-btn:hover { color: var(--color-status-danger); background: var(--color-status-danger-bg); }
    .edit-box { display: flex; flex-direction: column; gap: 8px; }
    .edit-actions { display: flex; justify-content: flex-end; gap: 8px; }
    .audit-filter-bar { display: flex; gap: 6px; flex-wrap: wrap; }
    .sev-chip {
      padding: 5px 12px; border-radius: var(--radius-full); border: 1px solid var(--color-border-strong);
      background: var(--color-surface-card); color: var(--color-text-muted); font-size: 12px; font-weight: 600;
      cursor: pointer; transition: all 0.15s ease;
    }
    .sev-chip.active { background: var(--color-primary); color: #ffffff; border-color: var(--color-primary); }
    .audit-row {
      display: flex; gap: 12px; padding: 12px 14px; border-radius: var(--radius-md);
      background: var(--color-surface-muted); border: 1px solid var(--color-border-subtle); align-items: flex-start;
    }
    .sev-dot { width: 10px; height: 10px; border-radius: 50%; margin-top: 6px; flex-shrink: 0; background: var(--color-status-info); }
    .sev-dot.sev-success { background: var(--color-status-success); }
    .sev-dot.sev-warning { background: var(--color-status-warning); }
    .sev-dot.sev-security { background: var(--color-status-danger); }
    .audit-body { flex: 1; display: flex; flex-direction: column; gap: 4px; min-width: 0; }
    .audit-top { display: flex; justify-content: space-between; align-items: center; font-size: 13px; flex-wrap: wrap; gap: 6px; }
    .audit-summary { font-size: 13px; color: var(--color-text-main); }
    .audit-time { font-size: 11.5px; }
    .empty-hint { padding: 18px 0; text-align: center; font-size: 13px; }
    @media (max-width: 600px) {
      .composer-bar .btn { width: 100%; }
      .panel-top-row .btn { width: 100%; }
    }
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

  severities = ['All', 'Info', 'Success', 'Warning', 'Security'];
  selectedSeverity = signal<string>('All');
  isExportingAudit = signal<boolean>(false);

  tab = signal<'discussion' | 'audit'>('discussion');
  messages = signal<CircleMessage[]>([]);
  auditLogs = signal<AuditLog[]>([]);
  isLoadingMessages = signal(false);
  isLoadingAudit = signal(false);
  newMessage = signal('');
  isAnnouncement = signal(false);
  isPinned = signal(false);
  isPosting = signal(false);

  editingMessageId = signal<number | null>(null);
  editContent = signal('');
  isSavingEdit = signal(false);

  messageToDelete = signal<CircleMessage | null>(null);
  isDeletingMessage = signal(false);

  constructor() {
    effect(() => {
      const id = this.circleId();
      if (id) {
        this.loadMessages();
        this.loadAudit();
      }
    });
  }

  canEditMessage(m: CircleMessage): boolean {
    return m.authorUserId === this.authService.currentUser()?.id;
  }

  canDeleteMessage(m: CircleMessage): boolean {
    return m.authorUserId === this.authService.currentUser()?.id || this.isOrganizer();
  }

  getSeverityBadgeClass(severity: string): string {
    const s = (severity || '').toLowerCase();
    if (s === 'success') return 'badge-completed';
    if (s === 'warning') return 'badge-warning';
    if (s === 'security') return 'badge-danger';
    return 'badge-info';
  }

  loadMessages(): void {
    this.isLoadingMessages.set(true);
    this.messageService.getMessages(this.circleId()).subscribe({
      next: list => {
        this.messages.set(list);
        this.isLoadingMessages.set(false);
      },
      error: err => {
        this.isLoadingMessages.set(false);
        this.toastService.error('Messages Error', extractApiError(err, 'Could not load circle discussion.'));
      }
    });
  }

  loadAudit(): void {
    this.isLoadingAudit.set(true);
    this.auditService.getCircleAuditLogs(this.circleId(), 50, this.selectedSeverity()).subscribe({
      next: list => {
        this.auditLogs.set(list);
        this.isLoadingAudit.set(false);
      },
      error: err => {
        this.isLoadingAudit.set(false);
        this.toastService.error('Audit Log Error', extractApiError(err, 'Could not load audit trail.'));
      }
    });
  }

  setSeverity(sev: string): void {
    this.selectedSeverity.set(sev);
    this.loadAudit();
  }

  exportAuditCsv(): void {
    this.isExportingAudit.set(true);
    this.auditService.exportAuditLogsCsv(this.circleId(), this.selectedSeverity()).subscribe({
      next: blob => {
        this.isExportingAudit.set(false);
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = `circle-${this.circleId()}-audit.csv`;
        document.body.appendChild(a);
        a.click();
        a.remove();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
        this.toastService.success('Exported', 'Audit trail CSV downloaded.');
      },
      error: err => {
        this.isExportingAudit.set(false);
        this.toastService.error('Export Failed', extractApiError(err, 'Could not export audit CSV.'));
      }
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

  startEdit(m: CircleMessage): void {
    this.editingMessageId.set(m.id);
    this.editContent.set(m.content);
  }

  cancelEdit(): void {
    this.editingMessageId.set(null);
    this.editContent.set('');
  }

  saveEdit(m: CircleMessage): void {
    const content = this.editContent().trim();
    if (!content) return;
    this.isSavingEdit.set(true);
    this.messageService.editMessage(this.circleId(), m.id, content).subscribe({
      next: updated => {
        this.isSavingEdit.set(false);
        this.editingMessageId.set(null);
        this.messages.update(list => list.map(x => x.id === updated.id ? updated : x));
        this.toastService.success('Updated', 'Message updated.');
      },
      error: err => {
        this.isSavingEdit.set(false);
        this.toastService.error('Error', extractApiError(err, 'Could not edit message.'));
      }
    });
  }

  togglePin(m: CircleMessage): void {
    this.messageService.togglePinMessage(this.circleId(), m.id).subscribe({
      next: () => {
        this.loadMessages();
        this.toastService.info(m.isPinned ? 'Unpinned' : 'Pinned', 'Message pin state updated.');
      },
      error: err => this.toastService.error('Error', extractApiError(err, 'Could not toggle pin.'))
    });
  }

  confirmDeleteMessage(): void {
    const target = this.messageToDelete();
    if (!target) return;
    this.isDeletingMessage.set(true);
    this.messageService.deleteMessage(this.circleId(), target.id).subscribe({
      next: () => {
        this.isDeletingMessage.set(false);
        this.messageToDelete.set(null);
        this.messages.update(list => list.filter(m => m.id !== target.id));
        this.toastService.info('Deleted', 'Message removed.');
      },
      error: err => {
        this.isDeletingMessage.set(false);
        this.messageToDelete.set(null);
        this.toastService.error('Error', extractApiError(err, 'Could not delete message.'));
      }
    });
  }
}
