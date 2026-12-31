import { Component, inject, signal, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AuthService, ProfileService, LanguageService, ThemeService } from '../../core/services';
import { extractApiError } from '../../core/utils/api-error.util';
import { ToastService, EtbCurrencyPipe, EthiopianDatePipe, EkubIconComponent } from '../../shared';

@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [CommonModule, FormsModule, EtbCurrencyPipe, EthiopianDatePipe, EkubIconComponent],
  template: `
    <div class="profile-page animate-in">
      <div class="ethiopian-ribbon"></div>

      <section class="page-hero-surface profile-hero">
        @if (hasValidAvatar()) {
          <img [src]="authService.currentUser()!.avatarUrl" alt="Profile avatar" class="profile-avatar-img" (error)="avatarFailed.set(true)" />
        } @else {
          <div class="avatar-initials profile-avatar avatar-gold" aria-hidden="true">
            {{ getInitials(authService.currentUser()?.fullName) }}
          </div>
        }
        <div class="hero-meta">
          <h2>{{ authService.currentUser()?.fullName }}</h2>
          <p class="hero-email-line">{{ authService.currentUser()?.email }} • Member since {{ authService.currentUser()?.createdAt | ethiopianDate }}</p>
          <div class="hero-badges">
            <span class="badge badge-gold">{{ authService.currentUser()?.role }}</span>
            <span class="hero-stat-pill tabular-nums">Wallet: {{ (authService.currentUser()?.walletBalance ?? 0) | etbCurrency }}</span>
            <span class="hero-stat-pill tabular-nums">{{ authService.currentUser()?.completedCirclesCount ?? 0 }} Completed</span>
            <span class="hero-stat-pill tabular-nums">{{ authService.currentUser()?.latePaymentCount ?? 0 }} Late</span>
          </div>
        </div>
        <button type="button" class="btn hero-signout-btn btn-sm signout-btn" (click)="authService.logout()">
          <app-ekub-icon name="logout" [size]="15"></app-ekub-icon>
          <span>Sign Out</span>
        </button>
      </section>

      <div class="settings-grid">
        <!-- Edit Profile -->
        <section class="ekub-card form-card">
          <h3>Account Profile</h3>
          <div class="field">
            <label for="prof-full-name">Full Name</label>
            <input id="prof-full-name" type="text" [ngModel]="fullName()" (ngModelChange)="fullName.set($event)" />
          </div>
          <div class="field">
            <label for="prof-phone">Phone Number (ET)</label>
            <input id="prof-phone" type="tel" [ngModel]="phoneNumber()" (ngModelChange)="phoneNumber.set($event)" placeholder="+2519..." />
          </div>
          <div class="field">
            <label for="prof-bio">Short Bio</label>
            <textarea id="prof-bio" rows="3" [ngModel]="bio()" (ngModelChange)="bio.set($event)" placeholder="Tell your circle members about yourself..."></textarea>
          </div>
          <div class="field">
            <label for="prof-avatar">Avatar URL</label>
            <input id="prof-avatar" type="url" [ngModel]="avatarUrl()" (ngModelChange)="avatarUrl.set($event)" placeholder="https://..." />
          </div>
          <button type="button" class="btn btn-primary" [disabled]="isSaving()" (click)="saveProfile()">
            {{ isSaving() ? 'Saving...' : 'Save Profile Changes' }}
          </button>
        </section>

        <!-- Preferences & Security -->
        <div class="side-col">
          <section class="ekub-card form-card">
            <h3>Appearance & Language</h3>
            <div class="pref-row">
              <div>
                <strong>Theme Mode</strong>
                <p class="text-muted">Switch between Warm Parchment and Obsidian Night.</p>
              </div>
              <button type="button" class="btn btn-outline btn-sm icon-btn" (click)="themeService.toggleTheme()">
                <app-ekub-icon [name]="themeService.isDark() ? 'sun' : 'moon'" [size]="15"></app-ekub-icon>
                <span>{{ themeService.isDark() ? 'Day Mode' : 'Night Mode' }}</span>
              </button>
            </div>
            <div class="pref-row">
              <div>
                <strong>Interface Language</strong>
                <p class="text-muted">Toggle English and Amharic (አማርኛ).</p>
              </div>
              <button type="button" class="btn btn-outline btn-sm icon-btn" (click)="toggleAndPersistLanguage()">
                <app-ekub-icon name="globe" [size]="15"></app-ekub-icon>
                <span>{{ languageService.isAmharic() ? 'አማርኛ (AM)' : 'English (EN)' }}</span>
              </button>
            </div>
          </section>

          <section class="ekub-card form-card">
            <h3>Security & Password</h3>
            <div class="field">
              <label for="prof-curr-pw">Current Password</label>
              <div class="pw-wrap">
                <input id="prof-curr-pw" [type]="showCurrentPw() ? 'text' : 'password'" [ngModel]="currentPassword()" (ngModelChange)="currentPassword.set($event)" />
                <button type="button" class="pw-toggle" (click)="showCurrentPw.set(!showCurrentPw())" [attr.aria-label]="showCurrentPw() ? 'Hide password' : 'Show password'">
                  <app-ekub-icon [name]="showCurrentPw() ? 'eye-off' : 'eye'" [size]="16"></app-ekub-icon>
                </button>
              </div>
            </div>
            <div class="field">
              <label for="prof-new-pw">New Password</label>
              <div class="pw-wrap">
                <input id="prof-new-pw" [type]="showNewPw() ? 'text' : 'password'" [ngModel]="newPassword()" (ngModelChange)="newPassword.set($event)" placeholder="Minimum 8 characters" />
                <button type="button" class="pw-toggle" (click)="showNewPw.set(!showNewPw())" [attr.aria-label]="showNewPw() ? 'Hide password' : 'Show password'">
                  <app-ekub-icon [name]="showNewPw() ? 'eye-off' : 'eye'" [size]="16"></app-ekub-icon>
                </button>
              </div>
              @if (newPassword() && newPassword().length < 8) {
                <span class="pw-error">New password must be at least 8 characters.</span>
              }
            </div>
            <div class="field">
              <label for="prof-confirm-pw">Confirm New Password</label>
              <input id="prof-confirm-pw" [type]="showNewPw() ? 'text' : 'password'" [ngModel]="confirmPassword()" (ngModelChange)="confirmPassword.set($event)" />
              @if (confirmPassword() && newPassword() !== confirmPassword()) {
                <span class="pw-error">Passwords do not match.</span>
              }
            </div>
            <button type="button" class="btn btn-secondary" [disabled]="isChangingPw()" (click)="updatePassword()">
              {{ isChangingPw() ? 'Updating...' : 'Update Password' }}
            </button>
          </section>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .profile-page { display: flex; flex-direction: column; gap: 20px; max-width: 1100px; margin: 0 auto; }
    .profile-hero { display: flex; align-items: center; gap: 22px; flex-wrap: wrap; position: relative; }
    .profile-hero > * { position: relative; z-index: 2; }
    .profile-avatar, .profile-avatar-img { width: 84px; height: 84px; font-size: 30px; border: 3px solid rgba(240, 203, 114, 0.75); border-radius: 50%; object-fit: cover; flex-shrink: 0; }
    .hero-meta { flex: 1; min-width: 0; }
    .hero-meta h2 { font-family: var(--font-display); font-size: 26px; font-weight: 800; color: #ffffff; }
    .hero-email-line { font-size: 13px; color: rgba(255, 255, 255, 0.8); margin-top: 2px; }
    .hero-stat-pill {
      display: inline-flex; align-items: center; padding: 4px 10px; border-radius: var(--radius-full);
      background: rgba(0, 0, 0, 0.24); border: 1px solid rgba(255, 255, 255, 0.18);
      color: #f7f0e6; font-size: 11.5px; font-weight: 700;
    }
    .hero-signout-btn { background: rgba(255, 255, 255, 0.14); border: 1px solid rgba(255, 255, 255, 0.3); color: #ffffff; }
    .hero-signout-btn:hover { background: rgba(255, 255, 255, 0.24); color: #ffffff; }
    .signout-btn { margin-left: auto; }
    .icon-btn { display: inline-flex; align-items: center; gap: 6px; }
    .pw-wrap { position: relative; display: flex; }
    .pw-wrap input { flex: 1; padding-right: 40px; }
    .pw-toggle { position: absolute; right: 6px; top: 50%; transform: translateY(-50%); background: transparent; border: none; color: var(--color-text-muted); cursor: pointer; padding: 4px; display: inline-flex; }
    .pw-error { font-size: 11.5px; color: var(--color-status-danger); font-weight: 600; }
    .hero-badges { display: flex; gap: 8px; margin-top: 8px; flex-wrap: wrap; }
    .settings-grid { display: grid; grid-template-columns: 1.2fr 1fr; gap: 20px; }
    .side-col { display: flex; flex-direction: column; gap: 20px; }
    .form-card { display: flex; flex-direction: column; gap: 14px; }
    .field { display: flex; flex-direction: column; gap: 6px; }
    .field label { font-size: 12.5px; font-weight: 700; color: var(--color-text-muted); }
    .field input, .field textarea {
      padding: 10px 12px; border-radius: var(--radius-md); border: 1px solid var(--color-border-strong);
      background: var(--color-surface-muted); color: var(--color-text-main);
    }
    .pref-row { display: flex; justify-content: space-between; align-items: center; gap: 12px; padding: 12px; background: var(--color-surface-muted); border-radius: var(--radius-md); flex-wrap: wrap; }
    .pref-row p { font-size: 12px; }
    @media (max-width: 820px) { .settings-grid { grid-template-columns: 1fr; } }
  `]
})
export class ProfileComponent implements OnInit {
  authService = inject(AuthService);
  languageService = inject(LanguageService);
  themeService = inject(ThemeService);
  private profileService = inject(ProfileService);
  private toastService = inject(ToastService);

  fullName = signal('');
  phoneNumber = signal('');
  bio = signal('');
  avatarUrl = signal('');
  avatarFailed = signal(false);
  isSaving = signal(false);

  currentPassword = signal('');
  newPassword = signal('');
  confirmPassword = signal('');
  showCurrentPw = signal(false);
  showNewPw = signal(false);
  isChangingPw = signal(false);

  hasValidAvatar(): boolean {
    const url = this.authService.currentUser()?.avatarUrl?.trim();
    return !this.avatarFailed() && !!url && /^https:\/\//i.test(url);
  }

  getInitials(name?: string | null): string {
    if (!name?.trim()) return 'M';
    const parts = name.trim().split(/\s+/);
    return parts.length >= 2 ? (parts[0][0] + parts[parts.length - 1][0]).toUpperCase() : parts[0].slice(0, 2).toUpperCase();
  }

  ngOnInit(): void {
    this.syncFromUser();
    this.authService.refreshCurrentUser().subscribe({
      next: () => this.syncFromUser(),
      error: () => {}
    });
  }

  private syncFromUser(): void {
    const user = this.authService.currentUser();
    if (user) {
      this.fullName.set(user.fullName || '');
      this.phoneNumber.set(user.phoneNumber || '');
      this.bio.set(user.bio || '');
      this.avatarUrl.set(user.avatarUrl || '');
      this.avatarFailed.set(false);
    }
  }

  toggleAndPersistLanguage(): void {
    this.languageService.toggleLanguage();
    const user = this.authService.currentUser();
    if (!user) return;
    this.profileService.updateProfile({
      fullName: this.fullName().trim() || user.fullName,
      phoneNumber: this.phoneNumber().trim(),
      bio: this.bio().trim(),
      preferredLanguage: this.languageService.currentLang(),
      avatarUrl: this.avatarUrl().trim()
    }).subscribe({
      error: (err) => this.toastService.error('Sync Failed', extractApiError(err, 'Language changed locally, but could not save preference.'))
    });
  }

  saveProfile(): void {
    if (this.fullName().trim().length < 2) {
      this.toastService.warning('Validation', 'Full name must be at least 2 characters.');
      return;
    }
    const avatar = this.avatarUrl().trim();
    if (avatar && !/^https:\/\//i.test(avatar)) {
      this.toastService.warning('Invalid Avatar URL', 'Avatar URL must begin with https://.');
      return;
    }
    this.isSaving.set(true);
    this.profileService.updateProfile({
      fullName: this.fullName().trim(),
      phoneNumber: this.phoneNumber().trim(),
      bio: this.bio().trim(),
      preferredLanguage: this.languageService.currentLang(),
      avatarUrl: avatar
    }).subscribe({
      next: updated => {
        this.isSaving.set(false);
        this.avatarFailed.set(false);
        this.authService.updateUserProfile(updated);
        this.toastService.success('Profile Updated', 'Your account settings were saved to the database.');
      },
      error: err => {
        this.isSaving.set(false);
        this.toastService.error('Update Failed', extractApiError(err, 'Could not update profile.'));
      }
    });
  }

  updatePassword(): void {
    if (!this.currentPassword() || this.newPassword().length < 8) {
      this.toastService.warning('Validation', 'Enter current password and a new password (min 8 characters).');
      return;
    }
    if (this.newPassword() !== this.confirmPassword()) {
      this.toastService.warning('Mismatch', 'New password and confirmation do not match.');
      return;
    }
    this.isChangingPw.set(true);
    this.profileService.changePassword({
      currentPassword: this.currentPassword(),
      newPassword: this.newPassword()
    }).subscribe({
      next: () => {
        this.isChangingPw.set(false);
        this.currentPassword.set('');
        this.newPassword.set('');
        this.confirmPassword.set('');
        this.toastService.success('Security Updated', 'Your password was changed successfully.');
      },
      error: err => {
        this.isChangingPw.set(false);
        this.toastService.error('Failed', extractApiError(err, 'Could not change password.'));
      }
    });
  }
}
