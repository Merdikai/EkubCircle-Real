import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, Validators, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { forkJoin, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { CircleService, MemberService, AuthService } from '../../../core/services';
import { extractApiError } from '../../../core/utils/api-error.util';
import { ToastService, EkubIconComponent } from '../../../shared';

@Component({
  selector: 'app-create-circle',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterModule, EkubIconComponent],
  templateUrl: './create-circle.component.html',
  styleUrls: ['./create-circle.component.css']
})
export class CreateCircleComponent {
  private fb = inject(FormBuilder);
  private circleService = inject(CircleService);
  private memberService = inject(MemberService);
  private authService = inject(AuthService);
  private toastService = inject(ToastService);
  private router = inject(Router);

  currentStep = signal<number>(1);
  isLoading = signal<boolean>(false);

  // Reactive form adhering to domain models
  circleForm: FormGroup;

  invitedMembers = signal<string[]>([]);
  newMemberInput = signal<string>('');

  constructor() {
    const user = this.authService.currentUser();
    const orgEmail = user?.email || '';
    this.invitedMembers.set(orgEmail ? [`${orgEmail} (Organizer)`] : ['You (Organizer)']);

    this.circleForm = this.fb.group({
      name: ['', [Validators.required, Validators.minLength(3)]],
      description: [''],
      category: ['Community', [Validators.required]],
      isPublic: [true],
      maxMembers: [10, [Validators.required, Validators.min(2), Validators.max(200)]],
      contributionAmount: [1000, [Validators.required, Validators.min(100)]],
      gracePeriodHours: [24, [Validators.min(0), Validators.max(720)]],
      lateFeePercent: [0, [Validators.min(0), Validators.max(25)]],
      organizerFeePercent: [0, [Validators.min(0), Validators.max(15)]],
      meetingLocation: [''],
      rules: [''],
      meetingLabel: ['Weekly', [Validators.required]]
    });
  }

  nextStep(): void {
    if (this.currentStep() === 1) {
      if (this.circleForm.invalid) {
        this.circleForm.markAllAsTouched();
        return;
      }
      this.currentStep.set(2);
    } else if (this.currentStep() === 2) {
      this.currentStep.set(3);
    }
  }

  prevStep(): void {
    if (this.currentStep() > 1) {
      this.currentStep.update(s => s - 1);
    }
  }

  addMember(): void {
    const val = this.newMemberInput().trim().toLowerCase();
    const maxMembers = Number(this.circleForm.get('maxMembers')?.value ?? 10);
    if (!val || !val.includes('@')) {
      this.toastService.warning('Invalid Email', 'Please enter a valid registered member email address.');
      return;
    }
    if (this.invitedMembers().length >= maxMembers) {
      this.toastService.warning('Member Limit Reached', `You can invite up to ${maxMembers} members including the organizer.`);
      return;
    }
    if (!this.invitedMembers().includes(val)) {
      this.invitedMembers.update(list => [...list, val]);
      this.newMemberInput.set('');
    }
  }

  removeMember(index: number): void {
    if (index === 0) return; // Cannot remove organizer
    this.invitedMembers.update(list => list.filter((_, i) => i !== index));
  }

  submitCircle(): void {
    if (this.circleForm.invalid) return;

    this.isLoading.set(true);
    const formVal = this.circleForm.value;

    this.circleService.createCircle({
      name: formVal.name.trim(),
      description: formVal.description?.trim() || undefined,
      category: formVal.category,
      isPublic: !!formVal.isPublic,
      maxMembers: Number(formVal.maxMembers),
      contributionAmount: Number(formVal.contributionAmount),
      gracePeriodHours: Number(formVal.gracePeriodHours ?? 24),
      lateFeePercent: Number(formVal.lateFeePercent ?? 0),
      organizerFeePercent: Number(formVal.organizerFeePercent ?? 0),
      meetingLocation: formVal.meetingLocation?.trim() || undefined,
      rules: formVal.rules?.trim() || undefined,
      meetingLabel: formVal.meetingLabel
    }).subscribe({
      next: (created) => {
        const emailsToInvite = this.invitedMembers()
          .slice(1)
          .map(e => e.replace(/\s*\(.*?\)/, '').trim())
          .filter(e => e.length > 0 && e.includes('@'));

        if (emailsToInvite.length === 0) {
          this.isLoading.set(false);
          this.toastService.success('Circle Created', `"${created.name}" is now Forming! Share code ${created.inviteCode || ''}.`);
          this.router.navigate(['/circles', created.id]);
          return;
        }

        const failed: string[] = [];
        const requests = emailsToInvite.map(email =>
          this.memberService.addMember(created.id, { email }).pipe(
            catchError(() => {
              failed.push(email);
              return of(null);
            })
          )
        );

        forkJoin(requests).subscribe(() => {
          this.isLoading.set(false);
          if (failed.length > 0) {
            this.toastService.warning('Circle Created', `"${created.name}" created, but could not add: ${failed.join(', ')}.`);
          } else {
            this.toastService.success('Circle Created', `"${created.name}" is Forming with ${emailsToInvite.length + 1} members!`);
          }
          this.router.navigate(['/circles', created.id]);
        });
      },
      error: (err) => {
        this.isLoading.set(false);
        this.toastService.error('Creation Failed', extractApiError(err, 'Could not create circle. Please try again.'));
      }
    });
  }
}
