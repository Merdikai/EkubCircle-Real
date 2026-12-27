import { describe, it, expect } from 'vitest';
import { EthiopianDatePipe } from './ethiopian-date.pipe';
import { RelativeTimePipe } from './relative-time.pipe';

describe('EthiopianDatePipe', () => {
  const pipe = new EthiopianDatePipe();

  it('should return empty string for null or invalid input', () => {
    expect(pipe.transform(null)).toBe('');
    expect(pipe.transform('not-a-date')).toBe('');
  });

  it('should format a known Gregorian date to Ethiopian Calendar', () => {
    // 2025-09-11 is Meskerem 1, 2018 E.C.
    const result = pipe.transform('2025-09-11T00:00:00Z');
    expect(result).toContain('Meskerem');
    expect(result).toContain('E.C.');
  });
});

describe('RelativeTimePipe', () => {
  const pipe = new RelativeTimePipe();

  it('should format recent dates cleanly', () => {
    expect(pipe.transform(new Date())).toBe('Just now');
    const twoHoursAgo = new Date(Date.now() - 2 * 60 * 60 * 1000);
    expect(pipe.transform(twoHoursAgo)).toBe('2h ago');
  });
});
