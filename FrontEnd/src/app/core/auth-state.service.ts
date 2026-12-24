import { Injectable, PLATFORM_ID, inject, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { User } from './models';

const TOKEN_KEY = 'booktrack.token';
const USER_KEY = 'booktrack.user';

@Injectable({ providedIn: 'root' })
export class AuthStateService {
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  private readonly _token = signal<string | null>(this.readToken());
  private readonly _user = signal<User | null>(this.readUser());

  readonly token = this._token.asReadonly();
  readonly user = this._user.asReadonly();
  readonly sessionMessage = signal<string | null>(null);

  setToken(token: string): void {
    this._token.set(token);
    this._user.set(null);
    if (this.isBrowser) {
      try {
        localStorage.setItem(TOKEN_KEY, token);
        localStorage.removeItem(USER_KEY);
      } catch {
        // storage can be unavailable in private mode; in-memory session still works
      }
    }
  }

  setUser(user: User): void {
    this._user.set(user);
    if (this.isBrowser) {
      try {
        localStorage.setItem(USER_KEY, JSON.stringify(user));
      } catch {
        // ignore storage failures
      }
    }
  }

  clearSessionMessage(): void {
    this.sessionMessage.set(null);
  }

  logout(message?: string): void {
    this._token.set(null);
    this._user.set(null);
    this.sessionMessage.set(message ?? null);
    if (this.isBrowser) {
      try {
        localStorage.removeItem(TOKEN_KEY);
        localStorage.removeItem(USER_KEY);
      } catch {
        // ignore storage failures
      }
    }
  }

  private readToken(): string | null {
    if (!this.isBrowser) {
      return null;
    }
    try {
      return localStorage.getItem(TOKEN_KEY);
    } catch {
      return null;
    }
  }

  private readUser(): User | null {
    if (!this.isBrowser) {
      return null;
    }
    try {
      const raw = localStorage.getItem(USER_KEY);
      if (!raw) {
        return null;
      }
      const parsed: unknown = JSON.parse(raw);
      if (parsed && typeof parsed === 'object' && typeof (parsed as User).id === 'string') {
        return parsed as User;
      }
    } catch {
      // corrupted or unavailable storage
    }
    return null;
  }
}
