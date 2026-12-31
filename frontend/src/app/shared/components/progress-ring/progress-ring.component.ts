import { Component, input, computed } from '@angular/core';

@Component({
  selector: 'app-progress-ring',
  standalone: true,
  template: `
    <div
      class="ring-wrap"
      role="progressbar"
      [attr.aria-valuenow]="clampedValue()"
      aria-valuemin="0"
      aria-valuemax="100"
      [attr.aria-label]="label()"
      [style.width.px]="size()"
      [style.height.px]="size()"
    >
      <svg [attr.width]="size()" [attr.height]="size()" [attr.viewBox]="'0 0 ' + size() + ' ' + size()" class="ring-svg">
        <circle
          class="ring-track"
          [attr.cx]="center()"
          [attr.cy]="center()"
          [attr.r]="radius()"
          [attr.stroke-width]="stroke()"
        />
        <circle
          class="ring-progress"
          [attr.cx]="center()"
          [attr.cy]="center()"
          [attr.r]="radius()"
          [attr.stroke-width]="stroke()"
          [attr.stroke]="strokeColor()"
          [attr.stroke-dasharray]="circumference()"
          [attr.stroke-dashoffset]="dashOffset()"
        />
      </svg>
      <div class="ring-center">
        <span class="ring-pct tabular-nums">{{ clampedValue() }}%</span>
        @if (sublabel()) {
          <span class="ring-sub">{{ sublabel() }}</span>
        }
      </div>
    </div>
  `,
  styles: [`
    :host { display: inline-flex; flex-shrink: 0; }
    .ring-wrap { position: relative; display: inline-flex; align-items: center; justify-content: center; }
    .ring-svg { transform: rotate(-90deg); display: block; }
    .ring-track { fill: none; stroke: var(--color-border-subtle); }
    .ring-progress {
      fill: none;
      stroke-linecap: round;
      transition: stroke-dashoffset 0.55s cubic-bezier(0.22, 1, 0.36, 1);
    }
    .ring-center {
      position: absolute;
      inset: 0;
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      text-align: center;
      pointer-events: none;
    }
    .ring-pct {
      font-family: var(--font-display);
      font-size: 16px;
      font-weight: 800;
      color: var(--color-text-main);
      line-height: 1;
    }
    .ring-sub {
      font-size: 9.5px;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.4px;
      color: var(--color-text-muted);
      margin-top: 2px;
    }
  `]
})
export class ProgressRingComponent {
  value = input<number>(0);
  size = input<number>(84);
  stroke = input<number>(7);
  tone = input<'primary' | 'gold' | 'emerald' | 'blue'>('primary');
  label = input<string>('Completion progress');
  sublabel = input<string>('');

  clampedValue = computed(() => Math.max(0, Math.min(100, Math.round(this.value()))));
  center = computed(() => this.size() / 2);
  radius = computed(() => (this.size() - this.stroke()) / 2);
  circumference = computed(() => 2 * Math.PI * this.radius());
  dashOffset = computed(() => this.circumference() * (1 - this.clampedValue() / 100));

  strokeColor = computed(() => {
    switch (this.tone()) {
      case 'gold': return 'var(--color-accent-gold)';
      case 'emerald': return 'var(--color-emerald)';
      case 'blue': return 'var(--color-secondary)';
      default: return 'var(--color-primary)';
    }
  });
}
