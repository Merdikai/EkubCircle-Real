import { Component, inject, signal, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AuthService, ProfileService, LanguageService, ThemeService } from '../../core/services';
import { extractApiError } from '../../core/utils/api-error.util';
import { ToastService, EtbCurrencyPipe, EthiopianDatePipe } from '../../shared';

@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [CommonModule, FormsModule, EtbCurrencyPipe, EthiopianDatePipe],
  template: `
    <div class="profile-page animate-in">
      <div class="ethiopian-ribbon"></div>

      <section class="ekub-card profile-hero">
        <img
          [src]="avatarUrl() || authService.currentUser()?.avatarUrl || 'https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d?w=150&auto=format&fit=crop&q=80'"
          [alt]="fullName()"
          class="profile-avatar"
        />
        <div class="hero-meta">
          <h2>{{ authService.currentUser()?.fullName }}</h2>
          <p class="text-muted">{{ authService.currentUser()?.email }} • Member since {{ authService.currentUser()?.createdAt | ethiopianDate }}</p>
          <div class="hero-badges">
            <span class="badge badge-active">{{ authService.currentUser()?.role }}</span>
            <span class="badge badge-gold">Wallet: {{ (authService.currentUser()?.walletBalance ?? 0) | etbCurrency }}</span>
          </div>
        </div>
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
              <button type="button" class="btn btn-outline btn-sm" (click)="themeService.toggleTheme()">
                {{ themeService.isDark() ? '☀ Day Mode' : '🌙 Night Mode' }}
              </button>
            </div>
            <div class="pref-row">
              <div>
                <strong>Interface Language</strong>
                <p class="text-muted">Toggle English and Amharic (አማርኛ).</p>
              </div>
              <button type="button" class="btn btn-outline btn-sm" (click)="toggleAndPersistLanguage()">
                {{ languageService.isAmharic() ? '🇪🇹 አማርኛ' : '🇬🇧 English' }}
              </button>
            </div>
          </section>

          <section class="ekub-card form-card">
            <h3>Security & Password</h3>
            <div class="field">
              <label for="prof-curr-pw">Current Password</label>
              <input id="prof-curr-pw" type="password" [ngModel]="currentPassword()" (ngModelChange)="currentPassword.set($event)" />
            </div>
            <div class="field">
              <label for="prof-new-pw">New Password</label>
              <input id="prof-new-pw" type="password" [ngModel]="newPassword()" (ngModelChange)="newPassword.set($event)" placeholder="Minimum 8 characters" />
            </div>
            <div class="field">
              <label for="prof-confirm-pw">Confirm New Password</label>
              <input id="prof-confirm-pw" type="password" [ngModel]="confirmPassword()" (ngModelChange)="confirmPassword.set($event)" />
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
    .profile-hero { display: flex; align-items: center; gap: 22px; flex-wrap: wrap; }
    .profile-avatar { width: 88px; height: 88px; border-radius: 50%; object-fit: cover; border: 3px solid var(--color-accent-gold); }
    .hero-meta h2 { font-size: 24px; font-weight: 800; }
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
  isSaving = signal(false);

  currentPassword = signal('');
  newPassword = signal('');
  confirmPassword = signal('');
  isChangingPw = signal(false);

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
    }).subscribe({ error: () => {} });
  }

  saveProfile(): void {
    if (this.fullName().trim().length < 2) {
      this.toastService.warning('Validation', 'Full name must be at least 2 characters.');
      return;
    }
    this.isSaving.set(true);
    this.profileService.updateProfile({
      fullName: this.fullName().trim(),
      phoneNumber: this.phoneNumber().trim(),
      bio: this.bio().trim(),
      preferredLanguage: this.languageService.currentLang(),
      avatarUrl: this.avatarUrl().trim()
    }).subscribe({
      next: updated => {
        this.isSaving.set(false);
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
