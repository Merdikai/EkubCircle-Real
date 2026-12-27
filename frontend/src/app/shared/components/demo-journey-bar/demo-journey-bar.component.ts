import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { AuthService, DEMO_USERS } from '../../../core/services';

interface DemoStep {
  num: number;
  label: string;
  route: string;
  persona: 'Organizer' | 'Member';
  desc: string;
}

@Component({
  selector: 'app-demo-journey-bar',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './demo-journey-bar.component.html',
  styleUrls: ['./demo-journey-bar.component.css']
})
export class DemoJourneyBarComponent {
  private router = inject(Router);
  authService = inject(AuthService);

  isExpanded = signal<boolean>(false);
  currentStepIndex = signal<number>(0);

  // Mapped accurately to real seeded circle IDs:
  // Circle 1 = Active (Bole Tech Savings Circle)
  // Circle 2 = Forming (Arat Kilo Traders Ekub)
  // Circle 3 = Completed (Piassa Coffee Guild Ekub)
  // Circle 4 = Public Forming (CMC Diaspora Unity Ekub)
  demoSteps: DemoStep[] = [
    { num: 1, label: '1. Dashboard Overview', route: '/dashboard', persona: 'Organizer', desc: 'KPI cards, active round status, due dates & wallet' },
    { num: 2, label: '2. Create Ekub Circle', route: '/circles/create', persona: 'Organizer', desc: 'Wizard with category, max members & public listing' },
    { num: 3, label: '3. Discover Marketplace', route: '/discover', persona: 'Member', desc: 'Browse open forming Ekubs & submit join requests' },
    { num: 4, label: '4. Forming Circle Roster', route: '/circles/2/members', persona: 'Organizer', desc: 'Add/remove members & accept requests before start' },
    { num: 5, label: '5. Start Circle & Lock', route: '/circles/2', persona: 'Organizer', desc: 'Lock roster, assign turns 1..N & generate due dates' },
    { num: 6, label: '6. Active Round & Pay', route: '/circles/1/round', persona: 'Organizer', desc: 'Track paid members, Wallet/Telebirr/Chapa & Fair Draw' },
    { num: 7, label: '7. Analytics Dashboard', route: '/analytics', persona: 'Organizer', desc: 'Monthly volume, on-time rate & channel breakdown' },
    { num: 8, label: '8. Digital Wallet Ledger', route: '/wallet', persona: 'Organizer', desc: 'Live balance, deposits, payouts & cashout history' },
    { num: 9, label: '9. History & CSV Export', route: '/circles/1/history', persona: 'Organizer', desc: 'Dynamic month filter, E.C. dates & CSV download' },
    { num: 10, label: '10. Completed Audit Report', route: '/circles/3/summary', persona: 'Organizer', desc: 'Completed circle with all rounds & payouts verified' }
  ];

  toggleExpand(): void {
    this.isExpanded.update(v => !v);
  }

  jumpToStep(index: number): void {
    this.currentStepIndex.set(index);
    const step = this.demoSteps[index];
    this.isExpanded.set(false);

    const needsSwitch =
      (step.persona === 'Organizer' && this.authService.currentUser()?.role !== 'Organizer') ||
      (step.persona === 'Member' && this.authService.currentUser()?.role !== 'Member');

    if (needsSwitch) {
      const targetUser = step.persona === 'Organizer' ? DEMO_USERS[0] : DEMO_USERS[1];
      this.authService.loginWithDemoUser(targetUser).subscribe({
        next: () => this.router.navigateByUrl(step.route),
        error: () => this.router.navigateByUrl(step.route)
      });
    } else {
      this.router.navigateByUrl(step.route);
    }
  }
}
