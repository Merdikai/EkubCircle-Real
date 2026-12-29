import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { describe, it, expect, beforeEach, afterEach } from 'vitest';
import { firstValueFrom } from 'rxjs';
import { CircleService } from './circle.service';
import { CreateCircleRequest } from '../models';

describe('CircleService (HTTP Mock Spec)', () => {
  let httpMock: HttpTestingController;
  let service: CircleService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), CircleService]
    });

    httpMock = TestBed.inject(HttpTestingController);
    service = TestBed.inject(CircleService);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('getCircles() issues GET /api/circles and maps the response', async () => {
    const resultPromise = firstValueFrom(service.getCircles());

    const req = httpMock.expectOne(r => r.url.endsWith('/api/circles'));
    expect(req.request.method).toBe('GET');

    req.flush([
      {
        id: 1,
        name: 'Addis Tech Ekub',
        status: 'Active',
        contributionAmount: 5000,
        meetingLabel: 'Monthly',
        targetAmount: 50000,
        memberCount: 10
      },
      {
        id: 2,
        name: 'Bole Family Savings',
        status: 'Forming',
        contributionAmount: 2000,
        meetingLabel: 'Weekly',
        targetAmount: 20000,
        memberCount: 5
      }
    ]);

    const circles = await resultPromise;
    expect(circles).toHaveLength(2);
    expect(circles[0].name).toBe('Addis Tech Ekub');
    expect(circles[1].status).toBe('Forming');
  });

  it('getCircleById(id) issues GET /api/circles/{id}', async () => {
    const resultPromise = firstValueFrom(service.getCircleById(10));

    const req = httpMock.expectOne(r => r.url.endsWith('/api/circles/10'));
    expect(req.request.method).toBe('GET');

    req.flush({
      id: 10,
      name: 'Addis Community Circle',
      status: 'Active',
      contributionAmount: 3000,
      meetingLabel: 'Weekly',
      targetAmount: 30000
    });

    const circle = await resultPromise;
    expect(circle.id).toBe(10);
    expect(circle.name).toBe('Addis Community Circle');
  });

  it('createCircle(request) issues POST /api/circles with payload', async () => {
    const request: CreateCircleRequest = {
      name: 'New Hawassa Circle',
      contributionAmount: 4000,
      meetingLabel: 'Bi-Weekly'
    };

    const resultPromise = firstValueFrom(service.createCircle(request));

    const req = httpMock.expectOne(r => r.url.endsWith('/api/circles'));
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(request);

    req.flush({
      id: 99,
      ...request,
      status: 'Forming',
      memberCount: 1
    });

    const created = await resultPromise;
    expect(created.id).toBe(99);
    expect(created.name).toBe('New Hawassa Circle');
    expect(created.status).toBe('Forming');
  });

  it('startCircle(id) issues POST /api/circles/{id}/start', async () => {
    const resultPromise = firstValueFrom(service.startCircle(15));

    const req = httpMock.expectOne(r => r.url.endsWith('/api/circles/15/start'));
    expect(req.request.method).toBe('POST');

    req.flush({
      id: 15,
      name: 'Started Circle',
      status: 'Active',
      totalRounds: 5,
      members: []
    });

    const res = await resultPromise;
    expect(res.id).toBe(15);
    expect(res.status).toBe('Active');
    expect(res.totalRounds).toBe(5);
  });

  it('joinByInviteCode(code) issues POST /api/circles/join-by-code', async () => {
    const resultPromise = firstValueFrom(service.joinByInviteCode('EK-TEST-2026'));

    const req = httpMock.expectOne(r => r.url.endsWith('/api/circles/join-by-code'));
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ inviteCode: 'EK-TEST-2026' });

    req.flush({
      id: 22,
      name: 'Private Invite Ekub',
      status: 'Forming',
      inviteCode: 'EK-TEST-2026'
    });

    const res = await resultPromise;
    expect(res.id).toBe(22);
    expect(res.inviteCode).toBe('EK-TEST-2026');
  });

  it('updateCircle(id, payload) issues PUT /api/circles/{id} including meetingLocation and rules', async () => {
    const resultPromise = firstValueFrom(service.updateCircle(10, {
      name: 'Updated Circle',
      meetingLocation: 'Bole Café',
      rules: 'Pay before 6 PM'
    }));

    const req = httpMock.expectOne(r => r.url.endsWith('/api/circles/10'));
    expect(req.request.method).toBe('PUT');
    expect(req.request.body.meetingLocation).toBe('Bole Café');
    expect(req.request.body.rules).toBe('Pay before 6 PM');
    req.flush({ id: 10, name: 'Updated Circle', status: 'Forming' });

    const res = await resultPromise;
    expect(res.name).toBe('Updated Circle');
  });

  it('reorderMembers, regenerateInviteCode, cancelCircle, and leaveCircle target expected endpoints', async () => {
    const reorderP = firstValueFrom(service.reorderMembers(7, [3, 1, 2]));
    const reorderReq = httpMock.expectOne(r => r.url.endsWith('/api/circles/7/members/reorder'));
    expect(reorderReq.request.method).toBe('PUT');
    expect(reorderReq.request.body).toEqual({ orderedMemberIds: [3, 1, 2] });
    reorderReq.flush([]);
    await reorderP;

    const regenP = firstValueFrom(service.regenerateInviteCode(7));
    const regenReq = httpMock.expectOne(r => r.url.endsWith('/api/circles/7/regenerate-code'));
    expect(regenReq.request.method).toBe('POST');
    regenReq.flush({ inviteCode: 'EK-NEW-9999' });
    expect((await regenP).inviteCode).toBe('EK-NEW-9999');

    const cancelP = firstValueFrom(service.cancelCircle(7));
    const cancelReq = httpMock.expectOne(r => r.url.endsWith('/api/circles/7/cancel'));
    expect(cancelReq.request.method).toBe('POST');
    cancelReq.flush({ id: 7, status: 'Cancelled' });
    expect((await cancelP).status).toBe('Cancelled');

    const leaveP = firstValueFrom(service.leaveCircle(7));
    const leaveReq = httpMock.expectOne(r => r.url.endsWith('/api/circles/7/leave'));
    expect(leaveReq.request.method).toBe('POST');
    leaveReq.flush(null);
    await leaveP;
  });
});
