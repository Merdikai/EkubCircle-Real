import { Pipe, PipeTransform } from '@angular/core';

const ETHIOPIAN_MONTHS = [
  'Meskerem', 'Tikimt', 'Hidar', 'Tahsas', 'Tir', 'Yekatit',
  'Megabit', 'Miazia', 'Ginbot', 'Sene', 'Hamle', 'Nehase', 'Pagumen'
];

/**
 * Converts a Gregorian Date/ISO string into an approximate Ethiopian Calendar label
 * using Julian Day Number conversion (e.g., "Tahsas 17, 2019 E.C.").
 */
@Pipe({
  name: 'ethiopianDate',
  standalone: true
})
export class EthiopianDatePipe implements PipeTransform {
  transform(value: string | Date | null | undefined): string {
    if (!value) return '';
    const d = typeof value === 'string' ? new Date(value) : value;
    if (isNaN(d.getTime())) return '';

    const jdn = this.gregorianToJdn(d.getUTCFullYear(), d.getUTCMonth() + 1, d.getUTCDate());
    const era = 1723856;
    const r = ((jdn - era) % 1461 + 1461) % 1461;
    const n = (r % 365) + 365 * Math.floor(r / 1460);
    const year = 4 * Math.floor((jdn - era) / 1461) + Math.floor(r / 365) - Math.floor(r / 1460);
    const month = Math.floor(n / 30) + 1;
    const day = (n % 30) + 1;

    const monthName = ETHIOPIAN_MONTHS[Math.min(Math.max(month - 1, 0), 12)];
    return `${monthName} ${day}, ${year} E.C.`;
  }

  private gregorianToJdn(year: number, month: number, day: number): number {
    const a = Math.floor((14 - month) / 12);
    const y = year + 4800 - a;
    const m = month + 12 * a - 3;
    return day + Math.floor((153 * m + 2) / 5) + 365 * y + Math.floor(y / 4) - Math.floor(y / 100) + Math.floor(y / 400) - 32045;
  }
}
