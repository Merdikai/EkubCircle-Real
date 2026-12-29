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
    if (item.relatedEntityId && !item.type.startsWith('Wallet')) {
      this.router.navigate(['/circles', item.relatedEntityId]);
    }
  }

  deleteNotification(event: Event, item: EkubNotification): void {
    event.stopPropagation();
    this.notificationService.deleteNotification(item.id).subscribe({
      next: () => {
        this.notifications.update(list => list.filter(n => n.id !== item.id));
        this.toastService.info('Deleted', 'Notification removed.');
      },
      error: (err) => {
        this.toastService.error('Error', extractApiError(err, 'Could not delete notification.'));
      }
    });
  }

  markAllAsRead(): void {
    this.notificationService.markAllAsRead().subscribe({
      next: res => {
        this.notifications.update(list => list.map(n => ({ ...n, isRead: true })));
        this.toastService.success('All Read', `${res.updatedCount} notification(s) marked as read.`);
      },
      error: (err) => {
        this.toastService.error('Error', extractApiError(err, 'Could not update notifications.'));
      }
    });
  }
}
