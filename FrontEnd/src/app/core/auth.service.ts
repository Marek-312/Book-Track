import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { Observable, catchError, map, switchMap, tap, throwError } from 'rxjs';
import { AuthStateService } from './auth-state.service';
import { unwrapResult } from './api.utils';
import { LoginResponse, RegisterResponse, Result, User } from './models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly state = inject(AuthStateService);
  private readonly router = inject(Router);

  login(usernameOrEmail: string, password: string): Observable<User> {
    return this.http
      .post<LoginResponse>('/auth/login', { usernameOrEmail, password })
      .pipe(
        switchMap((response) => {
          const token = response?.jwtToken?.value;
          if (!response?.jwtToken?.isSucces || !token) {
            return throwError(
              () => new Error(response?.jwtToken?.error?.message || 'Login failed. Please try again.'),
            );
          }
          this.state.setToken(token);
          return this.refreshMe().pipe(
            catchError((error) => {
              this.state.logout();
              return throwError(() => error);
            }),
          );
        }),
      );
  }

  register(username: string, email: string, password: string): Observable<RegisterResponse> {
    return this.http.post<RegisterResponse>('/auth/register', { username, email, password });
  }

  refreshMe(): Observable<User> {
    return this.http.get<Result<User>>('/auth/me').pipe(
      map((result) => unwrapResult(result)),
      tap((user) => this.state.setUser(user)),
    );
  }

  logout(): void {
    this.state.logout();
    void this.router.navigate(['/login']);
  }
}
