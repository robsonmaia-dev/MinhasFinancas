import { CommonModule } from '@angular/common';
import { AfterViewInit, Component, ElementRef, OnDestroy, ViewChild, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import Chart from 'chart.js/auto';
import { Subscription, forkJoin } from 'rxjs';
import { ObterResumoMensalResponse, RelatorioAnualResponse } from '../../core/models/modelos';
import { FinancasApiService } from '../../core/services/financas-api.service';
import { ModalLancamentoService } from '../../core/services/modal-lancamento.service';
import { formatarMoeda } from '../../core/utils/formatacao';

const NOMES_MESES = [
  'Janeiro', 'Fevereiro', 'Março', 'Abril', 'Maio', 'Junho',
  'Julho', 'Agosto', 'Setembro', 'Outubro', 'Novembro', 'Dezembro'
];

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, RouterLink],
  template: `
    @if (carregando()) {
      <div class="cartao estado-info">
        Carregando resumo de {{ nomeMes() }} {{ ano() }}...
        @if (avisoDemora()) {
          <div style="color:var(--ambar);margin-top:8px;font-size:0.82rem">
            A API no Render está acordando... aguarde alguns segundos.
          </div>
        }
      </div>
    } @else if (erro()) {
      <div class="erro-caixa">{{ erro() }}</div>
      <button type="button" class="botao botao-primario" (click)="carregar()">Tentar novamente</button>
    } @else if (resumo()) {
      <div class="grade-topo">
        <div class="hero-dashboard">
          <div class="hero-topo">
            <span>Saldo Total nas Contas</span>
            <div class="seletor-mes">
              <button type="button" (click)="mudarMes(-1)">‹</button>
              <span>{{ nomeMes() }} {{ ano() }}</span>
              <button type="button" (click)="mudarMes(1)">›</button>
            </div>
          </div>
          <div class="hero-saldo">{{ moeda(resumo()!.saldoTotalContas) }}</div>
          <div class="pilulas-hero">
            <div class="pilula-hero">
              <small>Saldo fim do mês</small>
              <strong [class.pos]="resumo()!.saldoFimDoMesProjetado >= 0" [class.neg]="resumo()!.saldoFimDoMesProjetado < 0">
                {{ moeda(resumo()!.saldoFimDoMesProjetado) }}
              </strong>
            </div>
            <div class="pilula-hero">
              <small>Falta pagar (conta + fatura)</small>
              <strong class="neg">
                {{ moeda(resumo()!.despesasPendentesEmConta + resumo()!.faturasCartaoPendentesNoMes) }}
              </strong>
            </div>
          </div>
        </div>

        <div class="grade-atalhos">
          <button type="button" (click)="modalLanc.abrir('despesa')" class="btn-atalho">
            <div class="atalho-icone" style="background:var(--salmao-suave)">💸</div>
            <div><strong>Despesa</strong><span>Débito ou agendada</span></div>
          </button>
          <button type="button" (click)="modalLanc.abrir('cartao')" class="btn-atalho">
            <div class="atalho-icone" style="background:var(--azul-suave)">💳</div>
            <div><strong>Cartão</strong><span>À vista ou parcelado</span></div>
          </button>
          <button type="button" (click)="modalLanc.abrir('receita')" class="btn-atalho">
            <div class="atalho-icone" style="background:var(--verde-suave)">💰</div>
            <div><strong>Receita</strong><span>Salário ou extra</span></div>
          </button>
          <button type="button" (click)="modalLanc.abrir('transferencia')" class="btn-atalho">
            <div class="atalho-icone" style="background:var(--ambar-suave)">⇄</div>
            <div><strong>Transferir</strong><span>Entre contas</span></div>
          </button>
        </div>
      </div>

      <div class="cartao" style="margin-bottom:14px">
        <div class="cartao-titulo"><span>Contas</span><a routerLink="/contas" style="font-size:0.78rem;color:var(--azul);text-decoration:none">Ver todas</a></div>
        <div class="grade-contas">
          @for (conta of resumo()!.saldosPorConta; track conta.contaId) {
            <div class="card-conta" [class.zerada]="conta.saldo === 0" [class.negativa]="conta.saldo < 0">
              <small>{{ conta.nome }}</small>
              <strong>{{ moeda(conta.saldo) }}</strong>
            </div>
          }
        </div>
      </div>

      <div class="grade-meio">
        <div class="cartao">
          <div class="cartao-titulo">Resumo de {{ nomeMes() }}</div>
          <div class="linha-kv"><span>Receitas totais</span><span class="val-pos">{{ moeda(resumo()!.totalReceitas) }}</span></div>
          <div class="linha-kv"><span>Recebido / Pendente</span><span>{{ moeda(resumo()!.receitasRecebidas) }} / {{ moeda(resumo()!.receitasPendentes) }}</span></div>
          <div class="linha-kv"><span>Despesas totais</span><span class="val-neg">{{ moeda(resumo()!.totalDespesas) }}</span></div>
          <div class="linha-kv"><span>Pagas (conta + fatura)</span><span>{{ moeda(resumo()!.despesasPagasEmConta + resumo()!.faturasCartaoPagasNoMes) }}</span></div>
          <div class="linha-kv"><span>Saldo fim c/ metas</span><strong>{{ moeda(resumo()!.saldoFimDoMesComMetas) }}</strong></div>
          <div class="linha-kv"><span>Próx. mês (contas + faturas)</span><span class="val-alerta">{{ moeda(resumo()!.contasPendentesProximoMes + resumo()!.faturasCartaoProximoMes) }}</span></div>
          <div class="linha-kv"><span>Reserva / Investimentos</span><span class="val-pos">{{ moeda(resumo()!.totalInvestidoReserva) }}</span></div>
          <div class="linha-kv"><span>Patrimônio total</span><strong>{{ moeda(resumo()!.patrimonioTotal) }}</strong></div>
        </div>

        <div class="cartao">
          <div class="cartao-titulo" style="flex-wrap:wrap;gap:6px">
            <span>Receitas x Despesas ({{ ano() }})</span>
            <div style="display:flex;gap:4px;align-items:center">
              <button type="button" class="btn-pequeno" style="height:28px;padding:0 8px;font-size:0.7rem" [class.primario]="modoProjecao() === 'nenhuma'" (click)="alterarProjecao('nenhuma')">Sem</button>
              <button type="button" class="btn-pequeno" style="height:28px;padding:0 8px;font-size:0.7rem" [class.primario]="modoProjecao() === 'meta'" (click)="alterarProjecao('meta')">Meta</button>
              <button type="button" class="btn-pequeno" style="height:28px;padding:0 8px;font-size:0.7rem" [class.primario]="modoProjecao() === 'media'" (click)="alterarProjecao('media')">Média</button>
            </div>
          </div>
          <div class="caixa-grafico">
            <canvas #graficoBarras></canvas>
          </div>
        </div>

        <div class="cartao">
          <div class="cartao-titulo">Recebido x Pago</div>
          <div class="caixa-grafico">
            <canvas #graficoRosca></canvas>
          </div>
        </div>
      </div>

      <div class="grade-base">
        <div class="cartao">
          <div class="cartao-titulo"><span>Cartões no Mês</span><a routerLink="/cartoes" style="font-size:0.78rem;color:var(--azul);text-decoration:none">Gerenciar</a></div>
          @if (resumo()!.resumoCartoes.length === 0) {
            <p style="font-size:0.84rem;color:var(--texto-suave)">Nenhum cartão cadastrado.</p>
          }
          @for (c of resumo()!.resumoCartoes; track c.cartaoId) {
            <div class="linha-kv">
              <div>
                <strong style="font-size:0.88rem">{{ c.nome }}</strong>
                <div style="font-size:0.74rem;color:var(--texto-suave)">
                  Disp.: {{ moeda(c.limiteDisponivel) }} / {{ moeda(c.limiteTotal) }}
                </div>
              </div>
              <div style="text-align:right">
                <strong>{{ moeda(c.valorFaturaNoMes) }}</strong><br>
                <span class="tag" [class.tag-verde]="c.statusFaturaNoMes === 'Paga'" [class.tag-ambar]="c.statusFaturaNoMes === 'Aberta' || c.statusFaturaNoMes === 'Fechada'" [class.tag-azul]="c.statusFaturaNoMes === 'SemFatura'">
                  {{ c.statusFaturaNoMes }}
                </span>
              </div>
            </div>
          }
        </div>

        <div class="cartao">
          <div class="cartao-titulo">Metas do Mês (Termômetro)</div>
          @if (resumo()!.metasCategorias.length === 0) {
            <p style="font-size:0.84rem;color:var(--texto-suave)">Nenhuma categoria com meta mensal definida.</p>
          }
          @for (m of resumo()!.metasCategorias; track m.categoriaId) {
            <div class="meta-item">
              <div class="meta-label">
                <span><strong>{{ m.categoriaNome }}</strong></span>
                <span>{{ moeda(m.gastoNoMes) }} / {{ moeda(m.metaMensal) }}</span>
              </div>
              <div class="trilho-progresso">
                <div class="fill-progresso"
                  [class.alerta]="percentual(m.gastoNoMes, m.metaMensal) >= 80 && percentual(m.gastoNoMes, m.metaMensal) < 100"
                  [class.estouro]="percentual(m.gastoNoMes, m.metaMensal) >= 100"
                  [style.width.%]="percentual(m.gastoNoMes, m.metaMensal) > 100 ? 100 : percentual(m.gastoNoMes, m.metaMensal)">
                </div>
              </div>
            </div>
          }
        </div>
      </div>
    }
  `
})
export class DashboardComponent implements AfterViewInit, OnDestroy {
  @ViewChild('graficoBarras') barrasRef?: ElementRef<HTMLCanvasElement>;
  @ViewChild('graficoRosca') roscaRef?: ElementRef<HTMLCanvasElement>;

  private readonly api = inject(FinancasApiService);
  readonly modalLanc = inject(ModalLancamentoService);

  private chartBarras?: Chart;
  private chartRosca?: Chart;
  private subAtualizacao?: Subscription;

  readonly ano = signal(new Date().getFullYear());
  readonly mes = signal(new Date().getMonth() + 1);
  readonly carregando = signal(true);
  readonly avisoDemora = signal(false);
  readonly erro = signal<string | null>(null);
  readonly resumo = signal<ObterResumoMensalResponse | null>(null);
  readonly anual = signal<RelatorioAnualResponse | null>(null);
  readonly modoProjecao = signal<'nenhuma' | 'meta' | 'media'>('meta');

  nomeMes(): string {
    return NOMES_MESES[this.mes() - 1] ?? '';
  }

  ngAfterViewInit(): void {
    this.carregar();
    this.subAtualizacao = this.modalLanc.dadosAlterados$.subscribe(() => this.carregar());
  }

  ngOnDestroy(): void {
    this.subAtualizacao?.unsubscribe();
    this.destruirGraficos();
  }

  alterarProjecao(modo: 'nenhuma' | 'meta' | 'media'): void {
    this.modoProjecao.set(modo);
    this.destruirGraficos();
    setTimeout(() => this.renderizarGraficos(), 30);
  }

  mudarMes(delta: number): void {
    const base = new Date(this.ano(), this.mes() - 1 + delta, 1);
    this.ano.set(base.getFullYear());
    this.mes.set(base.getMonth() + 1);
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    this.erro.set(null);
    this.avisoDemora.set(false);
    this.destruirGraficos();

    const timer = setTimeout(() => this.avisoDemora.set(true), 3500);

    forkJoin({
      resumo: this.api.obterResumoMensal(this.ano(), this.mes()),
      anual: this.api.obterRelatorioAnual(this.ano())
    }).subscribe({
      next: ({ resumo, anual }) => {
        clearTimeout(timer);
        this.resumo.set(resumo);
        this.anual.set(anual);
        this.carregando.set(false);
        setTimeout(() => this.renderizarGraficos(), 50);
      },
      error: (err) => {
        clearTimeout(timer);
        this.carregando.set(false);
        this.erro.set(err?.error?.erro ?? 'Erro ao carregar o resumo do dashboard.');
      }
    });
  }

  percentual(gasto: number, meta: number): number {
    if (meta <= 0) return 0;
    return Math.round((gasto / meta) * 100);
  }

  moeda(valor: number): string {
    return formatarMoeda(valor);
  }

  private renderizarGraficos(): void {
    const anual = this.anual();
    const resumo = this.resumo();
    if (!anual || !resumo) return;

    if (this.barrasRef?.nativeElement) {
      this.chartBarras = new Chart(this.barrasRef.nativeElement, {
        type: 'bar',
        data: {
          labels: anual.meses.map((m) => String(m.mes)),
          datasets: [
            {
              label: 'Receitas',
              data: anual.meses.map((m) => m.receitas),
              backgroundColor: '#2F5D8A',
              borderRadius: 4
            },
            {
              label: 'Despesas',
              data: anual.meses.map((m) => m.despesas),
              backgroundColor: '#C45252',
              borderRadius: 4
            },
            ...(this.modoProjecao() === 'nenhuma' ? [] : [{
              label: this.modoProjecao() === 'meta' ? 'Projeção (Meta)' : 'Projeção (Média)',
              data: anual.meses.map((m) => this.modoProjecao() === 'meta' ? m.despesaProjetadaComMetas : m.despesaProjetadaComMedia),
              backgroundColor: '#CBD5E1',
              borderRadius: 4
            }])
          ]
        },
        options: {
          responsive: true,
          maintainAspectRatio: false,
          plugins: { legend: { position: 'bottom' } },
          scales: { y: { beginAtZero: true } }
        }
      });
    }

    if (this.roscaRef?.nativeElement) {
      const pago = resumo.despesasPagasEmConta + resumo.faturasCartaoPagasNoMes;
      this.chartRosca = new Chart(this.roscaRef.nativeElement, {
        type: 'doughnut',
        data: {
          labels: ['Já recebido', 'Já pago'],
          datasets: [
            {
              data: [resumo.receitasRecebidas, pago],
              backgroundColor: ['#2E7D57', '#D96B00']
            }
          ]
        },
        options: {
          responsive: true,
          maintainAspectRatio: false,
          plugins: { legend: { position: 'bottom' } }
        }
      });
    }
  }

  private destruirGraficos(): void {
    this.chartBarras?.destroy();
    this.chartRosca?.destroy();
    this.chartBarras = undefined;
    this.chartRosca = undefined;
  }
}
