import { Component, inject, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { AuthService, LanguageService, NotificationService } from '../../core/services';
import { EkubIconComponent, EkubIconName } from '../../shared';

interface NavItem {
  label: string;
  route: string;
  icon: EkubIconName;
  exact?: boolean;
  badge?: number;
}

@Component({
  selector: 'app-sidebar',
  standalone: true,
  imports: [CommonModule, RouterModule, EkubIconComponent],
  templateUrl: './sidebar.component.html',
  styleUrls: ['./sidebar.component.css']
})
export class SidebarComponent {
  authService = inject(AuthService);
  languageService = inject(LanguageService);
  private notificationService = inject(NotificationService);

  visibleNavItems = computed<NavItem[]>(() => {
    const t = this.languageService.t();
    const unread = this.notificationService.unreadCount();
    const items: NavItem[] = [
      { label: t.dashboard, route: '/dashboard', icon: 'home', exact: true },
      { label: t.circles, route: '/circles', icon: 'users', exact: true },
      { label: t.discover, route: '/discover', icon: 'compass' },
      { label: t.createCircle, route: '/circles/create', icon: 'plus-circle' },
      { label: t.analytics, route: '/analytics', icon: 'chart' },
      { label: t.wallet, route: '/wallet', icon: 'wallet' },
      { label: t.joinRequests, route: '/join-requests', icon: 'inbox' },
      { label: t.notifications, route: '/notifications', icon: 'bell', badge: unread > 0 ? unread : undefined },
      { label: t.profile, route: '/profile', icon: 'user' }
    ];

    return items.filter(item => {
      if (item.route === '/circles/create') {
        return this.authService.isOrganizer();
      }
      return true;
    });
  });

  userInitials = computed(() => {
    const name = this.authService.currentUser()?.fullName?.trim();
    if (!name) return 'U';
    const parts = name.split(/\s+/);
    return parts.length >= 2 ? (parts[0][0] + parts[parts.length - 1][0]).toUpperCase() : parts[0].slice(0, 2).toUpperCase();
  });
}
