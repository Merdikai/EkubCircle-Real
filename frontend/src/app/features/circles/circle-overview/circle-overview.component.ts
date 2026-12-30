import { Component, inject, signal, computed, effect, input, HostListener } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule, Router } from '@angular/router';
import { CircleService, MemberService, RoundService, AuthService } from '../../../core/services';
import { Circle, CircleMember, Round } from '../../../core/models';
import { extractApiError } from '../../../core/utils/api-error.util';
import { StatusBadgeComponent, EtbCurrencyPipe, ConfirmationModalComponent, ToastService, EthiopianDatePipe, EkubIconComponent, CircleNavTabsComponent } from '../../../shared';
import { CircleActivityPanelComponent } from './circle-activity-panel.component';

@Component({
  selector: 'app-circle-overview',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, StatusBadgeComponent, EtbCurrencyPipe, ConfirmationModalComponent, EthiopianDatePipe, CircleActivityPanelComponent, EkubIconComponent, CircleNavTabsComponent],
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

  isOrganizer = computed(() =>
    this.authService.isOrganizerOf(this.circle())
  );

  isCreator = computed(() => {
    const c = this.circle();
    const u = this.authService.currentUser();
    return !!c && !!u && c.createdByUserId === u.id;
  });

  canLeaveCircle = computed(() => {
    const c = this.circle();
    const u = this.authService.currentUser();
    return !!c && !!u && c.status === 'Forming' && c.createdByUserId !== u.id &&
      this.members().some(m => m.userId === u.id);
  });

  // Modals
  isStartModalOpen = signal<boolean>(false);
  isStarting = signal<boolean>(false);
  isDeleteModalOpen = signal<boolean>(false);
  isDeleting = signal<boolean>(false);
  isCancelModalOpen = signal<boolean>(false);
  isCancelling = signal<boolean>(false);
  isLeaveModalOpen = signal<boolean>(false);
  isLeaving = signal<boolean>(false);
  isRegenModalOpen = signal<boolean>(false);
  isRegenerating = signal<boolean>(false);
  isEditModalOpen = signal<boolean>(false);
  isSavingEdit = signal<boolean>(false);
  isPauseModalOpen = signal<boolean>(false);
  isTogglingPause = signal<boolean>(false);

  // Edit form model
  editName = signal('');
  editDescription = signal('');
  editCategory = signal('Community');
  editIsPublic = signal(true);
  editContribution = signal(1000);
  editMeetingLabel = signal('Weekly');
  editMaxMembers = signal(10);
  editGracePeriodHours = signal(24);
  editLateFeePercent = signal(0);
  editOrganizerFeePercent = signal(0);
  editMeetingLocation = signal('');
  editRules = signal('');

  categories = ['Community', 'Tech', 'Business', 'Family', 'Diaspora', 'Emergency'];

  constructor() {
    effect(() => {
      const id = this.circleId();
      if (id) {
        this.loadCircleData();
      }
    });
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    if (this.isEditModalOpen() && !this.isSavingEdit()) {
      this.isEditModalOpen.set(false);
    }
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

  getInitials(name?: string | null): string {
    if (!name?.trim()) return 'M';
    const parts = name.trim().split(/\s+/);
    return parts.length >= 2
      ? (parts[0][0] + parts[parts.length - 1][0]).toUpperCase()
      : parts[0].slice(0, 2).toUpperCase();
  }

  copyInviteCode(): void {
    const code = this.circle()?.inviteCode;
    if (!code) return;
    navigator.clipboard?.writeText(code).then(
      () => this.toastService.success('Copied!', `Invite code ${code} copied to clipboard.`),
      () => this.toastService.info('Invite Code', code)
    );
  }

  confirmRegenerateCode(): void {
    const c = this.circle();
    if (!c) return;
    this.isRegenerating.set(true);
    this.circleService.regenerateInviteCode(c.id).subscribe({
      next: (res) => {
        this.isRegenerating.set(false);
        this.isRegenModalOpen.set(false);
        this.circle.update(curr => curr ? { ...curr, inviteCode: res.inviteCode } : curr);
        this.toastService.success('Code Regenerated', `New invite code: ${res.inviteCode}. Old code is now invalid.`);
      },
      error: (err) => {
        this.isRegenerating.set(false);
        this.isRegenModalOpen.set(false);
        this.toastService.error('Failed', extractApiError(err, 'Could not regenerate invite code.'));
      }
    });
  }

  openEditModal(): void {
    const c = this.circle();
    if (!c) return;
    this.editName.set(c.name);
    this.editDescription.set(c.description || '');
    this.editCategory.set(c.category || 'Community');
    this.editIsPublic.set(c.isPublic ?? true);
    this.editContribution.set(c.contributionAmount);
    this.editMeetingLabel.set(c.meetingLabel || 'Weekly');
    this.editMaxMembers.set(c.maxMembers ?? 10);
    this.editGracePeriodHours.set(c.gracePeriodHours ?? 24);
    this.editLateFeePercent.set(c.lateFeePercent ?? 0);
    this.editOrganizerFeePercent.set(c.organizerFeePercent ?? 0);
    this.editMeetingLocation.set(c.meetingLocation || '');
    this.editRules.set(c.rules || '');
    this.isEditModalOpen.set(true);
  }

  saveCircleSettings(): void {
    const c = this.circle();
    if (!c) return;
    if (this.editName().trim().length < 2) {
      this.toastService.warning('Validation', 'Circle name must be at least 2 characters.');
      return;
    }
    this.isSavingEdit.set(true);
    this.circleService.updateCircle(c.id, {
      name: this.editName().trim(),
      description: this.editDescription().trim() || undefined,
      category: this.editCategory(),
      isPublic: this.editIsPublic(),
      contributionAmount: Number(this.editContribution()),
      meetingLabel: this.editMeetingLabel(),
      maxMembers: Number(this.editMaxMembers()),
      gracePeriodHours: Number(this.editGracePeriodHours()),
      lateFeePercent: Number(this.editLateFeePercent()),
      organizerFeePercent: Number(this.editOrganizerFeePercent()),
      meetingLocation: this.editMeetingLocation().trim() || undefined,
      rules: this.editRules().trim() || undefined
    }).subscribe({
      next: (updated) => {
        this.isSavingEdit.set(false);
        this.isEditModalOpen.set(false);
        this.circle.set(updated);
        this.toastService.success('Circle Updated', `Settings saved for "${updated.name}".`);
      },
      error: (err) => {
        this.isSavingEdit.set(false);
        this.toastService.error('Update Failed', extractApiError(err, 'Could not update circle settings.'));
      }
    });
  }

  onEditBackdropClick(): void {
    if (!this.isSavingEdit()) {
      this.isEditModalOpen.set(false);
    }
  }

  confirmTogglePause(): void {
    const c = this.circle();
    if (!c) return;
    this.isTogglingPause.set(true);
    const req$ = c.status === 'Paused'
      ? this.circleService.resumeCircle(c.id)
      : this.circleService.pauseCircle(c.id);

    req$.subscribe({
      next: (updated) => {
        this.isTogglingPause.set(false);
        this.isPauseModalOpen.set(false);
        this.circle.set(updated);
        this.toastService.success(
          updated.status === 'Paused' ? 'Circle Paused' : 'Circle Resumed',
          `"${updated.name}" is now ${updated.status}.`
        );
      },
      error: (err) => {
        this.isTogglingPause.set(false);
        this.isPauseModalOpen.set(false);
        this.toastService.error('Action Failed', extractApiError(err, 'Could not update circle status.'));
      }
    });
  }

  confirmCancelCircle(): void {
    const c = this.circle();
    if (!c) return;
    this.isCancelling.set(true);
    this.circleService.cancelCircle(c.id).subscribe({
      next: (updated) => {
        this.isCancelling.set(false);
        this.isCancelModalOpen.set(false);
        this.circle.set(updated);
        this.toastService.warning('Circle Cancelled', `"${updated.name}" cancelled and confirmed open-round contributions refunded.`);
        this.loadCircleData();
      },
      error: (err) => {
        this.isCancelling.set(false);
        this.isCancelModalOpen.set(false);
        this.toastService.error('Cancel Failed', extractApiError(err, 'Could not cancel circle.'));
      }
    });
  }

  confirmLeaveCircle(): void {
    const c = this.circle();
    if (!c) return;
    this.isLeaving.set(true);
    this.circleService.leaveCircle(c.id).subscribe({
      next: () => {
        this.isLeaving.set(false);
        this.isLeaveModalOpen.set(false);
        this.toastService.info('Left Circle', `You left "${c.name}".`);
        this.router.navigate(['/circles']);
      },
      error: (err) => {
        this.isLeaving.set(false);
        this.isLeaveModalOpen.set(false);
        this.toastService.error('Cannot Leave', extractApiError(err, 'Could not leave this circle.'));
      }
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
