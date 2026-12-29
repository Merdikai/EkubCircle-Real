import { Component, inject, input, output, signal, effect, computed, HostListener } from '@angular/core';
import { CommonModule } from '@angular/common';
import { AuthService, CircleService } from '../../../core/services';
import { Circle } from '../../../core/models';
import { EtbCurrencyPipe } from '../../pipes';

@Component({
  selector: 'app-mobile-preview-modal',
  standalone: true,
  imports: [CommonModule, EtbCurrencyPipe],
  templateUrl: './mobile-preview-modal.component.html',
  styleUrls: ['./mobile-preview-modal.component.css']
})
export class MobilePreviewModalComponent {
  authService = inject(AuthService);
  private circleService = inject(CircleService);

  isOpen = input<boolean>(false);
  close = output<void>();

  activePhoneScreen = signal<'onboarding' | 'dashboard'>('onboarding');
  circles = signal<Circle[]>([]);

  displayName = computed(() => {
    const name = this.authService.currentUser()?.fullName || 'Member';
    return name.split(' ')[0];
  });

  displayInitial = computed(() => (this.displayName().charAt(0) || 'M').toUpperCase());

  totalSaved = computed(() =>
    this.circles().reduce((sum, c) => sum + (c.totalSaved ?? 0), 0)
  );

  topCircles = computed(() => this.circles().slice(0, 3));

  constructor() {
    effect(() => {
      if (this.isOpen() && this.authService.isAuthenticated()) {
        this.circleService.getCircles().subscribe({
          next: list => this.circles.set(list),
          error: () => {}
        });
      }
    });
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    if (this.isOpen()) {
      this.onClose();
    }
  }

  setScreen(s: 'onboarding' | 'dashboard'): void {
    this.activePhoneScreen.set(s);
  }

  onClose(): void {
    this.close.emit();
  }
}
