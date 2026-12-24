import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { unwrapResult } from './api.utils';
import { Friend, Result, UserSearchResult } from './models';

@Injectable({ providedIn: 'root' })
export class FriendsService {
  private readonly http = inject(HttpClient);

  getFriends(): Observable<Friend[]> {
    return this.http
      .get<Result<Friend[]>>('/api/friends')
      .pipe(map((result) => unwrapResult(result)));
  }

  getIncomingRequests(): Observable<Friend[]> {
    return this.http
      .get<Result<Friend[]>>('/api/friends/requests')
      .pipe(map((result) => unwrapResult(result)));
  }

  searchUsers(query: string): Observable<UserSearchResult[]> {
    const params = new HttpParams().set('q', query.trim());
    return this.http
      .get<Result<UserSearchResult[]>>('/api/users/search', { params })
      .pipe(map((result) => unwrapResult(result)));
  }

  sendRequest(userId: string): Observable<boolean> {
    return this.http.post<boolean>(`/api/friends/${encodeURIComponent(userId)}/request`, {});
  }

  acceptRequest(userId: string): Observable<boolean> {
    return this.http.post<boolean>(`/api/friends/${encodeURIComponent(userId)}/accept`, {});
  }

  refuseRequest(userId: string): Observable<boolean> {
    return this.http.post<boolean>(`/api/friends/${encodeURIComponent(userId)}/refuse`, {});
  }

  unfollow(userId: string): Observable<boolean> {
    return this.http.post<boolean>(`/api/friends/${encodeURIComponent(userId)}/unfollow`, {});
  }
}
