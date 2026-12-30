import { Component, inject, signal, computed, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterModule } from '@angular/router';
import { NotificationService } from '../../core/services';
import { EkubNotification } from '../../core/models';
import { extractApiError } from '../../core/utils/api-error.util';
import { ToastService, EthiopianDatePipe } from '../../shared';

@Component({
  selector: 'app-notifications',
  standalone: true,
  imports: [CommonModule, RouterModule, EthiopianDatePipe],
  templateUrl: './notifications.component.html',
  styleUrls: ['./notifications.component.css']
})
export class NotificationsComponent implements OnInit {
  private notificationService = inject(NotificationService);
  private toastService = inject(ToastService);
  private router = inject(Router);

  notifications = signal<EkubNotification[]>([]);
  unreadOnly = signal<boolean>(false);
  isLoading = signal<boolean>(true);
  isMarkingAll = signal<boolean>(false);
  deletingIds = signal<Set<number>>(new Set());
  unreadCount = computed(() => this.notifications().filter(n => !n.isRead).length);
  visibleNotifications = computed(() =>
    this.unreadOnly() ? this.notifications().filter(n => !n.isRead) : this.notifications()
  );

  ngOnInit(): void {
    this.loadNotifications();
  }

  loadNotifications(): void {
    this.isLoading.set(true);
    this.notificationService.getNotifications().subscribe({
      next: (list) => {
        this.notifications.set(list);
        this.isLoading.set(false);
      },
      error: (err) => {
        this.isLoading.set(false);
        this.toastService.error('Error', extractApiError(err, 'Could not load notifications.'));
      }
    });
  }

  openNotification(item: EkubNotification): void {
    if (!item.isRead) {
      this.notificationService.markAsRead(item.id).subscribe({
        next: () => {
          this.notifications.update(list =>
            list.map(n => n.id === item.id ? { ...n, isRead: true } : n)
          );
        },
        error: () => {}
      });
    }
    const t = item.type || '';
    if (t === 'CircleInvitation' || t.startsWith('JoinRequest')) {
      this.router.navigate(['/join-requests']);
    } else if (t.startsWith('Wallet')) {
      this.router.navigate(['/wallet']);
    } else if (item.relatedEntityId) {
      this.router.navigate(['/circles', item.relatedEntityId]);
    }
  }

  isDeleting(id: number): boolean {
    return this.deletingIds().has(id);
  }

  deleteNotification(event: Event, item: EkubNotification): void {
    event.stopPropagation();
    this.deletingIds.update(set => new Set(set).add(item.id));
    this.notificationService.deleteNotification(item.id).subscribe({
      next: () => {
        this.deletingIds.update(set => {
          const next = new Set(set);
          next.delete(item.id);
          return next;
        });
        this.notifications.update(list => list.filter(n => n.id !== item.id));
        this.toastService.info('Deleted', 'Notification removed.');
      },
      error: (err) => {
        this.deletingIds.update(set => {
          const next = new Set(set);
          next.delete(item.id);
          return next;
        });
        this.toastService.error('Error', extractApiError(err, 'Could not delete notification.'));
      }
    });
  }

  markAllAsRead(): void {
    this.isMarkingAll.set(true);
    this.notificationService.markAllAsRead().subscribe({
      next: res => {
        this.isMarkingAll.set(false);
        this.notifications.update(list => list.map(n => ({ ...n, isRead: true })));
        this.toastService.success('All Read', `${res.updatedCount} notification(s) marked as read.`);
      },
      error: (err) => {
        this.isMarkingAll.set(false);
        this.toastService.error('Error', extractApiError(err, 'Could not update notifications.'));
      }
    });
  }
}
