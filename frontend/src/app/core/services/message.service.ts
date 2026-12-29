import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { CircleMessage, PostCircleMessageRequest } from '../models';

@Injectable({
  providedIn: 'root'
})
export class MessageService {
  private http = inject(HttpClient);

  getMessages(circleId: number): Observable<CircleMessage[]> {
    return this.http.get<CircleMessage[]>(`/api/circles/${circleId}/messages`);
  }

  postMessage(circleId: number, req: PostCircleMessageRequest): Observable<CircleMessage> {
    return this.http.post<CircleMessage>(`/api/circles/${circleId}/messages`, req);
  }

  editMessage(circleId: number, messageId: number, content: string): Observable<CircleMessage> {
    return this.http.put<CircleMessage>(`/api/circles/${circleId}/messages/${messageId}`, { content });
  }

  togglePinMessage(circleId: number, messageId: number): Observable<CircleMessage> {
    return this.http.post<CircleMessage>(`/api/circles/${circleId}/messages/${messageId}/pin`, {});
  }

  deleteMessage(circleId: number, messageId: number): Observable<void> {
    return this.http.delete<void>(`/api/circles/${circleId}/messages/${messageId}`);
  }
}
