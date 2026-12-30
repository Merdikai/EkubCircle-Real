import { Component, inject, signal, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, Validators, ReactiveFormsModule } from '@angular/forms';
import { Router, ActivatedRoute } from '@angular/router';
import { AuthService } from '../../../core/services';
import { extractApiError } from '../../../core/utils/api-error.util';
import { EkubIconComponent } from '../../../shared';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, EkubIconComponent],
  templateUrl: './login.component.html',
  styleUrls: ['./login.component.css']
})
export class LoginComponent implements OnInit {
  private fb = inject(FormBuilder);
  private authService = inject(AuthService);
  private router = inject(Router);
  private route = inject(ActivatedRoute);

  authMode = signal<'login' | 'register'>('login');
  loginForm: FormGroup;
  registerForm: FormGroup;
  showPassword = signal(false);
  isLoading = signal(false);
  errorMessage = signal<string | null>(null);
  infoMessage = signal<string | null>(null);

  constructor() {
    this.loginForm = this.fb.group({
      email: ['', [Validators.required, Validators.email]],
      password: ['', [Validators.required, Validators.minLength(8)]]
    });

    this.registerForm = this.fb.group({
      fullName: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(150)]],
      email: ['', [Validators.required, Validators.email]],
      phoneNumber: ['', [Validators.required, Validators.pattern(/^\+?[0-9\s\-]{9,20}$/)]],
      password: ['', [Validators.required, Validators.minLength(8), Validators.maxLength(72)]],
      role: ['Member', [Validators.required]]
    });
  }

  ngOnInit(): void {
    if (this.route.snapshot.queryParams['reason'] === 'expired') {
      this.infoMessage.set('Your session has expired. Please sign in again to continue.');
    }
  }

  setMode(mode: 'login' | 'register'): void {
    this.authMode.set(mode);
    this.errorMessage.set(null);
    this.infoMessage.set(null);
    this.showPassword.set(false);
  }

  togglePasswordVisibility(): void {
    this.showPassword.update(v => !v);
  }

  onLogin(): void {
    if (this.loginForm.invalid) {
      this.loginForm.markAllAsTouched();
      return;
    }

    this.isLoading.set(true);
    this.errorMessage.set(null);
    this.infoMessage.set(null);

    const { email, password } = this.loginForm.value;

    this.authService.loginApi({ email: (email || '').trim(), password }).subscribe({
      next: () => {
        this.isLoading.set(false);
        const returnUrl = this.route.snapshot.queryParams['returnUrl'] || '/dashboard';
        this.router.navigateByUrl(returnUrl);
      },
      error: (err) => {
        this.isLoading.set(false);
        if (err.status === 0) {
          this.errorMessage.set('Unable to reach the EkubCircle server. Please check your connection and try again.');
          return;
        }
        this.errorMessage.set(extractApiError(err, 'Invalid email or password. Please check your credentials.'));
      }
    });
  }

  onRegister(): void {
    if (this.registerForm.invalid) {
      this.registerForm.markAllAsTouched();
      return;
    }

    this.isLoading.set(true);
    this.errorMessage.set(null);

    const formVal = this.registerForm.value;

    this.authService.registerApi({
      fullName: formVal.fullName.trim(),
      email: formVal.email.trim(),
      phoneNumber: formVal.phoneNumber.trim(),
      password: formVal.password,
      role: formVal.role
    }).subscribe({
      next: () => {
        this.isLoading.set(false);
        const returnUrl = this.route.snapshot.queryParams['returnUrl'] || '/dashboard';
        this.router.navigateByUrl(returnUrl);
      },
      error: (err) => {
        this.isLoading.set(false);
        if (err.status === 0) {
          this.errorMessage.set('Unable to reach the EkubCircle server. Please check your connection and try again.');
          return;
        }
        this.errorMessage.set(extractApiError(err, 'Failed to create account. Please try again.'));
      }
    });
  }
}
