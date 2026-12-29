import { Component, inject, signal, computed, output, OnInit, OnDestroy, HostListener, ElementRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule, Router } from '@angular/router';
import { AuthService, DEMO_USERS, NotificationService, LanguageService, ThemeService, CircleService } from '../../core/services';
import { User, EkubNotification, Circle } from '../../core/models';
import { EthiopianDatePipe } from '../../shared';

@Component({
  selector: 'app-topbar',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, EthiopianDatePipe],
  templateUrl: './topbar.component.html',
  styleUrls: ['./topbar.component.css']
})
export class TopbarComponent implements OnInit, OnDestroy {
  authService = inject(AuthService);
  notificationService = inject(NotificationService);
  languageService = inject(LanguageService);
  themeService = inject(ThemeService);
  private circleService = inject(CircleService);
  private elementRef = inject(ElementRef);
  router = inject(Router);

  menuToggle = output<void>();
  mobilePreviewToggle = output<void>();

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
  searchQuery = signal('');
  allCircles = signal<Circle[]>([]);
  demoUsers = DEMO_USERS;

  unreadCount = this.notificationService.unreadCount;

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
      this.notificationService.getNotifications().subscribe();
      this.circleService.getCircles().subscribe({
        next: list => this.allCircles.set(list),
        error: () => {}
      });
    }
  }

  onSearchFocus(): void {
    this.showSearchResults.set(true);
    if (this.authService.isAuthenticated()) {
      this.circleService.getCircles().subscribe({
        next: list => this.allCircles.set(list),
        error: () => {}
      });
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
      this.notificationService.getNotifications().subscribe();
    }
  }

  markAsRead(item: EkubNotification): void {
    if (item.isRead) return;
    this.notificationService.markAsRead(item.id).subscribe();
  }

  switchUser(user: User): void {
    this.authService.loginWithDemoUser(user).subscribe({
      next: () => {
        this.showUserMenu.set(false);
        this.allCircles.set([]);
        this.circleService.getCircles().subscribe({
          next: list => this.allCircles.set(list),
          error: () => {}
        });
        this.notificationService.getNotifications().subscribe({ error: () => {} });
        this.router.navigateByUrl('/login', { skipLocationChange: true }).then(() => {
          this.router.navigate(['/dashboard']);
        });
      },
      error: () => {
        this.showUserMenu.set(false);
      }
    });
  }

  logout(): void {
    this.showUserMenu.set(false);
    this.authService.logout();
  }
}
