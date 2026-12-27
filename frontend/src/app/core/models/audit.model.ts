export interface AuditLog {
  id: number;
  circleId?: number | null;
  actorUserId?: number | null;
  actorName: string;
  action: string;
  entityType: string;
  entityId?: number | null;
  summary: string;
  severity: 'Info' | 'Success' | 'Warning' | 'Security' | string;
  createdAt: string;
}
