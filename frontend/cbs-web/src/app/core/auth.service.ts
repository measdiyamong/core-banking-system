import { HttpClient } from '@angular/common/http';
import { Injectable, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { StaffLoginResponse } from './banking.models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly accessToken = signal<string | null>(null);
  private readonly staffRoles = signal<string[]>([]);
  readonly token = this.accessToken.asReadonly();
  readonly roles = this.staffRoles.asReadonly();

  constructor(private readonly http: HttpClient) {}

  login(email: string, password: string): Observable<StaffLoginResponse> {
    return this.http
      .post<StaffLoginResponse>('/api/v1/auth/login', { email, password })
      .pipe(
        tap(response => {
          this.accessToken.set(response.accessToken);
          this.staffRoles.set(response.roles);
        })
      );
  }

  logout(): void {
    this.accessToken.set(null);
    this.staffRoles.set([]);
  }

  hasAnyRole(...roles: string[]): boolean {
    const assignedRoles = this.staffRoles();
    return roles.some(role => assignedRoles.includes(role));
  }
}
