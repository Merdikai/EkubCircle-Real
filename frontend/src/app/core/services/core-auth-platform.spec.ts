import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { Component } from '@angular/core';
import { describe, it, expect, beforeEach, afterEach } from 'vitest';
import { NotificationService } from './notification.service';
import { LanguageService } from './language.service';
import { ThemeService } from './theme.service';
import { AuthService } from './auth.service';
import { firstValueFrom } from 'rxjs';

@Component({ standalone: true, template: '' })
class DummyLoginComponent {}

describe('Core Platform Services (Notification, Language, Theme, Auth)', () => {
  let httpMock: HttpTestingController;
  let notifService: NotificationService;
  let langService: LanguageService;
  let themeService: ThemeService;
  let authService: AuthService;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: 'login', component: DummyLoginComponent }])
      ]
    });
    httpMock = TestBed.inject(HttpTestingController);
    notifService = TestBed.inject(NotificationService);
    langService = TestBed.inject(LanguageService);
    themeService = TestBed.inject(ThemeService);
    authService = TestBed.inject(AuthService);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('NotificationService computes unreadCount, deletes, and clears', async () => {
    const p = firstValueFrom(notifService.getNotifications());
    const req = httpMock.expectOne('/api/notifications');
    req.flush([
      { id: 1, title: 'A', message: 'm', type: 'Info', isRead: false, createdAt: '2026-12-29T00:00:00Z' },
      { id: 2, title: 'B', message: 'm', type: 'Info', isRead: true, createdAt: '2026-12-29T00:00:00Z' }
    ]);
    await p;
    expect(notifService.unreadCount()).toBe(1);

    const delPromise = firstValueFrom(notifService.deleteNotification(1));
    const delReq = httpMock.expectOne('/api/notifications/1');
    expect(delReq.request.method).toBe('DELETE');
    delReq.flush(null);
    await delPromise;

    expect(notifService.unreadCount()).toBe(0);
    notifService.clear();
    expect(notifService.notifications()).toHaveLength(0);
  });

  it('LanguageService toggles EN/AM and syncs document lang', () => {
    langService.setLanguage('en');
    expect(langService.isAmharic()).toBe(false);
    langService.toggleLanguage();
    expect(langService.isAmharic()).toBe(true);
    expect(document.documentElement.getAttribute('lang')).toBe('am');
    expect(langService.t().paused).toBeTruthy();
  });

  it('ThemeService toggles light/dark mode cleanly', () => {
    themeService.setTheme('light');
    expect(themeService.isDark()).toBe(false);
    themeService.toggleTheme();
    expect(themeService.isDark()).toBe(true);
  });

  it('AuthService normalizes roles and checks organizer ownership', () => {
    expect(authService.normalizeRole('administrator')).toBe('Admin');
    expect(authService.normalizeRole('organizers')).toBe('Organizer');
    expect(authService.normalizeRole('user')).toBe('Member');

    authService.setAuthenticatedSession({
      token: 'jwt-test-token',
      expiresAt: new Date(Date.now() + 3_600_000).toISOString(),
      user: {
        id: 7,
        fullName: 'Test Org',
        email: 'org@ekub.local',
        role: 'Organizer',
        createdAt: '2026-12-29T00:00:00Z'
      }
    });
    expect(authService.isAuthenticated()).toBe(true);
    expect(authService.isOrganizerOf({ createdByUserId: 7 })).toBe(true);
    expect(authService.isOrganizerOf({ createdByUserId: 99 })).toBe(false);
    authService.logout();
    expect(authService.isAuthenticated()).toBe(false);
  });
});
