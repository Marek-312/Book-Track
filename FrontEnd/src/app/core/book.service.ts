import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { unwrapResult } from './api.utils';
import { Book, CreateBookPayload, MyBook, Result } from './models';

@Injectable({ providedIn: 'root' })
export class BookService {
  private readonly http = inject(HttpClient);

  getBooks(query = ''): Observable<Book[]> {
    const params = new HttpParams().set('q', query.trim());
    return this.http
      .get<Result<Book[]>>('/api/books', { params })
      .pipe(map((result) => unwrapResult(result)));
  }

  getTopRatings(n = 10): Observable<{ id: string; score: number }[]> {
    const params = new HttpParams().set('n', n);
    return this.http
      .get<Result<Record<string, string>>>('/api/books/top-rated', { params })
      .pipe(
        map((result) => {
          const value = unwrapResult(result) ?? {};
          return Object.entries(value).map(([id, score]) => ({ id, score: Number(score) }));
        }),
      );
  }

  getBook(id: string): Observable<Book> {
    return this.http
      .get<Result<Book>>(`/api/books/${encodeURIComponent(id)}`)
      .pipe(map((result) => unwrapResult(result)));
  }

  getMyBooks(): Observable<MyBook[]> {
    return this.http
      .get<Result<MyBook[]>>('/api/books/mine')
      .pipe(map((result) => unwrapResult(result)));
  }

  createBook(payload: CreateBookPayload): Observable<boolean> {
    return this.http
      .post<Result<boolean>>('/api/books/create-book', payload)
      .pipe(map((result) => unwrapResult(result)));
  }

  wantToRead(bookId: string): Observable<boolean> {
    return this.http
      .post<Result<boolean>>(`/api/books/${encodeURIComponent(bookId)}/want-to-read`, {})
      .pipe(map((result) => unwrapResult(result)));
  }

  startReading(bookId: string): Observable<boolean> {
    return this.http
      .post<Result<boolean>>(`/api/books/${encodeURIComponent(bookId)}/start-reading`, {})
      .pipe(map((result) => unwrapResult(result)));
  }

  finishReading(
    bookId: string,
    payload: { rating?: number | null; rateText?: string | null } = {},
  ): Observable<boolean> {
    return this.http
      .post<Result<boolean>>(`/api/books/${encodeURIComponent(bookId)}/finish-reading`, payload)
      .pipe(map((result) => unwrapResult(result)));
  }

  rateBook(bookId: string, rating: number): Observable<boolean> {
    return this.http
      .post<Result<boolean>>(`/api/books/${encodeURIComponent(bookId)}/rating`, rating)
      .pipe(map((result) => unwrapResult(result)));
  }
}
