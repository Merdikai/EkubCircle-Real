import { RelativeTimePipe } from './relative-time.pipe';

describe('RelativeTimePipe', () => {
  const pipe = new RelativeTimePipe();

  it('returns empty string for null or empty input', () => {
    expect(pipe.transform(null)).toBe('');
    expect(pipe.transform(undefined)).toBe('');
    expect(pipe.transform('')).toBe('');
  });

  it('formats recent timestamps as Just now or minutes ago', () => {
    const nowIso = new Date(Date.now() - 15_000).toISOString();
    expect(pipe.transform(nowIso)).toBe('Just now');

    const fiveMinAgo = new Date(Date.now() - 5 * 60_000).toISOString();
    expect(pipe.transform(fiveMinAgo)).toBe('5m ago');
  });

  it('formats hour and day offsets cleanly', () => {
    const threeHoursAgo = new Date(Date.now() - 3 * 3_600_000).toISOString();
    expect(pipe.transform(threeHoursAgo)).toBe('3h ago');

    const twoDaysAgo = new Date(Date.now() - 2 * 86_400_000).toISOString();
    expect(pipe.transform(twoDaysAgo)).toBe('2d ago');
  });
});
