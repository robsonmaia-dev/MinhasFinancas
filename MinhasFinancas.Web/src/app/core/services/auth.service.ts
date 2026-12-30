import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, catchError, finalize, of, tap, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { LoginResponse, UsuarioDto } from '../models/modelos';
import { AmbienteService } from './ambiente.service';

const CHAVE_ACCESS = 'mf_access_token';
const CHAVE_REFRESH = 'mf_refresh_token';
const CHAVE_USUARIO = 'mf_usuario';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly ambiente = inject(AmbienteService);

  private readonly _usuario = signal<UsuarioDto | null>(this.lerUsuarioSalvo());
  private readonly _accessToken = signal<string | null>(localStorage.getItem(CHAVE_ACCESS));
  private readonly _refreshToken = signal<string | null>(localStorage.getItem(CHAVE_REFRESH));

  readonly usuario = this._usuario.asReadonly();
  readonly accessToken = this._accessToken.asReadonly();
  readonly autenticado = computed(() => !!this._accessToken() && !!this._usuario());

  login(email: string, senha: string): Observable<LoginResponse> {
    return this.http
      .post<LoginResponse>(`${environment.apiUrl}/api/auth/login`, { email, senha })
      .pipe(tap((res) => this.salvarSessao(res)));
  }

  renovarToken(): Observable<LoginResponse> {
    const refresh = this._refreshToken();
    if (!refresh) {
      return throwError(() => new Error('Sem refresh token disponível.'));
    }

    return this.http
      .post<LoginResponse>(`${environment.apiUrl}/api/auth/refresh`, { refreshToken: refresh })
      .pipe(
        tap((res) => this.salvarSessao(res)),
        catchError((err) => {
          this.limparSessao();
          return throwError(() => err);
        })
      );
  }

  logout(): void {
    const refresh = this._refreshToken();
    const token = this._accessToken();

    if (token) {
      this.http
        .post(`${environment.apiUrl}/api/auth/logout`, { refreshToken: refresh })
        .pipe(
          catchError(() => of(null)),
          finalize(() => this.finalizarLogout())
        )
        .subscribe();
    } else {
      this.finalizarLogout();
    }
  }

  private finalizarLogout(): void {
    this.limparSessao();
    this.router.navigate(['/login']);
  }

  private salvarSessao(res: LoginResponse): void {
    this._accessToken.set(res.accessToken);
    this._refreshToken.set(res.refreshToken);
    this._usuario.set(res.usuario);

    localStorage.setItem(CHAVE_ACCESS, res.accessToken);
    localStorage.setItem(CHAVE_REFRESH, res.refreshToken);
    localStorage.setItem(CHAVE_USUARIO, JSON.stringify(res.usuario));

    if (!res.usuario.podeUsarHomologacao && this.ambiente.emHomologacao()) {
      this.ambiente.definir('Producao');
    }
  }

  limparSessao(): void {
    this._accessToken.set(null);
    this._refreshToken.set(null);
    this._usuario.set(null);

    localStorage.removeItem(CHAVE_ACCESS);
    localStorage.removeItem(CHAVE_REFRESH);
    localStorage.removeItem(CHAVE_USUARIO);
  }

  private lerUsuarioSalvo(): UsuarioDto | null {
    const raw = localStorage.getItem(CHAVE_USUARIO);
    if (!raw) return null;
    try {
      return JSON.parse(raw) as UsuarioDto;
    } catch {
      return null;
    }
  }
}
