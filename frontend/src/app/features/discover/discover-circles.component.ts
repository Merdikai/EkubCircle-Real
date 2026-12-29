import { Component, inject, signal, OnInit, HostListener } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { CircleService, MemberService, LanguageService } from '../../core/services';
import { Circle } from '../../core/models';
import { extractApiError } from '../../core/utils/api-error.util';
import { EtbCurrencyPipe, StatusBadgeComponent, ToastService, EthiopianDatePipe } from '../../shared';

@Component({
  selector: 'app-discover-circles',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, EtbCurrencyPipe, StatusBadgeComponent, EthiopianDatePipe],
  template: `
    <div class="discover-page animate-in">
      <div class="ethiopian-ribbon"></div>

      <section class="discover-hero">
        <div class="hero-copy">
          <span class="hero-eyebrow">🌍 Community Marketplace</span>
          <h2>{{ languageService.t().discover }}</h2>
          <p>Browse trusted, open forming Ekub circles across Ethiopia and the diaspora. Submit a request to join before the roster locks.</p>
        </div>
        <div class="hero-search-bar">
          <input
            type="text"
            [ngModel]="search()"
            (ngModelChange)="search.set($event)"
            (keyup.enter)="loadCircles()"
            placeholder="Search by circle name or goal..."
            aria-label="Search open circles"
          />
          @if (search()) {
            <button type="button" class="btn btn-outline btn-sm" (click)="search.set(''); loadCircles()" aria-label="Clear search">Clear</button>
          }
          <button type="button" class="btn btn-gold" (click)="loadCircles()">Search</button>
        </div>
      </section>

      <!-- Join Private Circle by Invite Code -->
      <section class="ekub-card invite-code-bar">
        <div class="invite-code-info">
          <strong>🔑 {{ languageService.t().joinByCode }}</strong>
          <span class="text-muted">Have a shareable code like EK-ARAT-2026? Join a private or forming circle instantly.</span>
        </div>
        <div class="invite-code-form">
          <input
            type="text"
            [ngModel]="inviteCode()"
            (ngModelChange)="inviteCode.set($event.toUpperCase())"
            (keyup.enter)="joinByCode()"
            placeholder="EK-XXXX-XXXX"
            aria-label="Circle invite code"
          />
          <button type="button" class="btn btn-primary btn-sm" [disabled]="isJoiningCode() || !inviteCode().trim()" (click)="joinByCode()">
            {{ isJoiningCode() ? 'Joining...' : 'Join Circle' }}
          </button>
        </div>
      </section>

      <div class="category-chips">
        @for (cat of categories; track cat) {
          <button
            class="chip-btn"
            [class.active]="selectedCategory() === cat"
            (click)="selectCategory(cat)"
          >
            {{ cat }}
          </button>
        }
      </div>

      @if (isLoading()) {
        <div class="discover-grid">
          @for (s of [1,2,3]; track s) {
            <div class="skeleton-box" style="height: 250px;"></div>
          }
        </div>
      } @else if (circles().length === 0) {
        <div class="ekub-card empty-box">
          <img src="assets/images/ekub-rosette.svg" alt="Ekub rosette" width="60" height="60" />
          <h3>No Open Circles Found</h3>
          <p class="text-muted">Try switching category filters or create a new forming circle to invite others.</p>
          <a routerLink="/circles" class="btn btn-outline btn-sm">View My Circles</a>
        </div>
      } @else {
        <div class="discover-grid">
          @for (c of circles(); track c.id) {
            <article class="ekub-card discover-card">
              <div class="card-top">
                <span class="badge badge-gold">{{ c.category || 'Community' }}</span>
                <app-status-badge [status]="c.status"></app-status-badge>
              </div>
              <h3 class="card-title">{{ c.name }}</h3>
              <p class="card-desc">{{ c.description || 'Community rotating savings circle accepting new trusted members.' }}</p>
              @if (c.meetingLocation) {
                <span class="loc-tag">📍 {{ c.meetingLocation }}</span>
              }

              <div class="meta-grid">
                <div>
                  <span class="meta-label">Contribution</span>
                  <strong class="text-burgundy">{{ c.contributionAmount | etbCurrency }}</strong>
                </div>
                <div>
                  <span class="meta-label">Schedule</span>
                  <strong>{{ c.meetingLabel }}</strong>
                </div>
                <div>
                  <span class="meta-label">Seats Filled</span>
                  <strong>{{ c.memberCount ?? 1 }} / {{ c.maxMembers ?? 10 }}</strong>
                </div>
                <div>
                  <span class="meta-label">Target Pot</span>
                  <strong>{{ (c.contributionAmount * (c.maxMembers ?? 10)) | etbCurrency }}</strong>
                </div>
              </div>

              <div class="seat-bar">
                <div class="seat-fill" [style.width.%]="getSeatPercent(c)"></div>
              </div>

              <div class="card-footer">
                <div class="organizer-meta">
                  <span>By <strong>{{ c.createdByUserName || 'Organizer' }}</strong></span>
                  <span class="text-muted">{{ c.createdAt | ethiopianDate }}</span>
                </div>
                @if (c.isCurrentUserMember) {
                  <a [routerLink]="['/circles', c.id]" class="btn btn-outline btn-sm">Already Joined →</a>
                } @else if (c.hasPendingJoinRequest) {
                  <span class="badge badge-pending">Request Pending</span>
                } @else {
                  <button class="btn btn-primary btn-sm" (click)="openJoinModal(c)">Request to Join</button>
                }
              </div>
            </article>
          }
        </div>
      }

      @if (activeCircle()) {
        <div class="modal-overlay" (click)="activeCircle.set(null)">
          <div class="modal-box ekub-card" role="dialog" aria-modal="true" aria-label="Request to join circle" (click)="$event.stopPropagation()">
            <h3>Request to Join "{{ activeCircle()!.name }}"</h3>
            <p class="text-muted">Introduce yourself to organizer {{ activeCircle()!.createdByUserName }}.</p>
            <label for="discover-join-msg" style="font-size:12.5px; font-weight:600; color:var(--color-text-muted);">Introduction Message</label>
            <textarea
              id="discover-join-msg"
              rows="3"
              [ngModel]="requestMessage()"
              (ngModelChange)="requestMessage.set($event)"
              placeholder="Hi! I would love to join this savings circle..."
            ></textarea>
            <div class="modal-btns">
              <button type="button" class="btn btn-outline" [disabled]="isSending()" (click)="activeCircle.set(null)">Cancel</button>
              <button type="button" class="btn btn-primary" [disabled]="isSending()" (click)="submitRequest()">
                {{ isSending() ? 'Sending...' : 'Send Join Request' }}
              </button>
            </div>
          </div>
        </div>
      }
    </div>
  `,
  styles: [`
    .discover-page { display: flex; flex-direction: column; gap: 20px; max-width: 1400px; margin: 0 auto; }
    .discover-hero {
      background: var(--gradient-hero);
      color: #fff;
      padding: 28px 32px;
      border-radius: var(--radius-xl);
      display: flex;
      justify-content: space-between;
      align-items: center;
      gap: 24px;
      flex-wrap: wrap;
      box-shadow: var(--shadow-lg);
    }
    .hero-eyebrow { font-size: 12px; font-weight: 700; text-transform: uppercase; letter-spacing: 0.8px; color: #f5dfb0; }
    .hero-copy h2 { font-size: 28px; font-weight: 800; margin: 6px 0; color: #fff !important; }
    .hero-copy p { max-width: 540px; opacity: 0.9; font-size: 14px; }
    .hero-search-bar { display: flex; gap: 8px; flex: 1; min-width: 0; width: 100%; max-width: 420px; flex-wrap: wrap; }
    .hero-search-bar input {
      flex: 1; min-width: 160px; padding: 10px 14px; border-radius: var(--radius-md); border: none;
      background: rgba(255,255,255,0.95); color: #1b191d;
    }
    .invite-code-bar { display: flex; justify-content: space-between; align-items: center; gap: 16px; flex-wrap: wrap; padding: 16px 22px; }
    .invite-code-info { display: flex; flex-direction: column; gap: 2px; font-size: 13.5px; }
    .invite-code-form { display: flex; gap: 8px; flex-wrap: wrap; align-items: center; }
    .invite-code-form input {
      padding: 8px 12px; border-radius: var(--radius-md); border: 1px solid var(--color-border-strong);
      background: var(--color-surface-muted); color: var(--color-text-main); font-weight: 700; letter-spacing: 0.6px; width: 180px;
    }
    .category-chips { display: flex; gap: 8px; flex-wrap: wrap; }
    .chip-btn {
      padding: 7px 16px; border-radius: var(--radius-full); border: 1px solid var(--color-border-strong);
      background: var(--color-surface-card); color: var(--color-text-muted); font-weight: 600; cursor: pointer;
      transition: all 0.18s ease;
    }
    .chip-btn.active { background: var(--color-primary); color: #fff; border-color: var(--color-primary); }
    .discover-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(min(100%, 280px), 1fr)); gap: 20px; }
    .discover-card { display: flex; flex-direction: column; gap: 14px; }
    .discover-card:hover { transform: translateY(-3px); border-color: var(--color-primary-border); }
    .card-top { display: flex; justify-content: space-between; align-items: center; }
    .card-title { font-size: 18px; font-weight: 800; color: var(--color-text-main); }
    .card-desc { font-size: 13.5px; color: var(--color-text-muted); min-height: 40px; }
    .loc-tag { font-size: 12px; color: var(--color-secondary); font-weight: 600; }
    .meta-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 12px; padding: 12px; background: var(--color-surface-muted); border-radius: var(--radius-md); }
    .meta-label { display: block; font-size: 11px; color: var(--color-text-light); text-transform: uppercase; letter-spacing: 0.4px; }
    .seat-bar { height: 6px; background: var(--color-surface-muted); border-radius: var(--radius-full); overflow: hidden; }
    .seat-fill { height: 100%; background: var(--gradient-gold); border-radius: var(--radius-full); transition: width 0.4s ease; }
    .card-footer { display: flex; justify-content: space-between; align-items: center; margin-top: auto; padding-top: 8px; border-top: 1px solid var(--color-border-subtle); gap: 8px; flex-wrap: wrap; }
    .organizer-meta { display: flex; flex-direction: column; font-size: 12px; }
    .empty-box { text-align: center; padding: 48px 24px; display: flex; flex-direction: column; align-items: center; gap: 12px; }
    .modal-overlay { position: fixed; inset: 0; background: rgba(0,0,0,0.55); display: flex; align-items: center; justify-content: center; z-index: var(--z-modal, 1100); padding: 16px; }
    .modal-box { max-width: 460px; width: 100%; max-height: 90dvh; overflow-y: auto; display: flex; flex-direction: column; gap: 14px; }
    .modal-box textarea { width: 100%; padding: 10px 12px; border-radius: var(--radius-md); border: 1px solid var(--color-border-strong); background: var(--color-surface-muted); color: var(--color-text-main); }
    .modal-btns { display: flex; justify-content: flex-end; gap: 10px; }
    @media (max-width: 520px) { .discover-hero { padding: 20px; } .invite-code-form, .invite-code-form input { width: 100%; } }
  `]
})
export class DiscoverCirclesComponent implements OnInit {
  private circleService = inject(CircleService);
  private memberService = inject(MemberService);
  private toastService = inject(ToastService);
  private router = inject(Router);
  languageService = inject(LanguageService);

  categories = ['All', 'Community', 'Tech', 'Business', 'Family', 'Diaspora', 'Emergency'];
  selectedCategory = signal('All');
  search = signal('');
  inviteCode = signal('');
  isJoiningCode = signal(false);
  circles = signal<Circle[]>([]);
  isLoading = signal(true);

  activeCircle = signal<Circle | null>(null);
  requestMessage = signal('Hello! I would love to join this Ekub circle and contribute consistently.');
  isSending = signal(false);

  @HostListener('document:keydown.escape')
  onEscape(): void {
    if (this.activeCircle() && !this.isSending()) {
      this.activeCircle.set(null);
    }
  }

  joinByCode(): void {
    const code = this.inviteCode().trim().toUpperCase();
    if (!code) return;
    this.isJoiningCode.set(true);
    this.circleService.joinByInviteCode(code).subscribe({
      next: circle => {
        this.isJoiningCode.set(false);
        this.inviteCode.set('');
        this.toastService.success('Joined Circle!', `Welcome to "${circle.name}"!`);
        this.router.navigate(['/circles', circle.id]);
      },
      error: err => {
        this.isJoiningCode.set(false);
        this.toastService.error('Invalid Code', extractApiError(err, 'Could not join circle with that code.'));
      }
    });
  }

  ngOnInit(): void {
    this.loadCircles();
  }

  selectCategory(cat: string): void {
    this.selectedCategory.set(cat);
    this.loadCircles();
  }

  loadCircles(): void {
    this.isLoading.set(true);
    this.circleService.discoverCircles(this.selectedCategory(), this.search()).subscribe({
      next: list => {
        this.circles.set(list);
        this.isLoading.set(false);
      },
      error: (err) => {
        this.isLoading.set(false);
        this.toastService.error('Error', extractApiError(err, 'Could not load open circles.'));
      }
    });
  }

  getSeatPercent(c: Circle): number {
    const max = c.maxMembers || 10;
    const count = c.memberCount || 0;
    return Math.min(100, Math.round((count / max) * 100));
  }

  openJoinModal(c: Circle): void {
    this.activeCircle.set(c);
  }

  submitRequest(): void {
    const circle = this.activeCircle();
    if (!circle) return;
    this.isSending.set(true);
    this.memberService.createJoinRequest({
      circleId: circle.id,
      message: this.requestMessage().trim()
    }).subscribe({
      next: () => {
        this.isSending.set(false);
        this.activeCircle.set(null);
        this.toastService.success('Request Sent!', `Your request to join "${circle.name}" is pending organizer review.`);
        this.loadCircles();
      },
      error: err => {
        this.isSending.set(false);
        this.toastService.error('Cannot Join', extractApiError(err, 'Could not submit join request.'));
      }
    });
  }
}
