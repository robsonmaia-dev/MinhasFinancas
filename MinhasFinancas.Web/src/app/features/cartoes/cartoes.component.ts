import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Observable, Subscription, forkJoin } from 'rxjs';
import { CartaoDto, ContaDto, FaturaCartaoDto } from '../../core/models/modelos';
import { FinancasApiService } from '../../core/services/financas-api.service';
import { ModalLancamentoService } from '../../core/services/modal-lancamento.service';
import {
  dataBrParaUtcIso,
  formatarDataCurta,
  formatarMoeda,
  hojeDataBr,
  mascararDataBr
} from '../../core/utils/formatacao';

@Component({
  selector: 'app-cartoes',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="topo-pagina">
      <h2>Cartões e Faturas Fechadas</h2>
      <div class="acoes-topo">
        <button type="button" class="btn-pequeno" (click)="abrirFormCartao()">+ Novo Cartão</button>
        <button type="button" class="btn-pequeno primario" (click)="modalLanc.abrir('cartao', cartaoSelecionado()?.id ?? null)">+ Gasto no Cartão</button>
      </div>
    </div>

    @if (erro()) {
      <div class="erro-caixa">{{ erro() }}</div>
    }
    @if (mensagem()) {
      <div class="aviso-ok">{{ mensagem() }}</div>
    }

    @if (carregando()) {
      <div class="cartao estado-info">Carregando cartões...</div>
    } @else {
      <div class="grade-cards">
        @for (c of cartoes(); track c.id) {
          <div class="cartao card-selecionavel" [class.selecionado]="cartaoSelecionado()?.id === c.id" (click)="selecionarCartao(c)">
            <div class="cartao-titulo">
              <span>{{ c.nome }}</span>
              <span class="tag tag-azul">Fecha {{ c.diaFechamento }} • Vence {{ c.diaVencimento }}</span>
            </div>
            <div class="linha-kv"><span>Limite disponível</span><strong class="val-pos">{{ moeda(c.limiteDisponivel) }}</strong></div>
            <div class="linha-kv"><span>Limite total</span><span>{{ moeda(c.limite) }}</span></div>
            <div class="trilho-progresso" style="margin:8px 0 12px">
              <div class="fill-progresso"
                [class.alerta]="percentualUsado(c) >= 75 && percentualUsado(c) < 95"
                [class.estouro]="percentualUsado(c) >= 95"
                [style.width.%]="percentualUsado(c)">
              </div>
            </div>
            <div style="display:flex;flex-wrap:wrap;gap:6px" (click)="$event.stopPropagation()">
              <button type="button" class="btn-pequeno" (click)="abrirFormCartao(c)">Editar</button>
              <button type="button" class="btn-pequeno" (click)="alterarLimite(c)">Alterar Limite</button>
              <button type="button" class="btn-pequeno primario" (click)="modalLanc.abrir('cartao', c.id)">+ Gasto</button>
            </div>
          </div>
        }
      </div>

      @if (cartaoSelecionado()) {
        <div class="cartao">
          <div class="cartao-titulo" style="flex-wrap:wrap;gap:8px">
            <span>Faturas — {{ cartaoSelecionado()!.nome }}</span>
            <div style="display:flex;gap:6px">
              <button type="button" class="btn-pequeno" [class.primario]="filtroFaturas() === 'abertas'" (click)="filtroFaturas.set('abertas')">
                Abertas &amp; Futuras
              </button>
              <button type="button" class="btn-pequeno" [class.primario]="filtroFaturas() === 'pagas'" (click)="filtroFaturas.set('pagas')">
                Pagas
              </button>
              <button type="button" class="btn-pequeno" [class.primario]="filtroFaturas() === 'todas'" (click)="filtroFaturas.set('todas')">
                Todas
              </button>
            </div>
          </div>

          @if (faturasFiltradas().length === 0) {
            <p style="font-size:0.86rem;color:var(--texto-suave)">Nenhuma fatura nesta visualização.</p>
          }

          @for (f of faturasFiltradas(); track f.ano + '-' + f.mes) {
            <div class="fatura-box">
              <div class="fatura-head">
                <div>
                  <strong>{{ f.mes }}/{{ f.ano }}</strong>
                  <span class="tag" style="margin-left:8px"
                    [class.tag-verde]="f.status === 'Paga'"
                    [class.tag-ambar]="f.status === 'Aberta'"
                    [class.tag-salmao]="f.status === 'Fechada'">
                    {{ f.status }}
                  </span>
                  @if (ehFaturaFutura(f)) {
                    <span class="tag tag-azul" style="margin-left:6px">Fatura Futura</span>
                  }
                  <div style="font-size:0.76rem;color:var(--texto-suave);margin-top:2px">
                    Fecha: {{ dataCurta(f.dataFechamento) }} • Vence: {{ dataCurta(f.dataVencimento) }}
                  </div>
                </div>
                <div style="display:flex;align-items:center;gap:8px;flex-wrap:wrap">
                  <strong style="font-size:1.05rem">{{ moeda(f.valorTotal) }}</strong>
                  @if (f.id !== guidVazio && f.status === 'Aberta') {
                    <button type="button" class="btn-pequeno ambar" (click)="fecharFatura(f)">Fechar</button>
                  }
                  @if (f.id !== guidVazio && f.status !== 'Paga') {
                    <button type="button" class="btn-pequeno verde" (click)="abrirPagamento(f)">Pagar</button>
                  } @else if (f.status === 'Paga') {
                    <button type="button" class="btn-pequeno perigo" (click)="estornarPagamento(f)">Estornar Pag.</button>
                  }
                  <button type="button" class="btn-pequeno" (click)="alternarExpansao(f.ano + '-' + f.mes)">
                    {{ faturaExpandidaChave() === (f.ano + '-' + f.mes) ? 'Ocultar' : 'Itens (' + f.lancamentos.length + ')' }}
                  </button>
                </div>
              </div>

              @if (faturaExpandidaChave() === (f.ano + '-' + f.mes)) {
                <div class="fatura-itens">
                  @if (f.lancamentos.length === 0) {
                    <p style="font-size:0.82rem;color:var(--texto-suave)">Sem lançamentos nesta fatura futura até o momento.</p>
                  }
                  @for (item of f.lancamentos; track item.transacaoId) {
                    <div class="linha-kv">
                      <div>
                        <strong>{{ item.descricao }}</strong>
                        @if (item.numeroParcela && item.totalParcelas) {
                          <span class="tag tag-azul" style="margin-left:6px">{{ item.numeroParcela }}/{{ item.totalParcelas }}</span>
                        }
                        <div style="font-size:0.74rem;color:var(--texto-suave)">Compra em {{ dataCurta(item.dataCompra) }} • {{ item.categoriaNome }}</div>
                      </div>
                      <div style="display:flex;align-items:center;gap:8px">
                        <strong>{{ moeda(item.valor) }}</strong>
                        @if (f.status !== 'Paga') {
                          <button type="button" class="btn-pequeno perigo" (click)="excluirItemFatura(item.transacaoId, item.descricao)">×</button>
                        }
                      </div>
                    </div>
                  }
                </div>
              }
            </div>
          }
        </div>
      }
    }

    @if (formCartaoAberto()) {
      <div class="modal-overlay" (click)="formCartaoAberto.set(false)">
        <div class="modal-janela" (click)="$event.stopPropagation()">
          <div class="modal-head">
            <h3>{{ cartaoEditando() ? 'Editar Cartão' : 'Novo Cartão' }}</h3>
            <button type="button" class="btn-x" (click)="formCartaoAberto.set(false)">×</button>
          </div>
          <form (ngSubmit)="salvarCartao()">
            <div class="grupo-campo">
              <label class="rotulo-campo">Nome do Cartão</label>
              <input class="campo-entrada" name="cNome" [(ngModel)]="cNome" required>
            </div>
            @if (!cartaoEditando()) {
              <div class="grupo-campo">
                <label class="rotulo-campo">Limite Total (R$)</label>
                <input class="campo-entrada" name="cLimite" type="number" step="0.01" min="0" [(ngModel)]="cLimite" required>
              </div>
            }
            <div class="grade-form-2">
              <div class="grupo-campo">
                <label class="rotulo-campo">Dia Fechamento</label>
                <input class="campo-entrada" name="cFecha" type="number" min="1" max="31" [(ngModel)]="cFecha" required>
              </div>
              <div class="grupo-campo">
                <label class="rotulo-campo">Dia Vencimento</label>
                <input class="campo-entrada" name="cVence" type="number" min="1" max="31" [(ngModel)]="cVence" required>
              </div>
            </div>
            <div class="grupo-campo">
              <label class="rotulo-campo">Conta Pagamento Padrão</label>
              <select class="campo-entrada" name="cContaPadrao" [(ngModel)]="cContaPadrao">
                <option value="">Nenhuma</option>
                @for (conta of contas(); track conta.id) {
                  <option [value]="conta.id">{{ conta.nome }}</option>
                }
              </select>
            </div>
            <button type="submit" class="botao botao-primario botao-bloco">Salvar Cartão</button>
          </form>
        </div>
      </div>
    }

    @if (faturaParaPagar()) {
      <div class="modal-overlay" (click)="faturaParaPagar.set(null)">
        <div class="modal-janela" (click)="$event.stopPropagation()">
          <div class="modal-head">
            <h3>Pagar Fatura {{ faturaParaPagar()!.mes }}/{{ faturaParaPagar()!.ano }}</h3>
            <button type="button" class="btn-x" (click)="faturaParaPagar.set(null)">×</button>
          </div>
          <p style="font-size:0.9rem;margin-bottom:12px">Total a debitar: <strong>{{ moeda(faturaParaPagar()!.valorTotal) }}</strong></p>
          <form (ngSubmit)="confirmarPagamento()">
            <div class="grupo-campo">
              <label class="rotulo-campo">Conta Pagadora</label>
              <select class="campo-entrada" name="pagContaId" [(ngModel)]="pagContaId" required>
                @for (conta of contas(); track conta.id) {
                  <option [value]="conta.id">{{ conta.nome }} ({{ moeda(conta.saldo) }})</option>
                }
              </select>
            </div>
            <div class="grupo-campo">
              <label class="rotulo-campo">Data do Pagamento (DD/MM/AAAA)</label>
              <input class="campo-entrada" name="pagDataBr" type="text" inputmode="numeric" maxlength="10"
                [ngModel]="pagDataBr" (ngModelChange)="pagDataBr = mascarar($event)" required>
            </div>
            <button type="submit" class="botao botao-primario botao-bloco" style="background:var(--verde)">Confirmar Pagamento</button>
          </form>
        </div>
      </div>
    }
  `
})
export class CartoesComponent implements OnInit, OnDestroy {
  private readonly api = inject(FinancasApiService);
  readonly modalLanc = inject(ModalLancamentoService);
  private sub?: Subscription;

  readonly guidVazio = '00000000-0000-0000-0000-000000000000';
  readonly cartoes = signal<CartaoDto[]>([]);
  readonly contas = signal<ContaDto[]>([]);
  readonly cartaoSelecionado = signal<CartaoDto | null>(null);
  readonly faturas = signal<FaturaCartaoDto[]>([]);
  readonly filtroFaturas = signal<'abertas' | 'pagas' | 'todas'>('abertas');
  readonly faturaExpandidaChave = signal<string | null>(null);
  readonly carregando = signal(true);
  readonly erro = signal<string | null>(null);
  readonly mensagem = signal<string | null>(null);

  readonly faturasFiltradas = computed(() => {
    const filtro = this.filtroFaturas();
    const lista = this.faturas();
    if (filtro === 'abertas') {
      return lista
        .filter((f) => f.status !== 'Paga')
        .sort((a, b) => (a.ano * 100 + a.mes) - (b.ano * 100 + b.mes));
    }
    if (filtro === 'pagas') {
      return lista
        .filter((f) => f.status === 'Paga')
        .sort((a, b) => (b.ano * 100 + b.mes) - (a.ano * 100 + a.mes));
    }
    return [...lista].sort((a, b) => (b.ano * 100 + b.mes) - (a.ano * 100 + a.mes));
  });

  readonly formCartaoAberto = signal(false);
  readonly cartaoEditando = signal<CartaoDto | null>(null);
  cNome = '';
  cLimite = 1000;
  cFecha = 3;
  cVence = 10;
  cContaPadrao = '';

  readonly faturaParaPagar = signal<FaturaCartaoDto | null>(null);
  pagContaId = '';
  pagDataBr = hojeDataBr();

  ngOnInit(): void {
    this.carregar();
    this.sub = this.modalLanc.dadosAlterados$.subscribe(() => this.carregar());
  }

  ngOnDestroy(): void {
    this.sub?.unsubscribe();
  }

  mascarar(v: string): string {
    return mascararDataBr(v);
  }

  carregar(): void {
    this.carregando.set(true);
    forkJoin({
      cartoes: this.api.listarCartoes(),
      contas: this.api.listarContas()
    }).subscribe({
      next: ({ cartoes, contas }) => {
        this.cartoes.set(cartoes);
        this.contas.set(contas);
        this.carregando.set(false);
        const atualId = this.cartaoSelecionado()?.id;
        const escolhido = cartoes.find((c) => c.id === atualId) ?? cartoes[0] ?? null;
        if (escolhido) {
          this.selecionarCartao(escolhido);
        }
      },
      error: (err: { error?: { erro?: string } }) => {
        this.carregando.set(false);
        this.erro.set(err?.error?.erro ?? 'Erro ao carregar cartões.');
      }
    });
  }

  selecionarCartao(c: CartaoDto): void {
    this.cartaoSelecionado.set(c);
    this.api.listarFaturas(c.id, undefined, undefined, true, 12).subscribe({
      next: (lista) => this.faturas.set(lista),
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao carregar faturas.')
    });
  }

  alternarExpansao(chave: string): void {
    this.faturaExpandidaChave.set(this.faturaExpandidaChave() === chave ? null : chave);
  }

  ehFaturaFutura(f: FaturaCartaoDto): boolean {
    const agora = new Date();
    const atual = agora.getFullYear() * 100 + (agora.getMonth() + 1);
    return (f.ano * 100 + f.mes) > atual;
  }

  percentualUsado(c: CartaoDto): number {
    if (c.limite <= 0) return 0;
    const usado = Math.max(0, c.limite - c.limiteDisponivel);
    return Math.min(100, Math.round((usado / c.limite) * 100));
  }

  abrirFormCartao(c?: CartaoDto): void {
    this.cartaoEditando.set(c ?? null);
    this.cNome = c?.nome ?? '';
    this.cLimite = c?.limite ?? 1000;
    this.cFecha = c?.diaFechamento ?? 3;
    this.cVence = c?.diaVencimento ?? 10;
    this.cContaPadrao = c?.contaPagamentoPadraoId ?? '';
    this.formCartaoAberto.set(true);
  }

  salvarCartao(): void {
    const edit = this.cartaoEditando();
    const obs$: Observable<unknown> = edit
      ? this.api.editarCartao(edit.id, {
          nome: this.cNome,
          diaFechamento: Number(this.cFecha),
          diaVencimento: Number(this.cVence),
          contaPagamentoPadraoId: this.cContaPadrao || null
        })
      : this.api.criarCartao({
          nome: this.cNome,
          limite: Number(this.cLimite),
          diaFechamento: Number(this.cFecha),
          diaVencimento: Number(this.cVence),
          contaPagamentoPadraoId: this.cContaPadrao || null
        });

    obs$.subscribe({
      next: () => {
        this.formCartaoAberto.set(false);
        this.mostrarOk('Cartão salvo com sucesso!');
        this.carregar();
      },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao salvar cartão.')
    });
  }

  alterarLimite(c: CartaoDto): void {
    const novo = prompt(`Novo limite para ${c.nome}:`, String(c.limite));
    if (novo === null) return;
    const valor = Number(novo.replace(',', '.'));
    if (Number.isNaN(valor) || valor < 0) return;

    this.api.alterarLimiteCartao(c.id, valor).subscribe({
      next: () => {
        this.mostrarOk('Limite atualizado!');
        this.carregar();
      },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao alterar limite.')
    });
  }

  fecharFatura(f: FaturaCartaoDto): void {
    this.api.fecharFatura(f.id).subscribe({
      next: () => {
        this.mostrarOk(`Fatura ${f.mes}/${f.ano} fechada!`);
        this.carregar();
      },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao fechar fatura.')
    });
  }

  abrirPagamento(f: FaturaCartaoDto): void {
    this.faturaParaPagar.set(f);
    this.pagContaId = this.cartaoSelecionado()?.contaPagamentoPadraoId ?? this.contas()[0]?.id ?? '';
    this.pagDataBr = hojeDataBr();
  }

  confirmarPagamento(): void {
    const f = this.faturaParaPagar();
    if (!f) return;
    const dataUtc = dataBrParaUtcIso(this.pagDataBr);
    if (!dataUtc) {
      this.erro.set('Data inválida. Use DD/MM/AAAA.');
      return;
    }

    this.api.pagarFatura(f.id, {
      contaId: this.pagContaId,
      dataPagamento: dataUtc
    }).subscribe({
      next: () => {
        this.faturaParaPagar.set(null);
        this.mostrarOk(`Fatura ${f.mes}/${f.ano} paga!`);
        this.carregar();
      },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao pagar fatura.')
    });
  }

  estornarPagamento(f: FaturaCartaoDto): void {
    if (!confirm(`Estornar pagamento da fatura ${f.mes}/${f.ano}?`)) return;
    this.api.estornarPagamentoFatura(f.id).subscribe({
      next: () => {
        this.mostrarOk('Pagamento estornado!');
        this.carregar();
      },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao estornar pagamento.')
    });
  }

  excluirItemFatura(txId: string, desc: string): void {
    if (!confirm(`Excluir "${desc}" desta fatura?`)) return;
    this.api.excluirTransacao(txId, false).subscribe({
      next: () => {
        this.mostrarOk('Item removido da fatura.');
        this.carregar();
      },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao excluir item.')
    });
  }

  moeda(v: number): string {
    return formatarMoeda(v);
  }

  dataCurta(iso: string): string {
    return formatarDataCurta(iso);
  }

  private mostrarOk(msg: string): void {
    this.mensagem.set(msg);
    setTimeout(() => this.mensagem.set(null), 3500);
  }
}
