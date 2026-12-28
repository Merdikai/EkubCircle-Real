import { Component, inject, signal, computed, effect, input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { CircleService, MemberService, AuthService } from '../../core/services';
import { Circle, JoinRequest } from '../../core/models';
import { extractApiError } from '../../core/utils/api-error.util';
import { StatusBadgeComponent, ToastService, EthiopianDatePipe } from '../../shared';

@Component({
  selector: 'app-join-requests',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule, StatusBadgeComponent, EthiopianDatePipe],
  templateUrl: './join-requests.component.html',
  styleUrls: ['./join-requests.component.css']
})
export class JoinRequestsComponent {
  circleId = input<string>();

  private circleService = inject(CircleService);
  private memberService = inject(MemberService);
  authService = inject(AuthService);
  private toastService = inject(ToastService);

  circle = signal<Circle | null>(null);
  circles = signal<Circle[]>([]);
  formingCircles = computed(() => this.circles().filter(c => c.status === 'Forming'));
  requests = signal<JoinRequest[]>([]);
  activeTab = signal<'pending' | 'history'>('pending');
  pendingCount = computed(() => this.requests().filter(r => r.status === 'Pending').length);
  historyCount = computed(() => this.requests().filter(r => r.status !== 'Pending').length);
  visibleRequests = computed(() =>
    this.activeTab() === 'pending'
      ? this.requests().filter(r => r.status === 'Pending')
      : this.requests().filter(r => r.status !== 'Pending')
  );
  isLoading = signal<boolean>(true);

  // Invite Form
  selectedCircleId = signal<number | null>(null);
  inviteEmail = signal<string>('');
  inviteMessage = signal<string>('Would you like to join our Ekub?');
  isSubmittingInvite = signal<boolean>(false);

  constructor() {
    effect(() => {
      // React to route param changes when navigating between circles
      this.circleId();
      this.loadData();
    });
  }

  canRespond(req: JoinRequest): boolean {
    if (req.status !== 'Pending') return false;
    const me = this.authService.currentUser();
    if (!me) return false;
    const isInvitation = req.requestedByUserId !== req.requestedUserId;
    if (isInvitation && req.requestedUserId === me.id) return true;
    const circle = this.circles().find(c => c.id === req.circleId);
    if (circle && this.authService.isOrganizerOf(circle)) return true;
    return this.authService.isAdmin();
  }

  loadData(): void {
    this.isLoading.set(true);
    const id = this.circleId() ? parseInt(this.circleId()!, 10) : undefined;

    this.circleService.getCircles().subscribe({
      next: (list) => {
        this.circles.set(list);
        const forming = list.filter(c => c.status === 'Forming');
        if (id) {
          const found = list.find(c => c.id === id) || null;
          this.circle.set(found);
          this.selectedCircleId.set(found?.status === 'Forming' ? found.id : (forming[0]?.id ?? null));
        } else {
          this.selectedCircleId.set(forming[0]?.id ?? null);
        }
      },
      error: () => {}
    });

    this.memberService.getJoinRequests(id).subscribe({
      next: (reqs) => {
        this.requests.set(reqs);
        this.isLoading.set(false);
      },
      error: (err) => {
        this.isLoading.set(false);
        this.toastService.error('Failed', extractApiError(err, 'Could not load join requests.'));
      }
    });
  }

  sendInvite(): void {
    const rawId = this.selectedCircleId();
    const cId = typeof rawId === 'string' ? parseInt(rawId, 10) : rawId;
    const email = this.inviteEmail().trim();

    if (!cId || !email) {
      this.toastService.warning('Validation', 'Please select a forming circle and enter a recipient email.');
      return;
    }

    this.isSubmittingInvite.set(true);
    this.memberService.createJoinRequest({
      circleId: cId,
      email: email,
      message: this.inviteMessage().trim() || 'Would you like to join our Ekub?'
    }).subscribe({
      next: () => {
        this.isSubmittingInvite.set(false);
        this.inviteEmail.set('');
        this.toastService.success('Invite Sent', `Invitation sent to ${email}!`);
        this.loadData();
      },
      error: (err) => {
        this.isSubmittingInvite.set(false);
        this.toastService.error('Failed', extractApiError(err, 'Could not send invitation.'));
      }
    });
  }

  accept(req: JoinRequest): void {
    this.memberService.reviewJoinRequest({ requestId: req.id, action: 'Accept' }).subscribe({
      next: () => {
        this.requests.update(list => list.map(r => r.id === req.id ? { ...r, status: 'Accepted' } : r));
        this.toastService.success('Accepted', `${req.requestedUserName || req.requestedUserEmail || 'User'} has joined the circle!`);
      },
      error: (err) => {
        this.toastService.error('Action Failed', extractApiError(err, 'Could not accept request.'));
      }
    });
  }

  reject(req: JoinRequest): void {
    this.memberService.reviewJoinRequest({ requestId: req.id, action: 'Reject' }).subscribe({
      next: () => {
        this.requests.update(list => list.map(r => r.id === req.id ? { ...r, status: 'Rejected' } : r));
        this.toastService.info('Declined', 'Join request was declined.');
      },
      error: (err) => {
        this.toastService.error('Action Failed', extractApiError(err, 'Could not decline request.'));
      }
    });
  }
}
