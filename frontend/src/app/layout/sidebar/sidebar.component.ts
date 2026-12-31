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

interface NavGroup {
  heading: string;
  items: NavItem[];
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

  navGroups = computed<NavGroup[]>(() => {
    const t = this.languageService.t();
    const unread = this.notificationService.unreadCount();
    const savingsItems: NavItem[] = [
      { label: t.circles, route: '/circles', icon: 'users', exact: true },
      { label: t.discover, route: '/discover', icon: 'compass' },
      ...(this.authService.isOrganizer()
        ? [{ label: t.createCircle, route: '/circles/create', icon: 'plus-circle' as EkubIconName }]
        : []),
      { label: t.joinRequests, route: '/join-requests', icon: 'inbox' }
    ];

    return [
      {
        heading: 'Overview',
        items: [
          { label: t.dashboard, route: '/dashboard', icon: 'home', exact: true },
          { label: t.analytics, route: '/analytics', icon: 'chart' },
          { label: t.wallet, route: '/wallet', icon: 'wallet' }
        ]
      },
      { heading: 'Circles', items: savingsItems },
      {
        heading: 'Account',
        items: [
          { label: t.notifications, route: '/notifications', icon: 'bell', badge: unread > 0 ? unread : undefined },
          { label: t.profile, route: '/profile', icon: 'user' }
        ]
      }
    ];
  });

  userInitials = computed(() => {
    const name = this.authService.currentUser()?.fullName?.trim();
    if (!name) return 'U';
    const parts = name.split(/\s+/);
    return parts.length >= 2 ? (parts[0][0] + parts[parts.length - 1][0]).toUpperCase() : parts[0].slice(0, 2).toUpperCase();
  });
}
