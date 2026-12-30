import { CommonModule } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { environment } from '../../../environments/environment';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div style="min-height:100vh;display:flex;align-items:center;justify-content:center;padding:20px;background:linear-gradient(135deg,#1E3E5E,#0F2438)">
      <div class="cartao" style="width:100%;max-width:390px;padding:28px 24px">
        <div style="text-align:center;margin-bottom:20px">
          <div style="width:60px;height:60px;border-radius:16px;background:var(--azul-suave);display:grid;place-items:center;font-size:1.8rem;margin:0 auto 10px">💰</div>
          <h1 style="font-size:1.45rem;color:var(--azul-escuro)">MinhasFinanças</h1>
          <p style="font-size:0.82rem;color:var(--texto-suave)">Rob &amp; Bia • Acesso Seguro</p>
        </div>

        @if (erro()) {
          <div class="erro-caixa">{{ erro() }}</div>
        }

        <form (ngSubmit)="entrar()">
          <div class="grupo-campo">
            <label class="rotulo-campo" for="email">E-mail</label>
            <input id="email" name="email" type="email" class="campo-entrada"
              [(ngModel)]="email" placeholder="seu-email@gmail.com" required autocomplete="username">
          </div>

          <div class="grupo-campo">
            <label class="rotulo-campo" for="senha">Senha</label>
            <input id="senha" name="senha" type="password" class="campo-entrada"
              [(ngModel)]="senha" placeholder="••••••••" required autocomplete="current-password">
          </div>

          <button type="submit" class="botao botao-primario botao-bloco" [disabled]="carregando()">
            {{ carregando() ? 'Entrando...' : 'Entrar no Sistema' }}
          </button>
        </form>

        @if (avisoDemora()) {
          <p style="font-size:0.76rem;color:var(--ambar);text-align:center;margin-top:12px">
            Acordando a API na nuvem... aguarde até 40s na primeira chamada.
          </p>
        }

        <div style="text-align:center;font-size:0.72rem;color:var(--texto-suave);margin-top:16px">
          v{{ versao }}
        </div>
      </div>
    </div>
  `
})
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  email = '';
  senha = '';
  readonly versao = environment.versao;
  readonly carregando = signal(false);
  readonly erro = signal<string | null>(null);
  readonly avisoDemora = signal(false);

  entrar(): void {
    this.erro.set(null);
    this.carregando.set(true);
    this.avisoDemora.set(false);

    const timer = setTimeout(() => this.avisoDemora.set(true), 3500);

    this.auth.login(this.email, this.senha).subscribe({
      next: () => {
        clearTimeout(timer);
        this.carregando.set(false);
        this.router.navigate(['/']);
      },
      error: (err) => {
        clearTimeout(timer);
        this.carregando.set(false);
        this.avisoDemora.set(false);
        this.erro.set(err?.error?.erro ?? 'Não foi possível entrar. Verifique e-mail e senha.');
      }
    });
  }
}
