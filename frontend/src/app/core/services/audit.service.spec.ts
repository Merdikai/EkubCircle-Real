import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { describe, it, expect, beforeEach, afterEach } from 'vitest';
import { firstValueFrom } from 'rxjs';
import { AuditService } from './audit.service';

describe('AuditService', () => {
  let httpMock: HttpTestingController;
  let service: AuditService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), AuditService]
    });
    httpMock = TestBed.inject(HttpTestingController);
    service = TestBed.inject(AuditService);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('passes severity filter to getCircleAuditLogs and omits All', async () => {
    const p1 = firstValueFrom(service.getCircleAuditLogs(4, 25, 'Security'));
    const r1 = httpMock.expectOne(r => r.url.endsWith('/api/circles/4/audit-logs'));
    expect(r1.request.params.get('severity')).toBe('Security');
    expect(r1.request.params.get('limit')).toBe('25');
    r1.flush([]);
    await p1;

    const p2 = firstValueFrom(service.getCircleAuditLogs(4, 50, 'All'));
    const r2 = httpMock.expectOne(r => r.url.endsWith('/api/circles/4/audit-logs'));
    expect(r2.request.params.has('severity')).toBe(false);
    r2.flush([]);
    await p2;
  });

  it('requests CSV blob from /api/audit-logs/export with filters', async () => {
    const p = firstValueFrom(service.exportAuditLogsCsv(9, 'Warning'));
    const req = httpMock.expectOne(r => r.url.endsWith('/api/audit-logs/export'));
    expect(req.request.method).toBe('GET');
    expect(req.request.responseType).toBe('blob');
    expect(req.request.params.get('circleId')).toBe('9');
    expect(req.request.params.get('severity')).toBe('Warning');
    req.flush(new Blob(['id,action\n'], { type: 'text/csv' }));
    const blob = await p;
    expect(blob.size).toBeGreaterThan(0);
  });
});
