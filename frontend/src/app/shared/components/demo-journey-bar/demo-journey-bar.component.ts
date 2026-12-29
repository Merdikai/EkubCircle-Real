import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { AuthService, CircleService, DEMO_USERS } from '../../../core/services';
import { Circle } from '../../../core/models';

interface DemoStep {
  num: number;
  label: string;
  route: string;
  circleStatus?: 'Active' | 'Forming' | 'Completed';
  circleSuffix?: string;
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
  private circleService = inject(CircleService);
  authService = inject(AuthService);

  isExpanded = signal<boolean>(false);
  currentStepIndex = signal<number>(0);

  demoSteps: DemoStep[] = [
    { num: 1, label: '1. Dashboard Overview', route: '/dashboard', persona: 'Organizer', desc: 'KPI cards, active round status, due dates & wallet' },
    { num: 2, label: '2. Create Ekub Circle', route: '/circles/create', persona: 'Organizer', desc: 'Wizard with category, max members, fees & rules' },
    { num: 3, label: '3. Discover Marketplace', route: '/discover', persona: 'Member', desc: 'Browse open forming Ekubs & submit join requests' },
    { num: 4, label: '4. Forming Circle Roster', route: '/circles', circleStatus: 'Forming', circleSuffix: '/members', persona: 'Organizer', desc: 'Reorder turns, add/remove members & accept requests' },
    { num: 5, label: '5. Start Circle & Lock', route: '/circles', circleStatus: 'Forming', circleSuffix: '', persona: 'Organizer', desc: 'Edit rules, regenerate code, lock roster & start' },
    { num: 6, label: '6. Active Round & Pay', route: '/circles', circleStatus: 'Active', circleSuffix: '/round', persona: 'Organizer', desc: 'Track paid members, channels, Fair Draw & receipt' },
    { num: 7, label: '7. Analytics Dashboard', route: '/analytics', persona: 'Organizer', desc: 'Monthly volume, on-time rate & channel breakdown' },
    { num: 8, label: '8. Digital Wallet Ledger', route: '/wallet', persona: 'Organizer', desc: 'Live balance, deposits, payouts & cashout history' },
    { num: 9, label: '9. History & CSV Export', route: '/circles', circleStatus: 'Active', circleSuffix: '/history', persona: 'Organizer', desc: 'Dynamic month filter, E.C. dates & CSV download' },
    { num: 10, label: '10. Completed Audit Report', route: '/circles', circleStatus: 'Completed', circleSuffix: '/summary', persona: 'Organizer', desc: 'Completed circle with all rounds & payouts verified' }
  ];

  toggleExpand(): void {
    this.isExpanded.update(v => !v);
  }

  jumpToStep(index: number): void {
    this.currentStepIndex.set(index);
    const step = this.demoSteps[index];
    this.isExpanded.set(false);

    const navigate = () => {
      if (!step.circleStatus) {
        this.router.navigateByUrl(step.route);
        return;
      }
      this.circleService.getCircles().subscribe({
        next: (circles: Circle[]) => {
          const match = circles.find(c => c.status === step.circleStatus) || circles[0];
          const url = match ? `/circles/${match.id}${step.circleSuffix || ''}` : '/circles';
          this.router.navigateByUrl(url);
        },
        error: () => this.router.navigateByUrl('/circles')
      });
    };

    const needsSwitch =
      (step.persona === 'Organizer' && !this.authService.isOrganizer()) ||
      (step.persona === 'Member' && this.authService.currentUser()?.role?.toLowerCase() !== 'member');

    if (needsSwitch) {
      const targetUser = step.persona === 'Organizer' ? DEMO_USERS[0] : DEMO_USERS[1];
      this.authService.loginWithDemoUser(targetUser).subscribe({
        next: () => navigate(),
        error: () => navigate()
      });
    } else {
      navigate();
    }
  }
}
