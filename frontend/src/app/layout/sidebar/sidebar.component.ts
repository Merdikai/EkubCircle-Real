import { Component, inject, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { AuthService, LanguageService } from '../../core/services';

interface NavItem {
  label: string;
  route: string;
  icon: string;
  exact?: boolean;
}

@Component({
  selector: 'app-sidebar',
  standalone: true,
  imports: [CommonModule, RouterModule],
  templateUrl: './sidebar.component.html',
  styleUrls: ['./sidebar.component.css']
})
export class SidebarComponent {
  authService = inject(AuthService);
  languageService = inject(LanguageService);

  visibleNavItems = computed<NavItem[]>(() => {
    const t = this.languageService.t();
    const items: NavItem[] = [
      { label: t.dashboard, route: '/dashboard', icon: 'dashboard', exact: true },
      { label: t.circles, route: '/circles', icon: 'groups', exact: true },
      { label: t.discover, route: '/discover', icon: 'explore' },
      { label: t.createCircle, route: '/circles/create', icon: 'add_circle' },
      { label: t.analytics, route: '/analytics', icon: 'analytics' },
      { label: t.wallet, route: '/wallet', icon: 'payments' },
      { label: t.joinRequests, route: '/join-requests', icon: 'receipt_long' },
      { label: t.notifications, route: '/notifications', icon: 'redeem' },
      { label: t.profile, route: '/profile', icon: 'account_circle' }
    ];

    return items.filter(item => {
      if (item.route === '/circles/create') {
        return this.authService.isOrganizer();
      }
      return true;
    });
  });
}
