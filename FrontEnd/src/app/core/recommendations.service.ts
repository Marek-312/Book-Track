import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { unwrapResult } from './api.utils';
import { Recommendation, Result } from './models';

@Injectable({ providedIn: 'root' })
export class RecommendationsService {
  private readonly http = inject(HttpClient);

  getRecent(n = 10): Observable<Recommendation[]> {
    const params = new HttpParams().set('n', n);
    return this.http
      .get<Result<Recommendation[]>>('/api/recomendations', { params })
      .pipe(map((result) => unwrapResult(result)));
  }
}
