import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Observable, forkJoin } from 'rxjs';
import { ContaDto, InvestimentoDto } from '../../core/models/modelos';
import { FinancasApiService } from '../../core/services/financas-api.service';
import { dataBrParaUtcIso, formatarDataCurta, formatarMoeda, hojeDataBr, isoParaDataBr } from '../../core/utils/formatacao';
import { CampoDataBrComponent } from '../shared/campo-data-br.component';

@Component({
  selector: 'app-reservas',
  standalone: true,
  imports: [CommonModule, FormsModule, CampoDataBrComponent],
  template: `
    <div class="topo-pagina">
      <h2>Reservas e Investimentos</h2>
      <button type="button" class="btn-pequeno primario" (click)="abrirFormCofrinho()">+ Novo Cofrinho</button>
    </div>

    @if (erro()) {
      <div class="erro-caixa">{{ erro() }}</div>
    }
    @if (mensagem()) {
      <div class="aviso-ok">{{ mensagem() }}</div>
    }

    @if (carregando()) {
      <div class="cartao estado-info">Carregando reservas...</div>
    } @else {
      <div class="grade-cards">
        @for (inv of investimentos(); track inv.id) {
          <div class="cartao">
            <div class="cartao-titulo">
              <span>{{ inv.nome }}</span>
              <span class="tag" [class.tag-verde]="inv.rendimentoAcumulado >= 0" [class.tag-salmao]="inv.rendimentoAcumulado < 0">
                Rend.: {{ moeda(inv.rendimentoAcumulado) }}
              </span>
            </div>
            @if (inv.descricao) {
              <p style="font-size:0.8rem;color:var(--texto-suave);margin-bottom:6px">{{ inv.descricao }}</p>
            }
            <div style="font-size:1.45rem;font-weight:900;color:var(--azul-escuro);margin:4px 0 8px">
              {{ moeda(inv.saldoAtual) }}
            </div>
            <div class="linha-kv"><span>Investido líquido</span><span>{{ moeda(inv.valorInvestidoLiquido) }}</span></div>
            @if (inv.meta) {
              <div class="linha-kv"><span>Meta</span><span>{{ moeda(inv.meta) }}</span></div>
            }
            @if (inv.aporteMensalSugerido !== null) {
              <div class="linha-kv"><span>Aporte sugerido/mês</span><strong>{{ moeda(inv.aporteMensalSugerido) }}</strong></div>
            }
            <div style="display:flex;flex-wrap:wrap;gap:6px;margin-top:10px">
              <button type="button" class="btn-pequeno verde" (click)="abrirMovimentacao(inv, 'aporte')">Aportar</button>
              <button type="button" class="btn-pequeno perigo" (click)="abrirMovimentacao(inv, 'resgate')">Resgatar</button>
              <button type="button" class="btn-pequeno ambar" (click)="abrirMovimentacao(inv, 'saldo')">Atualizar Saldo</button>
              <button type="button" class="btn-pequeno" (click)="abrirFormCofrinho(inv)">Editar</button>
              <button type="button" class="btn-pequeno perigo" (click)="excluir(inv)">Excluir</button>
            </div>
          </div>
        }
      </div>
    }

    @if (formNovoAberto()) {
      <div class="modal-overlay" (click)="formNovoAberto.set(false)">
        <div class="modal-janela" (click)="$event.stopPropagation()">
          <div class="modal-head">
            <h3>{{ invEditando() ? 'Editar Cofrinho' : 'Novo Investimento / Cofrinho' }}</h3>
            <button type="button" class="btn-x" (click)="formNovoAberto.set(false)">×</button>
          </div>
          <form (ngSubmit)="criar()">
            <div class="grupo-campo">
              <label class="rotulo-campo">Nome</label>
              <input class="campo-entrada" name="nNome" [(ngModel)]="nNome" required minlength="3">
            </div>
            <div class="grupo-campo">
              <label class="rotulo-campo">Objetivo / Descrição (opcional)</label>
              <input class="campo-entrada" name="nDesc" [(ngModel)]="nDesc" maxlength="300" placeholder="Ex.: Reserva de emergência ou viagem">
            </div>
            <div class="grade-form-2">
              @if (!invEditando()) {
                <div class="grupo-campo">
                  <label class="rotulo-campo">Saldo Inicial (R$)</label>
                  <input class="campo-entrada" name="nSaldo" type="number" step="0.01" min="0" [(ngModel)]="nSaldo" required>
                </div>
              }
              <div class="grupo-campo">
                <label class="rotulo-campo">Meta (opcional)</label>
                <input class="campo-entrada" name="nMeta" type="number" step="0.01" min="0" [(ngModel)]="nMeta">
              </div>
            </div>
            <div class="grupo-campo">
              <label class="rotulo-campo">Data Meta (DD/MM/AAAA, opcional)</label>
              <app-campo-data-br name="nDataMetaBr" [(valor)]="nDataMetaBr"></app-campo-data-br>
            </div>
            <button type="submit" class="botao botao-primario botao-bloco">Salvar Cofrinho</button>
          </form>
        </div>
      </div>
    }

    @if (invAtivo()) {
      <div class="modal-overlay" (click)="invAtivo.set(null)">
        <div class="modal-janela" (click)="$event.stopPropagation()">
          <div class="modal-head">
            <h3>{{ tituloMov() }} — {{ invAtivo()!.nome }}</h3>
            <button type="button" class="btn-x" (click)="invAtivo.set(null)">×</button>
          </div>
          <form (ngSubmit)="confirmarMov()">
            <div class="grade-form-2">
              <div class="grupo-campo">
                <label class="rotulo-campo">{{ tipoMov() === 'saldo' ? 'Novo Saldo Atual (R$)' : 'Valor (R$)' }}</label>
                <input class="campo-entrada" name="mValor" type="number" step="0.01" min="0" [(ngModel)]="mValor" required>
              </div>
              <div class="grupo-campo">
                <label class="rotulo-campo">Data (DD/MM/AAAA)</label>
                <app-campo-data-br name="mDataBr" [(valor)]="mDataBr" [required]="true"></app-campo-data-br>
              </div>
            </div>
            @if (tipoMov() !== 'saldo') {
              <div class="grupo-campo">
                <label class="rotulo-campo">{{ tipoMov() === 'aporte' ? 'Debitar de qual conta? (opcional)' : 'Creditar em qual conta? (opcional)' }}</label>
                <select class="campo-entrada" name="mContaId" [(ngModel)]="mContaId">
                  <option value="">Não movimentar conta bancária</option>
                  @for (c of contas(); track c.id) {
                    <option [value]="c.id">{{ c.nome }} ({{ moeda(c.saldo) }})</option>
                  }
                </select>
              </div>
            }
            <div class="grupo-campo">
              <label class="rotulo-campo">Observação</label>
              <input class="campo-entrada" name="mObs" [(ngModel)]="mObs">
            </div>
            <button type="submit" class="botao botao-primario botao-bloco">Confirmar</button>
          </form>
        </div>
      </div>
    }
  `
})
export class ReservasComponent implements OnInit {
  private readonly api = inject(FinancasApiService);

  readonly investimentos = signal<InvestimentoDto[]>([]);
  readonly contas = signal<ContaDto[]>([]);
  readonly carregando = signal(true);
  readonly erro = signal<string | null>(null);
  readonly mensagem = signal<string | null>(null);

  readonly formNovoAberto = signal(false);
  readonly invEditando = signal<InvestimentoDto | null>(null);
  nNome = '';
  nDesc = '';
  nSaldo = 0;
  nMeta: number | null = null;
  nDataMetaBr = '';

  readonly invAtivo = signal<InvestimentoDto | null>(null);
  readonly tipoMov = signal<'aporte' | 'resgate' | 'saldo'>('aporte');
  mValor = 0;
  mDataBr = hojeDataBr();
  mContaId = '';
  mObs = '';

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    forkJoin({
      investimentos: this.api.listarInvestimentos(),
      contas: this.api.listarContas()
    }).subscribe({
      next: ({ investimentos, contas }) => {
        this.investimentos.set(investimentos);
        this.contas.set(contas);
        this.carregando.set(false);
      },
      error: (err: { error?: { erro?: string } }) => {
        this.carregando.set(false);
        this.erro.set(err?.error?.erro ?? 'Erro ao carregar reservas.');
      }
    });
  }

  tituloMov(): string {
    if (this.tipoMov() === 'aporte') return 'Aportar';
    if (this.tipoMov() === 'resgate') return 'Resgatar';
    return 'Atualizar Saldo';
  }

  abrirFormCofrinho(inv?: InvestimentoDto): void {
    this.invEditando.set(inv ?? null);
    this.nNome = inv?.nome ?? '';
    this.nDesc = inv?.descricao ?? '';
    this.nSaldo = inv?.saldoAtual ?? 0;
    this.nMeta = inv?.meta ?? null;
    this.nDataMetaBr = inv?.dataMeta ? isoParaDataBr(inv.dataMeta) : '';
    this.formNovoAberto.set(true);
  }

  excluir(inv: InvestimentoDto): void {
    if (inv.saldoAtual > 0) {
      this.erro.set('Resgate todo o saldo do cofrinho antes de excluí-lo.');
      return;
    }
    if (!confirm(`Excluir definitivamente o cofrinho "${inv.nome}"?`)) return;
    this.api.excluirInvestimento(inv.id).subscribe({
      next: () => {
        this.mostrarOk('Cofrinho excluído!');
        this.carregar();
      },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao excluir cofrinho.')
    });
  }

  abrirMovimentacao(inv: InvestimentoDto, tipo: 'aporte' | 'resgate' | 'saldo'): void {
    this.invAtivo.set(inv);
    this.tipoMov.set(tipo);
    this.mValor = tipo === 'saldo' ? inv.saldoAtual : 0;
    this.mDataBr = hojeDataBr();
    this.mContaId = '';
    this.mObs = '';
  }

  criar(): void {
    const dataMetaUtc = this.nDataMetaBr ? dataBrParaUtcIso(this.nDataMetaBr) : null;
    if (this.nDataMetaBr && !dataMetaUtc) {
      this.erro.set('Data meta inválida. Use DD/MM/AAAA.');
      return;
    }

    const edit = this.invEditando();
    const obs$: Observable<unknown> = edit
      ? this.api.editarInvestimento(edit.id, {
          nome: this.nNome.trim(),
          descricao: this.nDesc.trim() || null,
          meta: this.nMeta ? Number(this.nMeta) : null,
          dataMeta: dataMetaUtc
        })
      : this.api.criarInvestimento({
          nome: this.nNome.trim(),
          saldoInicial: Number(this.nSaldo),
          meta: this.nMeta ? Number(this.nMeta) : null,
          dataMeta: dataMetaUtc,
          descricao: this.nDesc.trim() || null
        });
    obs$.subscribe({
      next: () => {
        this.formNovoAberto.set(false);
        this.mostrarOk(edit ? 'Cofrinho atualizado!' : 'Cofrinho criado!');
        this.carregar();
      },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao salvar cofrinho.')
    });
  }

  confirmarMov(): void {
    const inv = this.invAtivo();
    if (!inv) return;
    const dataUtc = dataBrParaUtcIso(this.mDataBr);
    if (!dataUtc) {
      this.erro.set('Data inválida. Use DD/MM/AAAA.');
      return;
    }

    let obs$: Observable<unknown>;
    if (this.tipoMov() === 'aporte') {
      obs$ = this.api.aportarInvestimento(inv.id, {
        valor: Number(this.mValor),
        data: dataUtc,
        contaId: this.mContaId || null,
        observacao: this.mObs || null
      });
    } else if (this.tipoMov() === 'resgate') {
      obs$ = this.api.resgatarInvestimento(inv.id, {
        valor: Number(this.mValor),
        data: dataUtc,
        contaId: this.mContaId || null,
        observacao: this.mObs || null
      });
    } else {
      obs$ = this.api.atualizarSaldoInvestimento(inv.id, {
        novoSaldoAtual: Number(this.mValor),
        data: dataUtc,
        observacao: this.mObs || null
      });
    }

    obs$.subscribe({
      next: () => {
        this.invAtivo.set(null);
        this.mostrarOk('Movimentação registrada!');
        this.carregar();
      },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao salvar movimentação.')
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
