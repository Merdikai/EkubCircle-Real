import { Injectable, signal, computed } from '@angular/core';

export type SupportedLanguage = 'en' | 'am';

export interface Translations {
  dashboard: string;
  circles: string;
  discover: string;
  analytics: string;
  wallet: string;
  profile: string;
  createCircle: string;
  joinRequests: string;
  notifications: string;
  active: string;
  forming: string;
  completed: string;
  round: string;
  potCollected: string;
  scheduledReceiver: string;
  contributionProgress: string;
  recordPayment: string;
  disbursePot: string;
  fairDraw: string;
  paid: string;
  unpaid: string;
  saveTogether: string;
  searchPlaceholder: string;
  welcome: string;
  exportCsv: string;
  discussion: string;
  auditLog: string;
  deposit: string;
  withdraw: string;
  darkMode: string;
  lightMode: string;
}

const EN_TRANSLATIONS: Translations = {
  dashboard: 'Dashboard',
  circles: 'Circles',
  discover: 'Discover',
  analytics: 'Analytics',
  wallet: 'Wallet',
  profile: 'Profile',
  createCircle: 'Create Circle',
  joinRequests: 'Join Requests',
  notifications: 'Notifications',
  active: 'Active',
  forming: 'Forming',
  completed: 'Completed',
  round: 'Round',
  potCollected: 'Current Pot Collected',
  scheduledReceiver: 'Scheduled Payout Receiver',
  contributionProgress: 'Contribution Progress',
  recordPayment: 'Record Contribution',
  disbursePot: 'Disburse Pot',
  fairDraw: 'Fair Draw Simulator',
  paid: 'Paid',
  unpaid: 'Unpaid',
  saveTogether: 'Save Together, Build Tomorrow',
  searchPlaceholder: 'Search circles, members, or ledger...',
  welcome: 'Welcome',
  exportCsv: 'Export CSV',
  discussion: 'Discussion Board',
  auditLog: 'Audit Trail',
  deposit: 'Deposit',
  withdraw: 'Withdraw',
  darkMode: 'Night Mode',
  lightMode: 'Day Mode'
};

const AM_TRANSLATIONS: Translations = {
  dashboard: 'ዳሽቦርድ',
  circles: 'ዕቁቦች',
  discover: 'ክፍት ዕቁቦች',
  analytics: 'ትንታኔ',
  wallet: 'ቦርሳ (Wallet)',
  profile: 'መገለጫ',
  createCircle: 'አዲስ ዕቁብ ፍጠር',
  joinRequests: 'የመቀላቀያ ጥያቄዎች',
  notifications: 'ማሳወቂያዎች',
  active: 'ንቁ',
  forming: 'በመደራጀት ላይ',
  completed: 'የተጠናቀቀ',
  round: 'ዙር',
  potCollected: 'የተሰበሰበ ጠቅላላ ዕቁብ',
  scheduledReceiver: 'የተራ ተረካቢ',
  contributionProgress: 'የመዋጮ ሂደት',
  recordPayment: 'መዋጮ መዝግብ',
  disbursePot: 'ዕቁቡን አስረክብ',
  fairDraw: 'የዕጣ ማስመሰያ',
  paid: 'ተከፍሏል',
  unpaid: 'አልተከፈለም',
  saveTogether: 'አብረን እንቆጥብ፣ ነገን እንገንባ',
  searchPlaceholder: 'ዕቁቦችን፣ አባላትን ፈልግ...',
  welcome: 'እንኳን ደህና መጡ',
  exportCsv: 'CSV አውርድ',
  discussion: 'የውይይት መድረክ',
  auditLog: 'የኦዲት መዝገብ',
  deposit: 'ገቢ አድርግ',
  withdraw: 'ወጪ አድርግ',
  darkMode: 'የሌሊት ገጽታ',
  lightMode: 'የቀን ገጽታ'
};

@Injectable({
  providedIn: 'root'
})
export class LanguageService {
  private readonly STORAGE_KEY = 'ekub_language_preference';

  currentLang = signal<SupportedLanguage>(this.loadInitialLanguage());

  t = computed<Translations>(() => {
    return this.currentLang() === 'am' ? AM_TRANSLATIONS : EN_TRANSLATIONS;
  });

  isAmharic = computed<boolean>(() => this.currentLang() === 'am');

  toggleLanguage(): void {
    const next: SupportedLanguage = this.currentLang() === 'en' ? 'am' : 'en';
    this.setLanguage(next);
  }

  setLanguage(lang: SupportedLanguage): void {
    this.currentLang.set(lang);
    try {
      localStorage.setItem(this.STORAGE_KEY, lang);
    } catch {}
  }

  private loadInitialLanguage(): SupportedLanguage {
    try {
      const saved = localStorage.getItem(this.STORAGE_KEY);
      if (saved === 'am' || saved === 'en') return saved;
    } catch {}
    return 'en';
  }
}
