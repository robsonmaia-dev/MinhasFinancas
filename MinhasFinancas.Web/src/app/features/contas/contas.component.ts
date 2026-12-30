import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Subscription, forkJoin } from 'rxjs';
import { ContaDto, TransferenciaDto } from '../../core/models/modelos';
import { FinancasApiService } from '../../core/services/financas-api.service';
import { ModalLancamentoService } from '../../core/services/modal-lancamento.service';
import { dataInputParaUtcIso, formatarDataCurta, formatarMoeda, hojeParaInput } from '../../core/utils/formatacao';

@Component({
  selector: 'app-contas',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="topo-pagina">
      <h2>Contas e Transferências</h2>
      <div class="acoes-topo">
        <button type="button" class="btn-pequeno" (click)="abrirFormConta()">+ Nova Conta</button>
        <button type="button" class="btn-pequeno primario" (click)="modalLanc.abrir('transferencia')">⇄ Transferir</button>
      </div>
    </div>

    @if (erro()) {
      <div class="erro-caixa">{{ erro() }}</div>
    }
    @if (mensagem()) {
      <div class="aviso-ok">{{ mensagem() }}</div>
    }

    @if (carregando()) {
      <div class="cartao estado-info">Carregando contas...</div>
    } @else {
      <div class="grade-cards">
        @for (c of contas(); track c.id) {
          <div class="cartao">
            <div class="cartao-titulo">
              <span>{{ c.nome }}</span>
              @if (c.permiteSaldoNegativo) {
                <span class="tag tag-ambar">Permite negativo</span>
              }
            </div>
            <div style="font-size:1.45rem;font-weight:900;margin:6px 0 12px"
              [class.val-pos]="c.saldo > 0"
              [class.val-neg]="c.saldo < 0">
              {{ moeda(c.saldo) }}
            </div>
            <div style="display:flex;gap:8px;flex-wrap:wrap">
              <button type="button" class="btn-pequeno" (click)="abrirFormConta(c)">Editar</button>
              <button type="button" class="btn-pequeno ambar" (click)="abrirAjuste(c)">Ajustar Saldo</button>
            </div>
          </div>
        }
      </div>

      <div class="cartao">
        <div class="cartao-titulo"><span>Transferências Recentes</span><span class="tag tag-azul">{{ transferencias().length }}</span></div>
        @if (transferencias().length === 0) {
          <p style="font-size:0.86rem;color:var(--texto-suave)">Nenhuma transferência registrada.</p>
        } @else {
          <div class="tabela-wrap">
            <table class="tabela-dados">
              <thead>
                <tr><th>Data</th><th>Descrição</th><th>Origem</th><th>Destino</th><th>Valor</th><th>Ação</th></tr>
              </thead>
              <tbody>
                @for (tr of transferencias().slice(0, 40); track tr.id) {
                  <tr>
                    <td>{{ dataCurta(tr.data) }}</td>
                    <td>{{ tr.descricao }}</td>
                    <td>{{ nomeConta(tr.contaOrigemId) }}</td>
                    <td>{{ nomeConta(tr.contaDestinoId) }}</td>
                    <td><strong>{{ moeda(tr.valor) }}</strong></td>
                    <td><button type="button" class="btn-pequeno perigo" (click)="excluirTransferencia(tr)">Estornar</button></td>
                  </tr>
                }
              </tbody>
            </table>
          </div>

          <div class="lista-mobile">
            @for (tr of transferencias().slice(0, 25); track tr.id) {
              <div class="item-mobile">
                <div class="item-mobile-topo">
                  <div>
                    <strong>{{ nomeConta(tr.contaOrigemId) }} → {{ nomeConta(tr.contaDestinoId) }}</strong>
                    <div style="font-size:0.75rem;color:var(--texto-suave)">{{ dataCurta(tr.data) }} • {{ tr.descricao }}</div>
                  </div>
                  <strong>{{ moeda(tr.valor) }}</strong>
                </div>
                <div class="item-mobile-acoes">
                  <button type="button" class="btn-pequeno perigo" (click)="excluirTransferencia(tr)">Estornar</button>
                </div>
              </div>
            }
          </div>
        }
      </div>
    }

    @if (formContaAberto()) {
      <div class="modal-overlay" (click)="formContaAberto.set(false)">
        <div class="modal-janela" (click)="$event.stopPropagation()">
          <div class="modal-head">
            <h3>{{ contaEditando() ? 'Editar Conta' : 'Nova Conta' }}</h3>
            <button type="button" class="btn-x" (click)="formContaAberto.set(false)">×</button>
          </div>
          <form (ngSubmit)="salvarConta()">
            <div class="grupo-campo">
              <label class="rotulo-campo">Nome</label>
              <input class="campo-entrada" name="cNome" [(ngModel)]="cNome" required>
            </div>
            @if (!contaEditando()) {
              <div class="grupo-campo">
                <label class="rotulo-campo">Saldo Inicial (R$)</label>
                <input class="campo-entrada" name="cSaldo" type="number" step="0.01" [(ngModel)]="cSaldo" required>
              </div>
            }
            <label class="check-linha">
              <input type="checkbox" name="cNeg" [(ngModel)]="cNeg">
              <span>Permitir saldo negativo nesta conta</span>
            </label>
            <button type="submit" class="botao botao-primario botao-bloco">Salvar Conta</button>
          </form>
        </div>
      </div>
    }

    @if (contaParaAjustar()) {
      <div class="modal-overlay" (click)="contaParaAjustar.set(null)">
        <div class="modal-janela" (click)="$event.stopPropagation()">
          <div class="modal-head">
            <h3>Ajustar Saldo — {{ contaParaAjustar()!.nome }}</h3>
            <button type="button" class="btn-x" (click)="contaParaAjustar.set(null)">×</button>
          </div>
          <p style="font-size:0.86rem;color:var(--texto-suave);margin-bottom:12px">
            Saldo atual: <strong>{{ moeda(contaParaAjustar()!.saldo) }}</strong>. Será gerada uma transação do tipo Ajuste.
          </p>
          <form (ngSubmit)="confirmarAjuste()">
            <div class="grupo-campo">
              <label class="rotulo-campo">Novo Saldo Real (R$)</label>
              <input class="campo-entrada" name="ajNovo" type="number" step="0.01" [(ngModel)]="ajNovo" required>
            </div>
            <div class="grupo-campo">
              <label class="rotulo-campo">Motivo / Descrição</label>
              <input class="campo-entrada" name="ajDesc" [(ngModel)]="ajDesc" required minlength="3">
            </div>
            <div class="grupo-campo">
              <label class="rotulo-campo">Data</label>
              <input class="campo-entrada" name="ajData" type="date" [(ngModel)]="ajData" required>
            </div>
            <button type="submit" class="botao botao-primario botao-bloco">Aplicar Ajuste</button>
          </form>
        </div>
      </div>
    }
  `
})
export class ContasComponent implements OnInit, OnDestroy {
  private readonly api = inject(FinancasApiService);
  readonly modalLanc = inject(ModalLancamentoService);
  private sub?: Subscription;

  readonly contas = signal<ContaDto[]>([]);
  readonly transferencias = signal<TransferenciaDto[]>([]);
  readonly carregando = signal(true);
  readonly erro = signal<string | null>(null);
  readonly mensagem = signal<string | null>(null);

  readonly formContaAberto = signal(false);
  readonly contaEditando = signal<ContaDto | null>(null);
  cNome = '';
  cSaldo = 0;
  cNeg = false;

  readonly contaParaAjustar = signal<ContaDto | null>(null);
  ajNovo = 0;
  ajDesc = 'Ajuste de saldo';
  ajData = hojeParaInput();

  ngOnInit(): void {
    this.carregar();
    this.sub = this.modalLanc.dadosAlterados$.subscribe(() => this.carregar());
  }

  ngOnDestroy(): void {
    this.sub?.unsubscribe();
  }

  carregar(): void {
    this.carregando.set(true);
    forkJoin({
      contas: this.api.listarContas(),
      transferencias: this.api.listarTransferencias()
    }).subscribe({
      next: ({ contas, transferencias }) => {
        this.contas.set(contas);
        this.transferencias.set(transferencias);
        this.carregando.set(false);
      },
      error: (err) => {
        this.carregando.set(false);
        this.erro.set(err?.error?.erro ?? 'Erro ao carregar contas.');
      }
    });
  }

  abrirFormConta(c?: ContaDto): void {
    this.contaEditando.set(c ?? null);
    this.cNome = c?.nome ?? '';
    this.cSaldo = c?.saldo ?? 0;
    this.cNeg = c?.permiteSaldoNegativo ?? false;
    this.formContaAberto.set(true);
  }

  salvarConta(): void {
    const edit = this.contaEditando();
    const obs$ = edit
      ? this.api.editarConta(edit.id, { nome: this.cNome, permiteSaldoNegativo: this.cNeg })
      : this.api.criarConta({ nome: this.cNome, saldoInicial: Number(this.cSaldo), permiteSaldoNegativo: this.cNeg });

    obs$.subscribe({
      next: () => {
        this.formContaAberto.set(false);
        this.mostrarOk('Conta salva com sucesso!');
        this.carregar();
      },
      error: (err) => this.erro.set(err?.error?.erro ?? 'Erro ao salvar conta.')
    });
  }

  abrirAjuste(c: ContaDto): void {
    this.contaParaAjustar.set(c);
    this.ajNovo = c.saldo;
    this.ajDesc = 'Ajuste de saldo';
    this.ajData = hojeParaInput();
  }

  confirmarAjuste(): void {
    const c = this.contaParaAjustar();
    if (!c) return;
    this.api.ajustarSaldoConta(c.id, {
      novoSaldo: Number(this.ajNovo),
      descricao: this.ajDesc.trim(),
      data: dataInputParaUtcIso(this.ajData)
    }).subscribe({
      next: () => {
        this.contaParaAjustar.set(null);
        this.mostrarOk('Saldo ajustado com transação de ajuste!');
        this.carregar();
      },
      error: (err) => this.erro.set(err?.error?.erro ?? 'Erro ao ajustar saldo.')
    });
  }

  excluirTransferencia(tr: TransferenciaDto): void {
    if (!confirm(`Estornar transferência de ${this.moeda(tr.valor)}?`)) return;
    this.api.excluirTransferencia(tr.id).subscribe({
      next: () => {
        this.mostrarOk('Transferência estornada!');
        this.carregar();
      },
      error: (err) => this.erro.set(err?.error?.erro ?? 'Erro ao estornar transferência.')
    });
  }

  nomeConta(id: string): string {
    return this.contas().find((c) => c.id === id)?.nome ?? 'Conta';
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
