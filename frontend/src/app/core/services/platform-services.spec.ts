import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { WalletService } from './wallet.service';
import { AnalyticsService } from './analytics.service';

describe('WalletService & AnalyticsService', () => {
  let walletService: WalletService;
  let analyticsService: AnalyticsService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), WalletService, AnalyticsService]
    });
    walletService = TestBed.inject(WalletService);
    analyticsService = TestBed.inject(AnalyticsService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should fetch wallet summary with optional type filter', () => {
    walletService.getSummary('Deposit').subscribe(res => {
      expect(res.balance).toBe(5000);
    });
    const req = httpMock.expectOne('/api/wallet?type=Deposit');
    expect(req.request.method).toBe('GET');
    req.flush({ balance: 5000, totalDeposited: 5000, totalWithdrawn: 0, totalContributed: 0, totalPayoutsReceived: 0, transactions: [] });
  });

  it('should post deposit to /api/wallet/deposit', () => {
    walletService.deposit({ amount: 1200, channel: 'Telebirr' }).subscribe(tx => {
      expect(tx.channel).toBe('Telebirr');
    });
    const req = httpMock.expectOne('/api/wallet/deposit');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ amount: 1200, channel: 'Telebirr' });
    req.flush({ id: 1, transactionType: 'Deposit', amount: 1200, balanceAfter: 1200, channel: 'Telebirr', category: 'Top-Up', title: 'Deposit', referenceCode: 'REF1', createdAt: '' });
  });

  it('should fetch analytics overview from /api/analytics/overview', () => {
    analyticsService.getOverview().subscribe(data => {
      expect(data.onTimePaymentRate).toBe(95.5);
    });
    const req = httpMock.expectOne('/api/analytics/overview');
    expect(req.request.method).toBe('GET');
    req.flush({
      totalCircles: 2, activeCircles: 1, formingCircles: 1, completedCircles: 0,
      totalContributed: 4000, totalPayoutsDisbursed: 2000, totalReceivedByUser: 0,
      onTimePaymentRate: 95.5, totalPaymentsRecorded: 4, latePaymentsCount: 0,
      walletBalance: 1000, paymentMethods: [], circleProgress: [], monthlyVolume: []
    });
  });
});
