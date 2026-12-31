import { CommonModule } from '@angular/common';
import { AfterViewInit, Component, ElementRef, OnDestroy, ViewChild, inject, signal } from '@angular/core';
import Chart from 'chart.js/auto';
import { forkJoin } from 'rxjs';
import { CategoriaAnualDto, RelatorioAnualResponse, RelatorioDividasResponse } from '../../core/models/modelos';
import { FinancasApiService } from '../../core/services/financas-api.service';
import { formatarMoeda } from '../../core/utils/formatacao';

@Component({
  selector: 'app-relatorios',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="topo-pagina">
      <h2>Relatórios — {{ ano() }}</h2>
      <div class="acoes-topo">
        <button type="button" class="btn-pequeno" (click)="mudarAno(-1)">‹ {{ ano() - 1 }}</button>
        <button type="button" class="btn-pequeno" (click)="mudarAno(1)">{{ ano() + 1 }} ›</button>
      </div>
    </div>

    @if (erro()) {
      <div class="erro-caixa">{{ erro() }}</div>
    }

    @if (carregando()) {
      <div class="cartao estado-info">Calculando relatórios...</div>
    } @else {
      @if (anual()) {
        <div class="grade-base" style="margin-bottom:14px">
          <div class="cartao">
            <div class="cartao-titulo">Resumo Anual ({{ ano() }})</div>
            <div class="linha-kv"><span>Receita anual</span><span class="val-pos">{{ moeda(anual()!.totalReceitasAnual) }}</span></div>
            <div class="linha-kv"><span>Despesa anual</span><span class="val-neg">{{ moeda(anual()!.totalDespesasAnual) }}</span></div>
            <div class="linha-kv">
              <span>Resultado</span>
              <strong [class.val-pos]="anual()!.resultadoAnual >= 0" [class.val-neg]="anual()!.resultadoAnual < 0">
                {{ moeda(anual()!.resultadoAnual) }}
              </strong>
            </div>
            <div class="linha-kv"><span>Meses na média</span><span>{{ anual()!.mesesConsideradosNaMedia }}</span></div>
          </div>

          <div class="cartao">
            <div class="cartao-titulo">
              <span>Evolução Mensal: {{ categoriaSelecionada()?.categoriaNome || 'Selecione' }}</span>
            </div>
            <div class="caixa-grafico">
              <canvas #graficoCat></canvas>
            </div>
          </div>
        </div>

        <div class="cartao" style="margin-bottom:14px">
          <div class="cartao-titulo">Matriz Categoria x Mês (clique para ver no gráfico)</div>
          <div class="tabela-wrap" style="display:block">
            <table class="tabela-dados">
              <thead>
                <tr>
                  <th>Categoria</th>
                  <th>1</th><th>2</th><th>3</th><th>4</th><th>5</th><th>6</th>
                  <th>7</th><th>8</th><th>9</th><th>10</th><th>11</th><th>12</th>
                  <th>Total</th>
                  <th>Média</th>
                </tr>
              </thead>
              <tbody>
                @for (cat of anual()!.categorias; track cat.categoriaNome) {
                  <tr style="cursor:pointer" (click)="selecionarCategoria(cat)"
                    [style.background]="categoriaSelecionada()?.categoriaNome === cat.categoriaNome ? 'var(--azul-suave)' : ''">
                    <td><strong>{{ cat.categoriaNome }}</strong></td>
                    @for (mv of cat.valoresPorMes; track mv.mes) {
                      <td style="font-size:0.78rem;white-space:nowrap">{{ mv.valor > 0 ? moedaCurta(mv.valor) : '-' }}</td>
                    }
                    <td style="white-space:nowrap"><strong>{{ moeda(cat.totalAnual) }}</strong></td>
                    <td style="white-space:nowrap">{{ moeda(cat.mediaMensal) }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </div>
      }

      @if (dividas()) {
        <div class="cartao">
          <div class="cartao-titulo">Consolidado de Dívidas e Projeção 12 Meses</div>
          <div class="grade-base" style="margin-bottom:12px">
            <div>
              <div class="linha-kv"><span>Total sem juros</span><span>{{ moeda(dividas()!.totalSemJuros) }}</span></div>
              <div class="linha-kv"><span>Total com juros</span><span>{{ moeda(dividas()!.totalComJuros) }}</span></div>
              <div class="linha-kv"><span>Juros previstos</span><span class="val-neg">{{ moeda(dividas()!.totalJurosPrevistos) }}</span></div>
            </div>
            <div>
              <div class="linha-kv"><span>Total já pago</span><span>{{ moeda(dividas()!.totalJaPago) }}</span></div>
              <div class="linha-kv"><span>Economizado em descontos</span><span class="val-pos">{{ moeda(dividas()!.totalEconomizadoEmDescontos) }}</span></div>
              <div class="linha-kv"><span>Saldo devedor real total</span><strong>{{ moeda(dividas()!.saldoDevedorRealInformadoTotal) }}</strong></div>
            </div>
          </div>

          <div class="tabela-wrap" style="display:block">
            <table class="tabela-dados">
              <thead>
                <tr>
                  @for (p of dividas()!.projecaoProximos12Meses; track p.ano + '-' + p.mes) {
                    <th>{{ p.mes }}/{{ (p.ano + '').slice(2) }}</th>
                  }
                </tr>
              </thead>
              <tbody>
                <tr>
                  @for (p of dividas()!.projecaoProximos12Meses; track p.ano + '-' + p.mes) {
                    <td style="font-size:0.78rem;white-space:nowrap">{{ moedaCurta(p.valorTotalPrevisto) }}</td>
                  }
                </tr>
              </tbody>
            </table>
          </div>
        </div>
      }
    }
  `
})
export class RelatoriosComponent implements AfterViewInit, OnDestroy {
  @ViewChild('graficoCat') catRef?: ElementRef<HTMLCanvasElement>;

  private readonly api = inject(FinancasApiService);
  private chartCat?: Chart;

  readonly ano = signal(new Date().getFullYear());
  readonly carregando = signal(true);
  readonly erro = signal<string | null>(null);
  readonly anual = signal<RelatorioAnualResponse | null>(null);
  readonly dividas = signal<RelatorioDividasResponse | null>(null);
  readonly categoriaSelecionada = signal<CategoriaAnualDto | null>(null);

  ngAfterViewInit(): void {
    this.carregar();
  }

  ngOnDestroy(): void {
    this.chartCat?.destroy();
  }

  mudarAno(delta: number): void {
    this.ano.set(this.ano() + delta);
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    this.chartCat?.destroy();

    forkJoin({
      anual: this.api.obterRelatorioAnual(this.ano()),
      dividas: this.api.obterRelatorioDividas()
    }).subscribe({
      next: ({ anual, dividas }) => {
        this.anual.set(anual);
        this.dividas.set(dividas);
        this.categoriaSelecionada.set(anual.categorias[0] ?? null);
        this.carregando.set(false);
        setTimeout(() => this.desenharGrafico(), 50);
      },
      error: (err: { error?: { erro?: string } }) => {
        this.carregando.set(false);
        this.erro.set(err?.error?.erro ?? 'Erro ao carregar relatórios.');
      }
    });
  }

  selecionarCategoria(cat: CategoriaAnualDto): void {
    this.categoriaSelecionada.set(cat);
    this.desenharGrafico();
  }

  moeda(v: number): string {
    return formatarMoeda(v);
  }

  moedaCurta(v: number): string {
    return v.toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  }

  private desenharGrafico(): void {
    const cat = this.categoriaSelecionada();
    if (!cat || !this.catRef?.nativeElement) return;
    this.chartCat?.destroy();

    const datasets: any[] = [
      {
        label: cat.categoriaNome,
        data: cat.valoresPorMes.map((m) => m.valor),
        backgroundColor: '#2F5D8A',
        borderRadius: 4
      }
    ];

    if (cat.mediaAcumuladaPorMes && cat.mediaAcumuladaPorMes.length > 0) {
      datasets.push({
        type: 'line',
        label: 'Média acumulada',
        data: cat.mediaAcumuladaPorMes.map((m) => m.valor),
        borderColor: '#2E7D57',
        borderWidth: 2,
        tension: 0.25,
        pointRadius: 2
      });
    }

    if (cat.mediaAnualAnoAnterior > 0) {
      datasets.push({
        type: 'line',
        label: `Média ${this.ano() - 1}`,
        data: cat.valoresPorMes.map(() => cat.mediaAnualAnoAnterior),
        borderColor: '#D96B00',
        borderDash: [5, 4],
        borderWidth: 2,
        pointRadius: 0
      });
    }

    if (cat.metaMensal) {
      datasets.push({
        type: 'line',
        label: 'Meta Mensal',
        data: cat.valoresPorMes.map(() => cat.metaMensal),
        borderColor: '#C45252',
        borderDash: [6, 3],
        borderWidth: 2,
        pointRadius: 0
      });
    }

    this.chartCat = new Chart(this.catRef.nativeElement, {
      type: 'bar',
      data: {
        labels: cat.valoresPorMes.map((m) => String(m.mes)),
        datasets
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        plugins: { legend: { position: 'bottom' } },
        scales: { y: { beginAtZero: true } }
      }
    });
  }
}
