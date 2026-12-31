import { Component, inject, signal, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { AnalyticsService, LanguageService } from '../../core/services';
import { AnalyticsOverview } from '../../core/models';
import { extractApiError } from '../../core/utils/api-error.util';
import { EtbCurrencyPipe, StatusBadgeComponent, EkubIconComponent } from '../../shared';

@Component({
  selector: 'app-analytics-dashboard',
  standalone: true,
  imports: [CommonModule, RouterModule, EtbCurrencyPipe, StatusBadgeComponent, EkubIconComponent],
  template: `
    <div class="analytics-page animate-in">
      <div class="ethiopian-ribbon"></div>
      <div class="page-head">
        <div>
          <span class="eyebrow"><app-ekub-icon name="chart" [size]="14"></app-ekub-icon> Financial Intelligence</span>
          <h2>{{ languageService.t().analytics }}</h2>
          <p class="text-muted">Live metrics across your circles, payment timeliness, channels, and pot volume.</p>
        </div>
        <button type="button" class="btn btn-outline btn-sm" [disabled]="isLoading()" (click)="load()">
          <app-ekub-icon name="refresh" [size]="14"></app-ekub-icon>
          <span>Refresh Insights</span>
        </button>
      </div>

      @if (isLoading()) {
        <div class="kpi-grid">
          @for (i of [1,2,3,4]; track i) {
            <div class="skeleton-box" style="height: 118px;"></div>
          }
        </div>
      } @else if (errorMessage()) {
        <div class="ekub-card" style="text-align:center; padding:40px 24px;">
          <h3>Could not load analytics</h3>
          <p class="text-muted" style="margin:8px 0 16px;">{{ errorMessage() }}</p>
          <button type="button" class="btn btn-primary btn-sm" (click)="load()">Retry</button>
        </div>
      } @else if (data()) {
        @if (data()!.totalCircles === 0) {
          <div class="ekub-card empty-analytics">
            <app-ekub-icon name="chart" [size]="32"></app-ekub-icon>
            <h3>No Circle Data Yet</h3>
            <p class="text-muted">Join or create an Ekub circle to track live contribution timeliness, channels, and payouts.</p>
            <a routerLink="/discover" class="btn btn-primary btn-sm">Discover Circles</a>
          </div>
        } @else {
        <!-- KPI Cards -->
        <section class="kpi-grid">
          <div class="ekub-card kpi-card kpi-hero">
            <span class="kpi-label">Total Volume Contributed</span>
            <strong class="kpi-value tabular-nums">{{ data()!.totalContributed | etbCurrency }}</strong>
            <span class="kpi-sub">{{ data()!.totalPaymentsRecorded }} verified contributions</span>
          </div>
          <div class="ekub-card kpi-card">
            <span class="kpi-label">On-Time Payment Rate</span>
            <strong class="kpi-value text-success tabular-nums">
              {{ data()!.totalPaymentsRecorded > 0 ? data()!.onTimePaymentRate + '%' : 'N/A' }}
            </strong>
            <span class="kpi-sub">
              {{ data()!.totalPaymentsRecorded > 0 ? data()!.latePaymentsCount + ' late flag(s) recorded' : 'No payments recorded yet' }}
            </span>
          </div>
          <div class="ekub-card kpi-card">
            <span class="kpi-label">Total Pots Disbursed</span>
            <strong class="kpi-value text-burgundy tabular-nums">{{ data()!.totalPayoutsDisbursed | etbCurrency }}</strong>
            <span class="kpi-sub">You received {{ data()!.totalReceivedByUser | etbCurrency }}</span>
          </div>
          <div class="ekub-card kpi-card">
            <span class="kpi-label">Active / Total Circles</span>
            <strong class="kpi-value tabular-nums">{{ data()!.activeCircles }} / {{ data()!.totalCircles }}</strong>
            <span class="kpi-sub">{{ data()!.completedCircles }} completed • {{ data()!.formingCircles }} forming</span>
          </div>
        </section>

        <!-- Charts Grid -->
        <section class="charts-grid">
          <!-- Monthly Volume Accessible Bar Chart -->
          <div class="ekub-card chart-card">
            <div class="chart-header">
              <h3>Monthly Volume (Contributions vs Payouts)</h3>
              <div class="legend">
                <span><i class="dot dot-burgundy"></i> Contributions</span>
                <span><i class="dot dot-gold"></i> Payouts</span>
              </div>
            </div>
            <div class="chart-scale-meta text-muted tabular-nums">
              Scale: 0 — {{ getChartMax() | etbCurrency }}
            </div>
            <div class="bar-chart" role="img" aria-label="Monthly contributions and payouts bar chart">
              @for (m of data()!.monthlyVolume; track m.label) {
                <div class="bar-group">
                  <div class="bars-pair">
                    <div
                      class="bar bar-contrib"
                      [style.height.%]="getBarHeight(m.contributions)"
                      [title]="m.label + ' Contributions: ETB ' + m.contributions"
                      [attr.aria-label]="m.label + ' Contributions ETB ' + m.contributions"
                    >
                      @if (m.contributions > 0) {
                        <span class="bar-val tabular-nums">{{ formatCompact(m.contributions) }}</span>
                      }
                    </div>
                    <div
                      class="bar bar-payout"
                      [style.height.%]="getBarHeight(m.payouts)"
                      [title]="m.label + ' Payouts: ETB ' + m.payouts"
                      [attr.aria-label]="m.label + ' Payouts ETB ' + m.payouts"
                    >
                      @if (m.payouts > 0) {
                        <span class="bar-val tabular-nums">{{ formatCompact(m.payouts) }}</span>
                      }
                    </div>
                  </div>
                  <span class="bar-label">{{ m.label }}</span>
                </div>
              }
            </div>
          </div>

          <!-- Payment Channel Breakdown -->
          <div class="ekub-card chart-card">
            <div class="chart-header">
              <h3>Payment Channels Breakdown</h3>
              <span class="badge badge-gold">Ethiopia Channels</span>
            </div>
            @if (data()!.paymentMethods.length === 0) {
              <p class="text-muted" style="padding: 24px 0;">No contributions recorded yet.</p>
            } @else {
              <div class="channels-list">
                @for (pm of data()!.paymentMethods; track pm.method) {
                  <div class="channel-row">
                    <div class="channel-meta">
                      <strong>{{ pm.method }}</strong>
                      <span class="text-muted">{{ pm.count }} tx • {{ pm.totalAmount | etbCurrency }} ({{ pm.percentage }}%)</span>
                    </div>
                    <div class="channel-track">
                      <div class="channel-fill" [style.width.%]="pm.percentage"></div>
                    </div>
                  </div>
                }
              </div>
            }
          </div>
        </section>

        <!-- Circle Completion Progress -->
        <section class="ekub-card">
          <h3 style="margin-bottom: 16px;">Circle Lifecycle Progress</h3>
          <div class="progress-list">
            @for (cp of data()!.circleProgress; track cp.circleId) {
              <a [routerLink]="['/circles', cp.circleId]" class="progress-row">
                <div class="p-info">
                  <strong>{{ cp.name }}</strong>
                  <div class="p-tags">
                    <span class="badge badge-gold">{{ cp.category }}</span>
                    <app-status-badge [status]="cp.status"></app-status-badge>
                  </div>
                </div>
                <div class="p-meter">
                  <div class="p-track">
                    <div class="p-fill" [style.width.%]="cp.completionPercent"></div>
                  </div>
                  <span class="p-nums">{{ cp.completedRounds }} / {{ cp.totalRounds || 0 }} rounds ({{ cp.completionPercent }}%)</span>
                </div>
                <div class="p-pot font-bold text-burgundy">
                  {{ cp.totalPotValue | etbCurrency }}
                </div>
              </a>
            }
          </div>
        </section>
        }
      }
    </div>
  `,
  styles: [`
    .analytics-page { display: flex; flex-direction: column; gap: 22px; max-width: 1400px; margin: 0 auto; }
    .page-head { display: flex; justify-content: space-between; align-items: flex-end; gap: 16px; flex-wrap: wrap; }
    .eyebrow { display: inline-flex; align-items: center; gap: 6px; font-size: 12px; font-weight: 700; text-transform: uppercase; color: var(--color-accent-gold); letter-spacing: 0.7px; }
    .empty-analytics { text-align: center; padding: 48px 24px; display: flex; flex-direction: column; align-items: center; gap: 10px; }
    .chart-scale-meta { font-size: 11.5px; margin-top: -10px; }
    .bar { position: relative; }
    .bar-val { position: absolute; top: -18px; left: 50%; transform: translateX(-50%); font-size: 10px; font-weight: 700; color: var(--color-text-muted); white-space: nowrap; }
    .page-head h2 { font-size: 26px; font-weight: 800; margin: 2px 0; }
    .kpi-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 16px; }
    .kpi-card { display: flex; flex-direction: column; gap: 6px; padding: 20px; border-top: 3px solid var(--color-accent-gold); }
    .kpi-hero {
      background:
        radial-gradient(circle at 86% 18%, rgba(240, 203, 114, 0.24), transparent 46%),
        var(--gradient-hero);
      color: #fff;
      border: none;
    }
    .kpi-hero .kpi-label, .kpi-hero .kpi-sub { color: rgba(255,255,255,0.82); }
    .kpi-hero .kpi-value { color: #fff; font-family: var(--font-display); }
    .kpi-label { font-size: 11.5px; font-weight: 700; color: var(--color-text-muted); text-transform: uppercase; letter-spacing: 0.45px; }
    .kpi-value { font-family: var(--font-display); font-size: 26px; font-weight: 800; color: var(--color-text-main); font-variant-numeric: tabular-nums; }
    .text-success { color: var(--color-status-success); }
    .kpi-sub { font-size: 12.5px; color: var(--color-text-muted); }
    .charts-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(min(100%, 300px), 1fr)); gap: 20px; }
    .chart-card { display: flex; flex-direction: column; gap: 18px; }
    .chart-header { display: flex; justify-content: space-between; align-items: center; gap: 10px; flex-wrap: wrap; }
    .legend { display: flex; gap: 12px; font-size: 12px; color: var(--color-text-muted); }
    .dot { display: inline-block; width: 10px; height: 10px; border-radius: 3px; margin-right: 4px; }
    .dot-burgundy { background: var(--color-primary); }
    .dot-gold { background: var(--color-accent-gold); }
    .bar-chart {
      display: flex; justify-content: space-around; align-items: flex-end; height: 224px;
      padding: 22px 10px 6px;
      border-bottom: 1.5px solid var(--color-border-strong);
      background-image: linear-gradient(to top, var(--color-border-subtle) 1px, transparent 1px);
      background-size: 100% 44px;
      gap: 10px; overflow-x: auto;
    }
    .bar-group { display: flex; flex-direction: column; align-items: center; gap: 8px; flex: 1; height: 100%; justify-content: flex-end; }
    .bars-pair { display: flex; align-items: flex-end; gap: 6px; height: 165px; width: 100%; justify-content: center; }
    .bar { width: 22px; min-height: 4px; border-radius: 6px 6px 0 0; transition: height 0.5s cubic-bezier(0.22, 1, 0.36, 1); }
    .bar-contrib { background: var(--gradient-hero); }
    .bar-payout { background: var(--gradient-gold); }
    .bar-label { font-size: 12px; color: var(--color-text-muted); font-weight: 600; }
    .channels-list { display: flex; flex-direction: column; gap: 14px; }
    .channel-meta { display: flex; justify-content: space-between; font-size: 13px; margin-bottom: 6px; }
    .channel-track, .p-track { height: 8px; background: var(--color-surface-muted); border-radius: var(--radius-full); overflow: hidden; }
    .channel-fill { height: 100%; background: var(--gradient-hero); border-radius: var(--radius-full); transition: width 0.5s ease; }
    .progress-list { display: flex; flex-direction: column; gap: 12px; }
    .progress-row {
      display: grid; grid-template-columns: 1.5fr 1.6fr auto; gap: 16px; align-items: center;
      padding: 14px 16px; border-radius: var(--radius-md); background: var(--color-surface-muted);
      border: 1px solid var(--color-border-subtle); transition: border-color 0.18s ease, transform 0.18s ease;
    }
    .progress-row:hover { border-color: var(--color-primary); transform: translateX(3px); }
    .p-tags { display: flex; gap: 6px; margin-top: 4px; flex-wrap: wrap; }
    .p-meter { display: flex; flex-direction: column; gap: 4px; }
    .p-fill { height: 100%; background: var(--gradient-gold); border-radius: var(--radius-full); }
    .p-nums { font-size: 12px; color: var(--color-text-muted); }
    @media (max-width: 720px) {
      .progress-row { grid-template-columns: 1fr; }
    }
  `]
})
export class AnalyticsDashboardComponent implements OnInit {
  private analyticsService = inject(AnalyticsService);
  languageService = inject(LanguageService);

  data = signal<AnalyticsOverview | null>(null);
  isLoading = signal(true);
  errorMessage = signal('');

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.isLoading.set(true);
    this.errorMessage.set('');
    this.analyticsService.getOverview().subscribe({
      next: res => {
        this.data.set(res);
        this.isLoading.set(false);
      },
      error: (err) => {
        this.isLoading.set(false);
        this.errorMessage.set(extractApiError(err, 'Unable to retrieve analytics metrics right now. Please try again.'));
      }
    });
  }

  getChartMax(): number {
    const d = this.data();
    if (!d) return 0;
    return Math.max(0, ...d.monthlyVolume.map(m => Math.max(m.contributions, m.payouts)));
  }

  formatCompact(val: number): string {
    if (val >= 1000000) return `${(val / 1000000).toFixed(1)}M`;
    if (val >= 1000) return `${Math.round(val / 1000)}k`;
    return `${Math.round(val)}`;
  }

  getBarHeight(val: number): number {
    const max = Math.max(1, this.getChartMax());
    return Math.max(val > 0 ? 12 : 3, Math.round((val / max) * 100));
  }
}
