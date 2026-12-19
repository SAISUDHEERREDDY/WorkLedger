import { Injectable, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { tap } from 'rxjs';
import { TokenResponse } from './models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly key = 'workledger.session';
  readonly session = signal<TokenResponse | null>(this.readSession());

  constructor(private readonly http: HttpClient) {}

  login(email: string, password: string) {
    return this.http.post<TokenResponse>('/api/auth/login', { email, password }).pipe(tap(value => this.setSession(value)));
  }

  register(displayName: string, email: string, password: string) {
    return this.http.post<TokenResponse>('/api/auth/register', { displayName, email, password })
      .pipe(tap(value => this.setSession(value)));
  }

  logout() {
    sessionStorage.removeItem(this.key);
    this.session.set(null);
  }

  private setSession(value: TokenResponse) {
    sessionStorage.setItem(this.key, JSON.stringify(value));
    this.session.set(value);
  }

  private readSession(): TokenResponse | null {
    try {
      const raw = sessionStorage.getItem(this.key);
      if (!raw) return null;
      const value = JSON.parse(raw) as TokenResponse;
      if (new Date(value.expiresAtUtc) <= new Date()) {
        sessionStorage.removeItem(this.key);
        return null;
      }
      return value;
    } catch {
      return null;
    }
  }
}
