import { Component, inject, signal, computed, output, OnInit, OnDestroy, HostListener, ElementRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule, Router } from '@angular/router';
import { AuthService, NotificationService, LanguageService, ThemeService, CircleService } from '../../core/services';
import { EkubNotification, Circle } from '../../core/models';
import { EthiopianDatePipe, EtbCurrencyPipe, EkubIconComponent, ToastService } from '../../shared';

@Component({
  selector: 'app-topbar',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, EthiopianDatePipe, EtbCurrencyPipe, EkubIconComponent],
  templateUrl: './topbar.component.html',
  styleUrls: ['./topbar.component.css']
})
export class TopbarComponent implements OnInit, OnDestroy {
  authService = inject(AuthService);
  notificationService = inject(NotificationService);
  languageService = inject(LanguageService);
  themeService = inject(ThemeService);
  private circleService = inject(CircleService);
  private toastService = inject(ToastService);
  private elementRef = inject(ElementRef);
  router = inject(Router);

  menuToggle = output<void>();

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: Event): void {
    if (!this.elementRef.nativeElement.contains(event.target)) {
      this.showUserMenu.set(false);
      this.showNotifications.set(false);
      this.showSearchResults.set(false);
    }
  }

  @HostListener('document:keydown.escape')
  onEscapeKey(): void {
    this.showUserMenu.set(false);
    this.showNotifications.set(false);
    this.showSearchResults.set(false);
  }

  showUserMenu = signal(false);
  showNotifications = signal(false);
  showSearchResults = signal(false);
  isMarkingAll = signal(false);
  searchQuery = signal('');
  allCircles = signal<Circle[]>([]);

  unreadCount = this.notificationService.unreadCount;

  userInitials = computed(() => {
    const name = this.authService.currentUser()?.fullName?.trim();
    if (!name) return 'U';
    const parts = name.split(/\s+/);
    return parts.length >= 2 ? (parts[0][0] + parts[parts.length - 1][0]).toUpperCase() : parts[0].slice(0, 2).toUpperCase();
  });

  filteredSearchResults = computed(() => {
    const q = this.searchQuery().trim().toLowerCase();
    if (!q) return [];
    return this.allCircles()
      .filter(c =>
        c.name.toLowerCase().includes(q) ||
        (c.category || '').toLowerCase().includes(q) ||
        (c.meetingLabel || '').toLowerCase().includes(q)
      )
      .slice(0, 6);
  });

  ngOnInit(): void {
    if (this.authService.isAuthenticated()) {
      this.notificationService.getNotifications().subscribe({ error: () => {} });
      this.refreshSearchCircles();
    }
  }

  private refreshSearchCircles(): void {
    this.circleService.getCircles().subscribe({
      next: list => this.allCircles.set(list),
      error: () => this.allCircles.set([])
    });
  }

  onSearchFocus(): void {
    this.showSearchResults.set(true);
    if (this.authService.isAuthenticated()) {
      this.refreshSearchCircles();
    }
  }

  selectSearchResult(circle: Circle): void {
    this.showSearchResults.set(false);
    this.searchQuery.set('');
    this.router.navigate(['/circles', circle.id]);
  }

  private searchCloseTimer: ReturnType<typeof setTimeout> | null = null;

  closeSearchDelayed(): void {
    if (this.searchCloseTimer) clearTimeout(this.searchCloseTimer);
    this.searchCloseTimer = setTimeout(() => {
      this.showSearchResults.set(false);
      this.searchCloseTimer = null;
    }, 180);
  }

  ngOnDestroy(): void {
    if (this.searchCloseTimer) clearTimeout(this.searchCloseTimer);
  }

  toggleUserMenu(): void {
    this.showUserMenu.update(v => !v);
    this.showNotifications.set(false);
  }

  toggleNotifications(): void {
    this.showNotifications.update(v => !v);
    this.showUserMenu.set(false);
    if (this.showNotifications()) {
      this.notificationService.getNotifications().subscribe({
        error: () => this.toastService.error('Notifications', 'Could not refresh notifications.')
      });
    }
  }

  openNotification(item: EkubNotification): void {
    if (!item.isRead) {
      this.notificationService.markAsRead(item.id).subscribe({ error: () => {} });
    }
    this.showNotifications.set(false);
    if (item.type?.toLowerCase().includes('wallet')) {
      this.router.navigate(['/wallet']);
    } else if (item.type === 'JoinRequest') {
      this.router.navigate(['/join-requests']);
    } else if (item.relatedEntityId) {
      this.router.navigate(['/circles', item.relatedEntityId]);
    } else {
      this.router.navigate(['/notifications']);
    }
  }

  markAllAsRead(): void {
    this.isMarkingAll.set(true);
    this.notificationService.markAllAsRead().subscribe({
      next: () => {
        this.isMarkingAll.set(false);
        this.toastService.success('Updated', 'All notifications marked as read.');
      },
      error: () => {
        this.isMarkingAll.set(false);
        this.toastService.error('Error', 'Could not mark notifications as read.');
      }
    });
  }

  logout(): void {
    this.showUserMenu.set(false);
    this.authService.logout();
  }
}
