import { computed, Injectable, signal } from '@angular/core';
import { SessionPayload } from '../models/session-payload.model';

interface StoredSession {
  token: string;
  role: string;
  userId: string;
  userName: string;
  expiresAt: number;
}

const STORAGE_KEY = 'ruaz.session.v1';

@Injectable({ providedIn: 'root' })
export class SessionStore {
  private readonly state = signal<StoredSession | null>(this.loadInitialSession());

  readonly token = computed(() => this.state()?.token ?? null);
  readonly role = computed(() => this.state()?.role ?? null);
  readonly userId = computed(() => this.state()?.userId ?? null);
  readonly userName = computed(() => this.state()?.userName ?? null);
  readonly isAuthenticated = computed(() => {
    const session = this.state();
    return session !== null && session.expiresAt > Date.now();
  });

  setSession(response: SessionPayload): void {
    const claims = this.decodeJwtPayload(response.tokenJWT);
    const expiresInSeconds = Number(response.expiresIn);
    const expiresAt =
      Number.isFinite(expiresInSeconds) && expiresInSeconds > 0
        ? Date.now() + expiresInSeconds * 1000
        : Date.now() + 3600 * 1000;

    const session: StoredSession = {
      token: response.tokenJWT,
      role: response.role || claims.role || 'User',
      userId: claims.userId,
      userName: claims.userName || claims.email || 'Skater',
      expiresAt,
    };

    this.state.set(session);
    this.persist(session);
  }

  clearSession(): void {
    this.state.set(null);
    if (typeof localStorage !== 'undefined') {
      localStorage.removeItem(STORAGE_KEY);
    }
  }

  updateUserName(userName: string): void {
    const current = this.state();
    const trimmed = userName.trim();
    if (!current || !trimmed) {
      return;
    }

    const updated: StoredSession = {
      ...current,
      userName: trimmed,
    };

    this.state.set(updated);
    this.persist(updated);
  }

  hasRole(allowedRoles: string[]): boolean {
    const currentRole = this.role();
    if (!currentRole || !this.isAuthenticated()) {
      return false;
    }
    return allowedRoles.includes(currentRole);
  }

  private loadInitialSession(): StoredSession | null {
    if (typeof localStorage === 'undefined') {
      return null;
    }

    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      if (!raw) {
        return null;
      }

      const parsed = JSON.parse(raw) as StoredSession;
      if (!parsed.token || parsed.expiresAt <= Date.now()) {
        localStorage.removeItem(STORAGE_KEY);
        return null;
      }

      return parsed;
    } catch {
      localStorage.removeItem(STORAGE_KEY);
      return null;
    }
  }

  private persist(session: StoredSession): void {
    if (typeof localStorage !== 'undefined') {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
    }
  }

  private decodeJwtPayload(token: string): {
    userId: string;
    userName: string;
    email: string;
    role: string;
  } {
    try {
      const parts = token.split('.');
      if (parts.length < 2) {
        return { userId: '', userName: '', email: '', role: '' };
      }

      const base64 = parts[1].replace(/-/g, '+').replace(/_/g, '/');
      const json = decodeURIComponent(
        atob(base64)
          .split('')
          .map((char) => '%' + char.charCodeAt(0).toString(16).padStart(2, '0'))
          .join('')
      );
      const payload = JSON.parse(json) as Record<string, unknown>;

      return {
        userId: String(
          payload['sub'] ??
            payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'] ??
            ''
        ),
        userName: String(
          payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name'] ?? ''
        ),
        email: String(payload['email'] ?? ''),
        role: String(
          payload['type_activity'] ??
            payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] ??
            ''
        ),
      };
    } catch {
      return { userId: '', userName: '', email: '', role: '' };
    }
  }
}
