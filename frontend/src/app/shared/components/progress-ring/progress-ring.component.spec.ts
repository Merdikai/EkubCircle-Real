import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ProgressRingComponent } from './progress-ring.component';

describe('ProgressRingComponent', () => {
  let fixture: ComponentFixture<ProgressRingComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ProgressRingComponent]
    }).compileComponents();

    fixture = TestBed.createComponent(ProgressRingComponent);
  });

  it('renders clamped percentage and progressbar aria attributes', async () => {
    fixture.componentRef.setInput('value', 75);
    fixture.componentRef.setInput('sublabel', 'Pot');
    await fixture.whenStable();

    const bar = fixture.nativeElement.querySelector('[role="progressbar"]') as HTMLElement;
    expect(bar.getAttribute('aria-valuenow')).toBe('75');
    expect(fixture.nativeElement.textContent).toContain('75%');
    expect(fixture.nativeElement.textContent).toContain('Pot');
  });

  it('clamps out-of-range values to 0 and 100', async () => {
    fixture.componentRef.setInput('value', 140);
    await fixture.whenStable();
    expect(fixture.nativeElement.textContent).toContain('100%');

    fixture.componentRef.setInput('value', -20);
    await fixture.whenStable();
    expect(fixture.nativeElement.textContent).toContain('0%');
  });

  it('maps tone input to design system color variable', async () => {
    fixture.componentRef.setInput('tone', 'emerald');
    await fixture.whenStable();
    const circle = fixture.nativeElement.querySelector('.ring-progress') as SVGCircleElement;
    expect(circle.getAttribute('stroke')).toBe('var(--color-emerald)');
  });
});
