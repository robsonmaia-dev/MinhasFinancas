import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, switchMap, throwError } from 'rxjs';
import { AmbienteService } from '../services/ambiente.service';
import { AuthService } from '../services/auth.service';

export const apiInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const ambiente = inject(AmbienteService);
  const router = inject(Router);

  const ehRotaPublica =
    req.url.includes('/api/auth/login') || req.url.includes('/api/auth/refresh');

  let headers = req.headers;
  const token = auth.accessToken();

  if (!ehRotaPublica && token) {
    headers = headers.set('Authorization', `Bearer ${token}`);
  }

  if (!ehRotaPublica && ambiente.emHomologacao() && auth.usuario()?.podeUsarHomologacao) {
    headers = headers.set('X-Ambiente', 'Homologacao');
  }

  const reqClonada = req.clone({ headers });

  return next(reqClonada).pipe(
    catchError((erro: HttpErrorResponse) => {
      if (erro.status === 401 && !ehRotaPublica) {
        return auth.renovarToken().pipe(
          switchMap((novaSessao) => {
            let novosHeaders = req.headers.set('Authorization', `Bearer ${novaSessao.accessToken}`);
            if (ambiente.emHomologacao() && novaSessao.usuario.podeUsarHomologacao) {
              novosHeaders = novosHeaders.set('X-Ambiente', 'Homologacao');
            }
            return next(req.clone({ headers: novosHeaders }));
          }),
          catchError((erroRefresh) => {
            auth.limparSessao();
            router.navigate(['/login']);
            return throwError(() => erroRefresh);
          })
        );
      }

      return throwError(() => erro);
    })
  );
};
