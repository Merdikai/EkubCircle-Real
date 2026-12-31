import { Component, inject, signal, computed, input, effect } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { CircleService, MemberService, AuthService } from '../../core/services';
import { Circle, CircleMember, JoinRequest } from '../../core/models';
import { extractApiError } from '../../core/utils/api-error.util';
import { ToastService, ConfirmationModalComponent, EthiopianDatePipe, EkubIconComponent, CircleNavTabsComponent } from '../../shared';

@Component({
  selector: 'app-members',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule, ConfirmationModalComponent, EthiopianDatePipe, EkubIconComponent, CircleNavTabsComponent],
  templateUrl: './members.component.html',
  styleUrls: ['./members.component.css']
})
export class MembersComponent {
  circleId = input.required<string>();

  private circleService = inject(CircleService);
  private memberService = inject(MemberService);
  authService = inject(AuthService);
  private toastService = inject(ToastService);

  circle = signal<Circle | null>(null);
  members = signal<CircleMember[]>([]);
  joinRequests = signal<JoinRequest[]>([]);
  pendingJoinRequests = computed(() =>
    this.joinRequests().filter(r => r.status === 'Pending')
  );
  isLoading = signal<boolean>(true);
  errorMessage = signal<string>('');

  // Add member input (only in Forming status)
  newMemberEmail = signal<string>('');
  isAdding = signal<boolean>(false);

  // Confirm member removal / request rejection
  memberToRemove = signal<CircleMember | null>(null);
  isRemoving = signal<boolean>(false);
  isReordering = signal<boolean>(false);
  busyRequestIds = signal<Set<number>>(new Set());
  requestToReject = signal<JoinRequest | null>(null);

  receivedCount = computed(() => this.members().filter(m => m.hasReceived).length);
  waitingCount = computed(() => this.members().filter(m => !m.hasReceived).length);

  constructor() {
    effect(() => {
      const id = this.circleId();
      if (id) {
        this.loadData();
      }
    });
  }

  loadData(): void {
    const id = parseInt(this.circleId(), 10);
    if (!id) return;
    this.isLoading.set(true);
    this.errorMessage.set('');

    this.circleService.getCircleById(id).subscribe({
      next: (c) => {
        this.circle.set(c);
        this.loadMembers(id);
        this.loadJoinRequests(id);
      },
      error: (err) => {
        this.circle.set(null);
        this.errorMessage.set(extractApiError(err, 'Could not load circle details.'));
        this.isLoading.set(false);
      }
    });
  }

  loadMembers(id: number): void {
    this.memberService.getCircleMembers(id).subscribe({
      next: (m) => {
        this.members.set(m);
        this.isLoading.set(false);
      },
      error: (err) => {
        this.isLoading.set(false);
        this.toastService.error('Failed', extractApiError(err, 'Could not load members.'));
      }
    });
  }

  loadJoinRequests(id: number): void {
    this.memberService.getJoinRequests(id).subscribe({
      next: (reqs) => this.joinRequests.set(reqs),
      error: () => this.joinRequests.set([])
    });
  }

  addMember(): void {
    const c = this.circle();
    if (!c) return;

    if (c.status !== 'Forming') {
      this.toastService.error('Action Blocked', 'Member list is locked. Cannot add members after circle has started.');
      return;
    }

    const email = this.newMemberEmail().trim();
    if (!email || !email.includes('@')) {
      this.toastService.warning('Validation', 'Please enter a valid registered email address.');
      return;
    }

    this.isAdding.set(true);
    this.memberService.addMember(c.id, { email }).subscribe({
      next: (newM) => {
        this.isAdding.set(false);
        this.members.update(list => [...list, newM]);
        this.newMemberEmail.set('');
        this.toastService.success('Member Added', `${newM.fullName} added as Member #${newM.memberOrder}`);
      },
      error: (err) => {
        this.isAdding.set(false);
        this.toastService.error('Failed', extractApiError(err, 'Could not add member.'));
      }
    });
  }

  getInitials(name?: string | null): string {
    if (!name?.trim()) return 'M';
    const parts = name.trim().split(/\s+/);
    return parts.length >= 2
      ? (parts[0][0] + parts[parts.length - 1][0]).toUpperCase()
      : parts[0].slice(0, 2).toUpperCase();
  }

  moveMember(index: number, direction: -1 | 1): void {
    const c = this.circle();
    const list = [...this.members()];
    const targetIndex = index + direction;
    if (!c || c.status !== 'Forming' || targetIndex < 0 || targetIndex >= list.length) return;

    [list[index], list[targetIndex]] = [list[targetIndex], list[index]];
    const orderedIds = list.map(m => m.id);
    this.isReordering.set(true);

    this.circleService.reorderMembers(c.id, orderedIds).subscribe({
      next: (updated) => {
        this.isReordering.set(false);
        this.members.set(updated);
        this.toastService.success('Order Updated', 'Payout turn order saved.');
      },
      error: (err) => {
        this.isReordering.set(false);
        this.toastService.error('Reorder Failed', extractApiError(err, 'Could not reorder payout sequence.'));
      }
    });
  }

  promptRemoveMember(member: CircleMember): void {
    this.memberToRemove.set(member);
  }

  confirmRemoveMember(): void {
    const c = this.circle();
    const member = this.memberToRemove();
    if (!c || !member) return;

    if (c.status !== 'Forming') {
      this.memberToRemove.set(null);
      this.toastService.error('Action Blocked', 'Cannot remove members after circle has started.');
      return;
    }

    this.isRemoving.set(true);
    this.memberService.removeMember(c.id, member.id).subscribe({
      next: () => {
        this.isRemoving.set(false);
        this.memberToRemove.set(null);
        this.toastService.success('Member Removed', `${member.fullName} was removed and turn order re-indexed.`);
        this.loadMembers(c.id);
      },
      error: (err) => {
        this.isRemoving.set(false);
        this.memberToRemove.set(null);
        this.toastService.error('Failed', extractApiError(err, 'Could not remove member.'));
      }
    });
  }

  isRequestBusy(id: number): boolean {
    return this.busyRequestIds().has(id);
  }

  private setRequestBusy(id: number, busy: boolean): void {
    this.busyRequestIds.update(set => {
      const next = new Set(set);
      if (busy) next.add(id); else next.delete(id);
      return next;
    });
  }

  acceptJoinRequest(req: JoinRequest): void {
    const c = this.circle();
    if (!c) return;

    if (c.status !== 'Forming') {
      this.toastService.error('Action Blocked', 'Cannot accept requests after circle has started.');
      return;
    }

    this.setRequestBusy(req.id, true);
    this.memberService.reviewJoinRequest({ requestId: req.id, action: 'Accept' }).subscribe({
      next: () => {
        this.setRequestBusy(req.id, false);
        this.joinRequests.update(list => list.filter(r => r.id !== req.id));
        this.toastService.success('Request Accepted', `${req.requestedUserName || req.requestedUserEmail || 'Member'} has joined the circle!`);
        this.loadMembers(c.id);
      },
      error: (err) => {
        this.setRequestBusy(req.id, false);
        this.toastService.error('Failed', extractApiError(err, 'Could not accept join request.'));
      }
    });
  }

  promptRejectJoinRequest(req: JoinRequest): void {
    this.requestToReject.set(req);
  }

  confirmRejectJoinRequest(): void {
    const req = this.requestToReject();
    if (!req) return;
    this.setRequestBusy(req.id, true);
    this.memberService.reviewJoinRequest({ requestId: req.id, action: 'Reject' }).subscribe({
      next: () => {
        this.setRequestBusy(req.id, false);
        this.requestToReject.set(null);
        this.joinRequests.update(list => list.filter(r => r.id !== req.id));
        this.toastService.info('Request Rejected', 'Join request was declined.');
      },
      error: (err) => {
        this.setRequestBusy(req.id, false);
        this.requestToReject.set(null);
        this.toastService.error('Failed', extractApiError(err, 'Could not decline join request.'));
      }
    });
  }
}
