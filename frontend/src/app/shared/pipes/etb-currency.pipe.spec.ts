import { describe, it, expect } from 'vitest';
import { EtbCurrencyPipe } from './etb-currency.pipe';

describe('EtbCurrencyPipe', () => {
  const pipe = new EtbCurrencyPipe();

  it('formats numbers with ETB prefix and commas', () => {
    expect(pipe.transform(1000)).toBe('ETB 1,000');
    expect(pipe.transform(12500.5)).toBe('ETB 12,500.5');
  });

  it('handles null, undefined, empty string, and invalid input safely', () => {
    expect(pipe.transform(null)).toBe('ETB 0');
    expect(pipe.transform(undefined)).toBe('ETB 0');
    expect(pipe.transform('')).toBe('ETB 0');
    expect(pipe.transform('abc')).toBe('ETB 0');
  });
});
