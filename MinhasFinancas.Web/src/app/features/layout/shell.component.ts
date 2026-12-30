import { CommonModule } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { environment } from '../../../environments/environment';
import { AmbienteService } from '../../core/services/ambiente.service';
import { AuthService } from '../../core/services/auth.service';
import { FinancasApiService } from '../../core/services/financas-api.service';
import { ModalLancamentoService } from '../../core/services/modal-lancamento.service';
import { ModalLancamentoComponent } from '../shared/modal-lancamento.component';

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [CommonModule, RouterOutlet, RouterLink, RouterLinkActive, ModalLancamentoComponent],
  template: `
    <div class="shell-app" [class.com-banner]="ambiente.emHomologacao()">
      @if (ambiente.emHomologacao()) {
        <div class="banner-hml">
          <span>MODO HOMOLOGAÇÃO — DADOS DE TESTE</span>
          <div class="banner-hml-acoes">
            <button type="button" class="btn-banner-hml" [disabled]="clonando()" (click)="clonarProducao()">
              {{ clonando() ? 'Clonando...' : 'Sincronizar cópia' }}
            </button>
            <button type="button" class="btn-banner-hml" (click)="voltarProducao()">Voltar p/ Produção</button>
          </div>
        </div>
      }

      <header class="cabecalho-topo" [class.em-hml]="ambiente.emHomologacao()">
        <div class="topo-esq">
          <button type="button" class="btn-hamburguer" (click)="gavetaAberta.set(true)">☰</button>
          <div class="logo-clicavel" (click)="registrarCliqueLogo()">
            <span class="logo-titulo">MinhasFinanças</span>
            <span class="logo-sub">{{ auth.usuario()?.nome || 'Rob & Bia' }}</span>
          </div>
        </div>
        <div class="topo-dir">
          <button type="button" class="btn-sair" (click)="modalLanc.abrir('despesa')">+ Lançar</button>
          <span class="indicador-ambiente" [class.hml]="ambiente.emHomologacao()">
            ● {{ ambiente.emHomologacao() ? 'Homologação' : 'Produção' }}
          </span>
          <button type="button" class="btn-sair" (click)="auth.logout()">Sair</button>
        </div>
      </header>

      @if (gavetaAberta()) {
        <div class="gaveta-overlay" (click)="gavetaAberta.set(false)"></div>
      }

      <aside class="sidebar-nav" [class.aberta]="gavetaAberta()">
        <div class="sidebar-head" [class.em-hml]="ambiente.emHomologacao()">
          <div class="logo-clicavel" (click)="registrarCliqueLogo()">
            <strong style="font-size:1.05rem;display:block">MinhasFinanças</strong>
            <small style="opacity:0.85">{{ ambiente.emHomologacao() ? 'Ambiente de Teste' : 'Rob & Bia' }}</small>
          </div>
          <button type="button" class="btn-fechar-gaveta" (click)="gavetaAberta.set(false)">×</button>
        </div>

        <nav class="sidebar-corpo">
          <a routerLink="/" routerLinkActive="ativo" [routerLinkActiveOptions]="{ exact: true }" class="menu-item" (click)="fecharGaveta()">
            <span class="menu-icone">🏠</span><span>Início (Resumo)</span>
          </a>

          <div class="menu-grupo">Operação Diária</div>
          <a routerLink="/lancamentos" routerLinkActive="ativo" class="menu-item" (click)="fecharGaveta()">
            <span class="menu-icone">📅</span><span>Lançamentos (1..12)</span>
          </a>
          <a routerLink="/recorrentes" routerLinkActive="ativo" class="menu-item" (click)="fecharGaveta()">
            <span class="menu-icone">🔁</span><span>Despesas Recorrentes</span>
          </a>

          <div class="menu-grupo">Cartões &amp; Contas</div>
          <a routerLink="/cartoes" routerLinkActive="ativo" class="menu-item" (click)="fecharGaveta()">
            <span class="menu-icone">💳</span><span>Cartões e Faturas</span>
          </a>
          <a routerLink="/contas" routerLinkActive="ativo" class="menu-item" (click)="fecharGaveta()">
            <span class="menu-icone">🏦</span><span>Contas e Transferências</span>
          </a>

          <div class="menu-grupo">Patrimônio &amp; Gestão</div>
          <a routerLink="/reservas" routerLinkActive="ativo" class="menu-item" (click)="fecharGaveta()">
            <span class="menu-icone">💰</span><span>Reservas / Cofrinhos</span>
          </a>
          <a routerLink="/dividas" routerLinkActive="ativo" class="menu-item" (click)="fecharGaveta()">
            <span class="menu-icone">📉</span><span>Dívidas e Descontos</span>
          </a>
          <a routerLink="/relatorios" routerLinkActive="ativo" class="menu-item" (click)="fecharGaveta()">
            <span class="menu-icone">📊</span><span>Relatórios Anuais</span>
          </a>
          <a routerLink="/cadastros" routerLinkActive="ativo" class="menu-item" (click)="fecharGaveta()">
            <span class="menu-icone">⚙️</span><span>Cadastros</span>
          </a>
        </nav>

        <div class="sidebar-rodape">
          <div>Rob &amp; Bia • v{{ versao }}</div>
          @if (mensagemToque()) {
            <div style="color:var(--hml);font-weight:700;margin-top:4px">{{ mensagemToque() }}</div>
          }
        </div>
      </aside>

      <main class="conteudo-principal">
        <router-outlet></router-outlet>
      </main>

      <nav class="barra-inferior">
        <a routerLink="/" routerLinkActive="ativo" [routerLinkActiveOptions]="{ exact: true }" class="btn-barra-inf">
          <span>🏠</span>Início
        </a>
        <button type="button" class="btn-barra-inf" (click)="modalLanc.abrir('despesa')">
          <span>➕</span>Lançar
        </button>
        <a routerLink="/cartoes" routerLinkActive="ativo" class="btn-barra-inf">
          <span>💳</span>Cartões
        </a>
        <button type="button" class="btn-barra-inf" (click)="gavetaAberta.set(true)">
          <span>☰</span>Menu
        </button>
      </nav>

      <app-modal-lancamento></app-modal-lancamento>
    </div>
  `
})
export class ShellComponent {
  readonly auth = inject(AuthService);
  readonly ambiente = inject(AmbienteService);
  readonly modalLanc = inject(ModalLancamentoService);
  private readonly api = inject(FinancasApiService);

  readonly versao = environment.versao;
  readonly gavetaAberta = signal(false);
  readonly clonando = signal(false);
  readonly mensagemToque = signal<string | null>(null);

  private cliques = 0;
  private timer: ReturnType<typeof setTimeout> | null = null;

  fecharGaveta(): void {
    this.gavetaAberta.set(false);
  }

  registrarCliqueLogo(): void {
    if (!this.auth.usuario()?.podeUsarHomologacao) {
      return;
    }

    this.cliques++;
    if (this.timer) clearTimeout(this.timer);
    this.timer = setTimeout(() => {
      this.cliques = 0;
      this.mensagemToque.set(null);
    }, 2200);

    const faltam = 7 - this.cliques;
    if (faltam > 0 && faltam <= 3) {
      this.mensagemToque.set(`Faltam ${faltam} toques p/ alternar ambiente`);
    }

    if (this.cliques >= 7) {
      this.cliques = 0;
      this.mensagemToque.set(null);
      this.ambiente.alternar();
      window.location.reload();
    }
  }

  voltarProducao(): void {
    this.ambiente.definir('Producao');
    window.location.reload();
  }

  clonarProducao(): void {
    if (!confirm('Substituir todos os dados de Homologação por uma cópia atual de Produção?')) {
      return;
    }
    this.clonando.set(true);
    this.api.clonarProducaoParaHomologacao().subscribe({
      next: () => {
        this.clonando.set(false);
        alert('Homologação sincronizada com sucesso!');
        window.location.reload();
      },
      error: (err) => {
        this.clonando.set(false);
        alert(err?.error?.erro ?? 'Erro ao sincronizar Homologação.');
      }
    });
  }
}
