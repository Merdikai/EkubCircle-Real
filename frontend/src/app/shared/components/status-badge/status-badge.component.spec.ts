import { ComponentFixture, TestBed } from '@angular/core/testing';
import { StatusBadgeComponent } from './status-badge.component';

describe('StatusBadgeComponent', () => {
  let fixture: ComponentFixture<StatusBadgeComponent>;
  let component: StatusBadgeComponent;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [StatusBadgeComponent]
    }).compileComponents();

    fixture = TestBed.createComponent(StatusBadgeComponent);
    component = fixture.componentInstance;
  });

  it('renders PaidOut as "Paid Out" with badge-paidout class', () => {
    fixture.componentRef.setInput('status', 'PaidOut');
    fixture.detectChanges();
    expect(component.displayLabel).toBe('Paid Out');
    expect(component.badgeClass).toBe('badge-paidout');
    expect(fixture.nativeElement.textContent.trim()).toBe('Paid Out');
  });

  it('normalizes multi-word statuses into kebab-case CSS classes', () => {
    fixture.componentRef.setInput('status', 'Paid Out');
    fixture.detectChanges();
    expect(component.badgeClass).toBe('badge-paid-out');
  });

  it('marks Paused and Cancelled badges distinctly', () => {
    fixture.componentRef.setInput('status', 'Paused');
    fixture.detectChanges();
    expect(component.badgeClass).toBe('badge-paused');

    fixture.componentRef.setInput('status', 'Cancelled');
    fixture.detectChanges();
    expect(component.badgeClass).toBe('badge-cancelled');
  });

  it('hides decorative badge dot from screen readers', () => {
    fixture.componentRef.setInput('status', 'Active');
    fixture.detectChanges();
    const dot = fixture.nativeElement.querySelector('.badge-dot');
    expect(dot?.getAttribute('aria-hidden')).toBe('true');
  });
});
