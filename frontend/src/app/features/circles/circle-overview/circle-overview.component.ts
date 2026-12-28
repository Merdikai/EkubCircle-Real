import { Component, inject, signal, effect, input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule, Router } from '@angular/router';
import { CircleService, MemberService, RoundService, AuthService } from '../../../core/services';
import { Circle, CircleMember, Round } from '../../../core/models';
import { extractApiError } from '../../../core/utils/api-error.util';
import { StatusBadgeComponent, EtbCurrencyPipe, ConfirmationModalComponent, ToastService, EthiopianDatePipe } from '../../../shared';
import { CircleActivityPanelComponent } from './circle-activity-panel.component';

@Component({
  selector: 'app-circle-overview',
  standalone: true,
  imports: [CommonModule, RouterModule, StatusBadgeComponent, EtbCurrencyPipe, ConfirmationModalComponent, EthiopianDatePipe, CircleActivityPanelComponent],
  templateUrl: './circle-overview.component.html',
  styleUrls: ['./circle-overview.component.css']
})
export class CircleOverviewComponent {
  circleId = input.required<string>();

  circleService = inject(CircleService);
  memberService = inject(MemberService);
  roundService = inject(RoundService);
  authService = inject(AuthService);
  toastService = inject(ToastService);
  router = inject(Router);

  circle = signal<Circle | null>(null);
  members = signal<CircleMember[]>([]);
  currentRound = signal<Round | null>(null);
  isLoading = signal<boolean>(true);

  // Modals
  isStartModalOpen = signal<boolean>(false);
  isStarting = signal<boolean>(false);
  isDeleteModalOpen = signal<boolean>(false);
  isDeleting = signal<boolean>(false);

  constructor() {
    effect(() => {
      const id = this.circleId();
      if (id) {
        this.loadCircleData();
      }
    });
  }

  loadCircleData(): void {
    const id = parseInt(this.circleId(), 10);
    if (!id) return;
    this.isLoading.set(true);

    this.circleService.getCircleById(id).subscribe({
      next: (c) => {
        this.circle.set(c);
        this.loadMembers(id);
        if (c.status !== 'Forming' && c.status !== 'Draft') {
          this.loadCurrentRound(id);
        } else {
          this.currentRound.set(null);
          this.isLoading.set(false);
        }
      },
      error: (err) => {
        this.circle.set(null);
        this.isLoading.set(false);
        this.toastService.error('Error', extractApiError(err, 'Circle not found.'));
      }
    });
  }

  loadMembers(id: number): void {
    this.memberService.getCircleMembers(id).subscribe({
      next: (m) => this.members.set(m),
      error: () => {}
    });
  }

  loadCurrentRound(id: number): void {
    this.roundService.getCurrentRound(id).subscribe({
      next: (r) => {
        this.currentRound.set(r);
        this.isLoading.set(false);
      },
      error: () => this.isLoading.set(false)
    });
  }

  copyInviteCode(): void {
    const code = this.circle()?.inviteCode;
    if (!code) return;
    navigator.clipboard?.writeText(code).then(
      () => this.toastService.success('Copied!', `Invite code ${code} copied to clipboard.`),
      () => this.toastService.info('Invite Code', code)
    );
  }

  togglePause(): void {
    const c = this.circle();
    if (!c) return;
    const req$ = c.status === 'Paused'
      ? this.circleService.resumeCircle(c.id)
      : this.circleService.pauseCircle(c.id);

    req$.subscribe({
      next: (updated) => {
        this.circle.set(updated);
        this.toastService.success(
          updated.status === 'Paused' ? 'Circle Paused' : 'Circle Resumed',
          `"${updated.name}" is now ${updated.status}.`
        );
      },
      error: (err) => this.toastService.error('Action Failed', extractApiError(err, 'Could not update circle status.'))
    });
  }

  openStartCircleModal(): void {
    this.isStartModalOpen.set(true);
  }

  closeStartCircleModal(): void {
    this.isStartModalOpen.set(false);
  }

  confirmStartCircle(): void {
    const c = this.circle();
    if (!c) return;

    if (this.members().length < 2) {
      this.toastService.warning('Cannot Start', 'An Ekub Circle must have at least 2 members before starting.');
      this.isStartModalOpen.set(false);
      return;
    }

    this.isStarting.set(true);
    this.circleService.startCircle(c.id).subscribe({
      next: (res) => {
        this.isStarting.set(false);
        this.isStartModalOpen.set(false);
        this.toastService.success('Circle Started!', res.message || 'Circle started successfully');
        this.loadCircleData();
      },
      error: (err) => {
        this.isStarting.set(false);
        this.toastService.error('Cannot Start Circle', extractApiError(err, 'Failed to start circle.'));
      }
    });
  }

  deleteFormingCircle(): void {
    const c = this.circle();
    if (!c || c.status !== 'Forming') return;
    this.isDeleteModalOpen.set(true);
  }

  confirmDeleteCircle(): void {
    const c = this.circle();
    if (!c) return;
    this.isDeleting.set(true);

    this.circleService.deleteCircle(c.id).subscribe({
      next: () => {
        this.isDeleting.set(false);
        this.isDeleteModalOpen.set(false);
        this.toastService.success('Circle Deleted', `"${c.name}" was removed.`);
        this.router.navigate(['/circles']);
      },
      error: err => {
        this.isDeleting.set(false);
        this.isDeleteModalOpen.set(false);
        this.toastService.error('Cannot Delete', extractApiError(err, 'Only the creator can delete a forming circle.'));
      }
    });
  }
}
