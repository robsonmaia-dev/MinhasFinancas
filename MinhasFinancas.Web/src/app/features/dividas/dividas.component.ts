import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { CategoriaDto, ContaDto, DividaDto } from '../../core/models/modelos';
import { FinancasApiService } from '../../core/services/financas-api.service';
import { dataBrParaUtcIso, formatarMoeda, hojeDataBr, mascararDataBr } from '../../core/utils/formatacao';

@Component({
  selector: 'app-dividas',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="topo-pagina">
      <h2>Dívidas e Amortizações</h2>
      <button type="button" class="btn-pequeno primario" (click)="formNovaAberto.set(true)">+ Nova Dívida</button>
    </div>

    @if (erro()) {
      <div class="erro-caixa">{{ erro() }}</div>
    }
    @if (mensagem()) {
      <div class="aviso-ok">{{ mensagem() }}</div>
    }

    @if (carregando()) {
      <div class="cartao estado-info">Carregando dívidas...</div>
    } @else {
      <div class="grade-cards">
        @for (d of dividas(); track d.id) {
          <div class="cartao">
            <div class="cartao-titulo">
              <span>{{ d.nome }}</span>
              <span class="tag tag-azul">{{ d.parcelasPagas }}/{{ d.totalParcelas }} pagas</span>
            </div>
            <div class="linha-kv"><span>Valor real s/ juros</span><span>{{ moeda(d.valorRealSemJuros) }}</span></div>
            <div class="linha-kv"><span>Total c/ juros</span><span>{{ moeda(d.valorTotalComJuros) }}</span></div>
            <div class="linha-kv"><span>Juros previstos</span><span class="val-neg">{{ moeda(d.jurosTotaisPrevistos) }}</span></div>
            @if (d.saldoDevedorRealAtual !== null) {
              <div class="linha-kv"><span>Saldo real à vista</span><strong>{{ moeda(d.saldoDevedorRealAtual) }}</strong></div>
            }
            <div class="linha-kv"><span>Total já pago</span><span>{{ moeda(d.totalJaPago) }}</span></div>
            <div class="linha-kv"><span>Economizado em descontos</span><span class="val-pos">{{ moeda(d.totalEconomizadoEmDescontos) }}</span></div>
            <div style="display:flex;flex-wrap:wrap;gap:6px;margin-top:12px">
              <button type="button" class="btn-pequeno verde" (click)="abrirPagamento(d, false)">Pagar Próxima</button>
              <button type="button" class="btn-pequeno ambar" (click)="abrirPagamento(d, true)">Amortizar Última</button>
              <button type="button" class="btn-pequeno" (click)="atualizarSaldoReal(d)">Atualizar Saldo Real</button>
            </div>
          </div>
        }
      </div>
    }

    @if (formNovaAberto()) {
      <div class="modal-overlay" (click)="formNovaAberto.set(false)">
        <div class="modal-janela" (click)="$event.stopPropagation()">
          <div class="modal-head">
            <h3>Nova Dívida / Financiamento</h3>
            <button type="button" class="btn-x" (click)="formNovaAberto.set(false)">×</button>
          </div>
          <form (ngSubmit)="criar()">
            <div class="grupo-campo">
              <label class="rotulo-campo">Nome</label>
              <input class="campo-entrada" name="dNome" [(ngModel)]="dNome" required minlength="3">
            </div>
            <div class="grade-form-2">
              <div class="grupo-campo">
                <label class="rotulo-campo">Valor Real s/ Juros (R$)</label>
                <input class="campo-entrada" name="dSemJuros" type="number" step="0.01" min="0" [(ngModel)]="dSemJuros">
              </div>
              <div class="grupo-campo">
                <label class="rotulo-campo">Total c/ Juros (R$)</label>
                <input class="campo-entrada" name="dComJuros" type="number" step="0.01" min="0" [(ngModel)]="dComJuros" required>
              </div>
            </div>
            <div class="grade-form-2">
              <div class="grupo-campo">
                <label class="rotulo-campo">Total Parcelas</label>
                <input class="campo-entrada" name="dParcelas" type="number" min="1" [(ngModel)]="dParcelas" required>
              </div>
              <div class="grupo-campo">
                <label class="rotulo-campo">Valor Parcela (R$)</label>
                <input class="campo-entrada" name="dValorParc" type="number" step="0.01" min="0" [(ngModel)]="dValorParc" required>
              </div>
            </div>
            <div class="grade-form-2">
              <div class="grupo-campo">
                <label class="rotulo-campo">Dia Vencimento</label>
                <input class="campo-entrada" name="dDia" type="number" min="1" max="31" [(ngModel)]="dDia" required>
              </div>
              <div class="grupo-campo">
                <label class="rotulo-campo">Data Início (DD/MM/AAAA)</label>
                <input class="campo-entrada" name="dDataBr" type="text" inputmode="numeric" maxlength="10"
                  [ngModel]="dDataBr" (ngModelChange)="dDataBr = mascarar($event)" required>
              </div>
            </div>
            <button type="submit" class="botao botao-primario botao-bloco">Salvar Dívida</button>
          </form>
        </div>
      </div>
    }

    @if (dividaParaPagar()) {
      <div class="modal-overlay" (click)="dividaParaPagar.set(null)">
        <div class="modal-janela" (click)="$event.stopPropagation()">
          <div class="modal-head">
            <h3>{{ pAntecipada ? 'Amortizar Parcela' : 'Pagar Parcela' }} — {{ dividaParaPagar()!.nome }}</h3>
            <button type="button" class="btn-x" (click)="dividaParaPagar.set(null)">×</button>
          </div>
          <form (ngSubmit)="confirmarPagamento()">
            <div class="grade-form-2">
              <div class="grupo-campo">
                <label class="rotulo-campo">Nº da Parcela</label>
                <input class="campo-entrada" name="pNum" type="number" min="1" [max]="dividaParaPagar()!.totalParcelas" [(ngModel)]="pNum" required>
              </div>
              <div class="grupo-campo">
                <label class="rotulo-campo">Valor Pago (R$)</label>
                <input class="campo-entrada" name="pValorPago" type="number" step="0.01" min="0" [(ngModel)]="pValorPago" required>
              </div>
            </div>
            @if (descontoPreview() > 0) {
              <div class="hint-parcelas" style="background:var(--verde-suave);color:var(--verde)">
                Economia estimada de {{ moeda(descontoPreview()) }} nesta parcela!
              </div>
            }
            <div class="grupo-campo">
              <label class="rotulo-campo">Data do Pagamento (DD/MM/AAAA)</label>
              <input class="campo-entrada" name="pDataBr" type="text" inputmode="numeric" maxlength="10"
                [ngModel]="pDataBr" (ngModelChange)="pDataBr = mascarar($event)" required>
            </div>
            <div class="grupo-campo">
              <label class="rotulo-campo">Debitar da Conta (opcional)</label>
              <select class="campo-entrada" name="pContaId" [(ngModel)]="pContaId">
                <option value="">Apenas dar baixa na dívida</option>
                @for (c of contas(); track c.id) {
                  <option [value]="c.id">{{ c.nome }} ({{ moeda(c.saldo) }})</option>
                }
              </select>
            </div>
            <button type="submit" class="botao botao-primario botao-bloco" style="background:var(--verde)">Confirmar Pagamento</button>
          </form>
        </div>
      </div>
    }
  `
})
export class DividasComponent implements OnInit {
  private readonly api = inject(FinancasApiService);

  readonly dividas = signal<DividaDto[]>([]);
  readonly contas = signal<ContaDto[]>([]);
  readonly categorias = signal<CategoriaDto[]>([]);
  readonly carregando = signal(true);
  readonly erro = signal<string | null>(null);
  readonly mensagem = signal<string | null>(null);

  readonly formNovaAberto = signal(false);
  dNome = '';
  dSemJuros: number | null = null;
  dComJuros = 0;
  dParcelas = 12;
  dValorParc = 0;
  dDia = 10;
  dDataBr = hojeDataBr();

  readonly dividaParaPagar = signal<DividaDto | null>(null);
  pNum = 1;
  pValorPago = 0;
  pDataBr = hojeDataBr();
  pAntecipada = false;
  pContaId = '';

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    forkJoin({
      dividas: this.api.listarDividas(),
      contas: this.api.listarContas(),
      categorias: this.api.listarCategorias()
    }).subscribe({
      next: ({ dividas, contas, categorias }) => {
        this.dividas.set(dividas);
        this.contas.set(contas);
        this.categorias.set(categorias);
        this.carregando.set(false);
      },
      error: (err: { error?: { erro?: string } }) => {
        this.carregando.set(false);
        this.erro.set(err?.error?.erro ?? 'Erro ao carregar dívidas.');
      }
    });
  }

  mascarar(v: string): string {
    return mascararDataBr(v);
  }

  descontoPreview(): number {
    const d = this.dividaParaPagar();
    if (!d) return 0;
    const parcela = d.parcelas.find((p) => p.numeroParcela === Number(this.pNum));
    if (!parcela) return 0;
    return Math.max(0, parcela.valorOriginal - Number(this.pValorPago || 0));
  }

  abrirPagamento(d: DividaDto, ultima: boolean): void {
    const pendentes = d.parcelas.filter((p) => p.status === 'Pendente');
    if (pendentes.length === 0) {
      this.erro.set('Todas as parcelas desta dívida já foram pagas.');
      return;
    }
    const alvo = ultima ? pendentes[pendentes.length - 1] : pendentes[0];
    this.dividaParaPagar.set(d);
    this.pNum = alvo.numeroParcela;
    this.pValorPago = alvo.valorOriginal;
    this.pDataBr = hojeDataBr();
    this.pAntecipada = ultima;
    this.pContaId = '';
  }

  criar(): void {
    const dataUtc = dataBrParaUtcIso(this.dDataBr);
    if (!dataUtc) {
      this.erro.set('Data de início inválida. Use DD/MM/AAAA.');
      return;
    }

    this.api.criarDivida({
      nome: this.dNome.trim(),
      valorTotalComJuros: Number(this.dComJuros),
      totalParcelas: Number(this.dParcelas),
      valorParcela: Number(this.dValorParc),
      valorRealSemJuros: this.dSemJuros ? Number(this.dSemJuros) : null,
      dataInicio: dataUtc,
      diaVencimento: Number(this.dDia),
      saldoDevedorRealAtual: this.dSemJuros ? Number(this.dSemJuros) : null
    }).subscribe({
      next: () => {
        this.formNovaAberto.set(false);
        this.mostrarOk('Dívida cadastrada!');
        this.carregar();
      },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao criar dívida.')
    });
  }

  confirmarPagamento(): void {
    const d = this.dividaParaPagar();
    if (!d) return;
    const dataUtc = dataBrParaUtcIso(this.pDataBr);
    if (!dataUtc) {
      this.erro.set('Data inválida. Use DD/MM/AAAA.');
      return;
    }

    this.api.pagarParcelaDivida(d.id, Number(this.pNum), {
      valorPago: Number(this.pValorPago),
      dataPagamento: dataUtc,
      antecipada: this.pAntecipada,
      contaId: this.pContaId || null,
      categoriaId: this.categorias()[0]?.id ?? null
    }).subscribe({
      next: (res) => {
        this.dividaParaPagar.set(null);
        const descMsg = res.valorDesconto && res.valorDesconto > 0 ? ` Desconto: ${this.moeda(res.valorDesconto)}!` : '';
        this.mostrarOk(`Parcela ${res.numeroParcela} quitada.${descMsg}`);
        this.carregar();
      },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao pagar parcela.')
    });
  }

  atualizarSaldoReal(d: DividaDto): void {
    const val = prompt(`Novo saldo devedor real à vista para "${d.nome}":`, String(d.saldoDevedorRealAtual ?? d.saldoDevedorContratualRestante));
    if (val === null) return;
    const num = Number(val.replace(',', '.'));
    if (Number.isNaN(num) || num < 0) return;

    this.api.atualizarSaldoRealDivida(d.id, num).subscribe({
      next: () => {
        this.mostrarOk('Saldo devedor real atualizado!');
        this.carregar();
      },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao atualizar saldo.')
    });
  }

  moeda(v: number): string {
    return formatarMoeda(v);
  }

  private mostrarOk(msg: string): void {
    this.mensagem.set(msg);
    setTimeout(() => this.mensagem.set(null), 3500);
  }
}
