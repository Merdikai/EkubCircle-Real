import { Component, inject, signal, HostListener } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, NavigationEnd, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';
import { SidebarComponent } from '../sidebar/sidebar.component';
import { TopbarComponent } from '../topbar/topbar.component';
import { MobileNavigationComponent } from '../mobile-navigation/mobile-navigation.component';
import { ToastContainerComponent, DemoJourneyBarComponent, MobilePreviewModalComponent } from '../../shared/components';
import { AuthService } from '../../core/services';

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [CommonModule, RouterOutlet, SidebarComponent, TopbarComponent, MobileNavigationComponent, ToastContainerComponent, DemoJourneyBarComponent, MobilePreviewModalComponent],
  templateUrl: './app-shell.component.html',
  styleUrls: ['./app-shell.component.css']
})
export class AppShellComponent {
  authService = inject(AuthService);
  private router = inject(Router);

  isMobileDrawerOpen = signal(false);
  showMobilePreview = signal(false);

  constructor() {
    this.router.events
      .pipe(filter(e => e instanceof NavigationEnd))
      .subscribe(() => this.isMobileDrawerOpen.set(false));
  }

  toggleMobileDrawer(): void {
    this.isMobileDrawerOpen.update(v => !v);
  }

  closeMobileDrawer(): void {
    this.isMobileDrawerOpen.set(false);
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    this.isMobileDrawerOpen.set(false);
    this.showMobilePreview.set(false);
  }
}
