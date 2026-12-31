import { CommonModule } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Observable, forkJoin } from 'rxjs';
import { CartaoDto, CategoriaDto, ContaDto, DespesaRecorrenteDto } from '../../core/models/modelos';
import { FinancasApiService } from '../../core/services/financas-api.service';
import { formatarMoeda } from '../../core/utils/formatacao';

@Component({
  selector: 'app-recorrentes',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="topo-pagina">
      <h2>Recorrentes (Despesas e Receitas)</h2>
      <div class="acoes-topo">
        <button type="button" class="btn-pequeno verde" (click)="gerarAberto.set(true)">Gerar Mês</button>
        <button type="button" class="btn-pequeno primario" (click)="abrirForm()">+ Nova {{ abaAtiva() === 'Despesa' ? 'Despesa' : 'Receita' }}</button>
      </div>
    </div>

    <div style="display:flex;gap:8px;margin-bottom:12px">
      <button type="button" class="btn-pequeno" [class.primario]="abaAtiva() === 'Despesa'" (click)="abaAtiva.set('Despesa')">Despesas</button>
      <button type="button" class="btn-pequeno" [class.primario]="abaAtiva() === 'Receita'" (click)="abaAtiva.set('Receita')">Receitas (Salário, etc.)</button>
    </div>

    @if (erro()) {
      <div class="erro-caixa">{{ erro() }}</div>
    }
    @if (mensagem()) {
      <div class="aviso-ok">{{ mensagem() }}</div>
    }

    @if (carregando()) {
      <div class="cartao estado-info">Carregando despesas recorrentes...</div>
    } @else if (recorrentes().length === 0) {
      <div class="cartao estado-info">Nenhuma despesa recorrente cadastrada ainda.</div>
    } @else {
      <div class="cartao">
        <div class="tabela-wrap">
          <table class="tabela-dados">
            <thead>
              <tr><th>Descrição</th><th>Dia</th><th>Valor Estimado</th><th>Meio</th><th>Parcelas</th><th>Status</th><th>Ações</th></tr>
            </thead>
            <tbody>
              @for (r of recorrentesFiltradas(); track r.id) {
                <tr>
                  <td><strong>{{ r.descricao }}</strong></td>
                  <td>Dia {{ r.diaVencimento }}</td>
                  <td>{{ moeda(r.valorEstimado) }}</td>
                  <td>{{ r.metodo }}</td>
                  <td>{{ r.totalParcelas ? r.totalParcelas + 'x (início ' + r.mesInicio + '/' + r.anoInicio + ')' : 'Contínua' }}</td>
                  <td><span class="tag" [class.tag-verde]="r.ativa" [class.tag-salmao]="!r.ativa">{{ r.ativa ? 'Ativa' : 'Inativa' }}</span></td>
                  <td style="white-space:nowrap">
                    <button type="button" class="btn-pequeno" (click)="abrirForm(r)">Editar</button>
                    @if (r.ativa) {
                      <button type="button" class="btn-pequeno perigo" (click)="desativar(r)">Desativar</button>
                    } @else {
                      <button type="button" class="btn-pequeno verde" (click)="reativar(r)">Reativar</button>
                    }
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>

        <div class="lista-mobile">
          @for (r of recorrentesFiltradas(); track r.id) {
            <div class="item-mobile">
              <div class="item-mobile-topo">
                <div>
                  <strong>{{ r.descricao }}</strong>
                  <div style="font-size:0.75rem;color:var(--texto-suave)">Dia {{ r.diaVencimento }} • {{ r.metodo }} • {{ r.totalParcelas ? r.totalParcelas + 'x' : 'Contínua' }}</div>
                </div>
                <div style="text-align:right">
                  <strong>{{ moeda(r.valorEstimado) }}</strong><br>
                  <span class="tag" [class.tag-verde]="r.ativa" [class.tag-salmao]="!r.ativa">{{ r.ativa ? 'Ativa' : 'Inativa' }}</span>
                </div>
              </div>
              <div class="item-mobile-acoes">
                <button type="button" class="btn-pequeno" (click)="abrirForm(r)">Editar</button>
                @if (r.ativa) {
                  <button type="button" class="btn-pequeno perigo" (click)="desativar(r)">Desativar</button>
                } @else {
                  <button type="button" class="btn-pequeno verde" (click)="reativar(r)">Reativar</button>
                }
              </div>
            </div>
          }
        </div>
      </div>
    }

    @if (formAberto()) {
      <div class="modal-overlay" (click)="formAberto.set(false)">
        <div class="modal-janela" (click)="$event.stopPropagation()">
          <div class="modal-head">
            <h3>{{ editando() ? 'Editar Recorrente' : 'Nova Recorrente' }}</h3>
            <button type="button" class="btn-x" (click)="formAberto.set(false)">×</button>
          </div>
          <form (ngSubmit)="salvar()">
            <div class="grupo-campo">
              <label class="rotulo-campo">Descrição</label>
              <input class="campo-entrada" name="rDesc" [(ngModel)]="rDesc" required minlength="3">
            </div>
            <div class="grade-form-2">
              <div class="grupo-campo">
                <label class="rotulo-campo">Valor Estimado (R$)</label>
                <input class="campo-entrada" name="rValor" type="number" step="0.01" min="0.01" [(ngModel)]="rValor" required>
              </div>
              <div class="grupo-campo">
                <label class="rotulo-campo">Dia Vencimento</label>
                <input class="campo-entrada" name="rDia" type="number" min="1" max="31" [(ngModel)]="rDia" required>
              </div>
            </div>
            <div class="grade-form-2">
              <div class="grupo-campo">
                <label class="rotulo-campo">Tipo</label>
                <select class="campo-entrada" name="rTipo" [(ngModel)]="rTipo" (ngModelChange)="aoMudarTipo()">
                  <option [ngValue]="1">Despesa</option>
                  <option [ngValue]="0">Receita</option>
                </select>
              </div>
              <div class="grupo-campo">
                <label class="rotulo-campo">Meio</label>
                <select class="campo-entrada" name="rMetodo" [(ngModel)]="rMetodo">
                  <option [ngValue]="1">Débito / Pix / Conta</option>
                  <option [ngValue]="0">Dinheiro</option>
                  @if (rTipo === 1) {
                    <option [ngValue]="2">Cartão de Crédito</option>
                  }
                </select>
              </div>
            </div>
            <div class="grupo-campo">
              <label class="rotulo-campo">Categoria {{ rTipo === 0 ? '(opcional)' : '' }}</label>
              <select class="campo-entrada" name="rCatId" [(ngModel)]="rCatId" [required]="rTipo === 1">
                @if (rTipo === 0) {
                  <option value="">Sem categoria</option>
                }
                @for (cat of categorias(); track cat.id) {
                  <option [value]="cat.id">{{ cat.nome }}</option>
                }
              </select>
            </div>
            @if (rMetodo === 2) {
              <div class="grupo-campo">
                <label class="rotulo-campo">Cartão Padrão</label>
                <select class="campo-entrada" name="rCartaoId" [(ngModel)]="rCartaoId" required>
                  @for (c of cartoes(); track c.id) {
                    <option [value]="c.id">{{ c.nome }}</option>
                  }
                </select>
              </div>
            } @else {
              <div class="grupo-campo">
                <label class="rotulo-campo">Conta Padrão</label>
                <select class="campo-entrada" name="rContaId" [(ngModel)]="rContaId" required>
                  @for (c of contas(); track c.id) {
                    <option [value]="c.id">{{ c.nome }}</option>
                  }
                </select>
              </div>
            }
            @if (!editando()) {
              <div class="grade-form-2">
                <div class="grupo-campo">
                  <label class="rotulo-campo">Total Parcelas (vazio = contínua)</label>
                  <input class="campo-entrada" name="rParcelas" type="number" min="1" [(ngModel)]="rParcelas">
                </div>
                <div class="grupo-campo">
                  <label class="rotulo-campo">Mês / Ano Início</label>
                  <div style="display:flex;gap:6px">
                    <input class="campo-entrada" name="rMesIni" type="number" min="1" max="12" [(ngModel)]="rMesIni" placeholder="Mês">
                    <input class="campo-entrada" name="rAnoIni" type="number" min="2020" max="2100" [(ngModel)]="rAnoIni" placeholder="Ano">
                  </div>
                </div>
              </div>
            }
            <button type="submit" class="botao botao-primario botao-bloco">Salvar Recorrente</button>
          </form>
        </div>
      </div>
    }

    @if (gerarAberto()) {
      <div class="modal-overlay" (click)="gerarAberto.set(false)">
        <div class="modal-janela" (click)="$event.stopPropagation()">
          <div class="modal-head">
            <h3>Gerar Despesas do Mês</h3>
            <button type="button" class="btn-x" (click)="gerarAberto.set(false)">×</button>
          </div>
          <p style="font-size:0.86rem;color:var(--texto-suave);margin-bottom:12px">
            Cria automaticamente as pendências e assinaturas no cartão para o mês selecionado (sem duplicar).
          </p>
          <form (ngSubmit)="executarGeracao()">
            <div class="grade-form-2">
              <div class="grupo-campo">
                <label class="rotulo-campo">Mês</label>
                <input class="campo-entrada" name="gMes" type="number" min="1" max="12" [(ngModel)]="gMes" required>
              </div>
              <div class="grupo-campo">
                <label class="rotulo-campo">Ano</label>
                <input class="campo-entrada" name="gAno" type="number" min="2020" max="2100" [(ngModel)]="gAno" required>
              </div>
            </div>
            <button type="submit" class="botao botao-primario botao-bloco" style="background:var(--verde)">Gerar Agora</button>
          </form>
        </div>
      </div>
    }
  `
})
export class RecorrentesComponent implements OnInit {
  private readonly api = inject(FinancasApiService);

  readonly abaAtiva = signal<'Despesa' | 'Receita'>('Despesa');
  readonly recorrentes = signal<DespesaRecorrenteDto[]>([]);
  readonly recorrentesFiltradas = computed(() => this.recorrentes().filter((r) => (r.tipo || 'Despesa') === this.abaAtiva()));
  readonly contas = signal<ContaDto[]>([]);
  readonly categorias = signal<CategoriaDto[]>([]);
  readonly cartoes = signal<CartaoDto[]>([]);
  readonly carregando = signal(true);
  readonly erro = signal<string | null>(null);
  readonly mensagem = signal<string | null>(null);

  readonly formAberto = signal(false);
  readonly editando = signal<DespesaRecorrenteDto | null>(null);
  readonly gerarAberto = signal(false);

  rDesc = '';
  rValor = 0;
  rDia = 10;
  rTipo = 1;
  rMetodo = 1;
  rCatId = '';
  rContaId = '';
  rCartaoId = '';
  rParcelas: number | null = null;
  rMesIni: number | null = new Date().getMonth() + 1;
  rAnoIni: number | null = new Date().getFullYear();

  gMes = new Date().getMonth() + 1;
  gAno = new Date().getFullYear();

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    forkJoin({
      recorrentes: this.api.listarRecorrentes(),
      contas: this.api.listarContas(),
      categorias: this.api.listarCategorias(),
      cartoes: this.api.listarCartoes()
    }).subscribe({
      next: ({ recorrentes, contas, categorias, cartoes }) => {
        this.recorrentes.set(recorrentes);
        this.contas.set(contas);
        this.categorias.set(categorias.filter((c) => c.ativa));
        this.cartoes.set(cartoes);
        this.carregando.set(false);
      },
      error: (err: { error?: { erro?: string } }) => {
        this.carregando.set(false);
        this.erro.set(err?.error?.erro ?? 'Erro ao carregar recorrentes.');
      }
    });
  }

  aoMudarTipo(): void {
    if (this.rTipo === 0 && this.rMetodo === 2) {
      this.rMetodo = 1;
    }
    if (this.rTipo === 0) {
      this.rCatId = '';
    } else if (!this.rCatId) {
      this.rCatId = this.categorias()[0]?.id ?? '';
    }
  }

  abrirForm(r?: DespesaRecorrenteDto): void {
    this.editando.set(r ?? null);
    this.rTipo = r ? (r.tipo === 'Receita' ? 0 : 1) : (this.abaAtiva() === 'Receita' ? 0 : 1);
    this.rDesc = r?.descricao ?? '';
    this.rValor = r?.valorEstimado ?? 0;
    this.rDia = r?.diaVencimento ?? 10;
    this.rMetodo = r?.metodo === 'CartaoCredito' ? 2 : r?.metodo === 'Dinheiro' ? 0 : 1;
    this.rCatId = r?.categoriaId ?? (this.rTipo === 1 ? (this.categorias()[0]?.id ?? '') : '');
    this.rContaId = r?.contaPadraoId ?? this.contas()[0]?.id ?? '';
    this.rCartaoId = r?.cartaoPadraoId ?? this.cartoes()[0]?.id ?? '';
    this.rParcelas = r?.totalParcelas ?? null;
    this.rMesIni = r?.mesInicio ?? new Date().getMonth() + 1;
    this.rAnoIni = r?.anoInicio ?? new Date().getFullYear();
    this.formAberto.set(true);
  }

  salvar(): void {
    const edit = this.editando();
    const obs$: Observable<unknown> = edit
      ? this.api.editarRecorrente(edit.id, {
          descricao: this.rDesc.trim(),
          valorEstimado: Number(this.rValor),
          diaVencimento: Number(this.rDia),
          categoriaId: this.rCatId || null,
          contaPadraoId: this.rMetodo === 2 ? null : this.rContaId,
          metodo: this.rMetodo,
          cartaoPadraoId: this.rMetodo === 2 ? this.rCartaoId : null,
          tipo: this.rTipo
        })
      : this.api.criarRecorrente({
          descricao: this.rDesc.trim(),
          valorEstimado: Number(this.rValor),
          diaVencimento: Number(this.rDia),
          categoriaId: this.rCatId || null,
          contaPadraoId: this.rMetodo === 2 ? null : this.rContaId,
          metodo: this.rMetodo,
          cartaoPadraoId: this.rMetodo === 2 ? this.rCartaoId : null,
          totalParcelas: this.rParcelas ? Number(this.rParcelas) : null,
          anoInicio: this.rParcelas ? Number(this.rAnoIni) : null,
          mesInicio: this.rParcelas ? Number(this.rMesIni) : null,
          tipo: this.rTipo
        });

    obs$.subscribe({
      next: () => {
        this.formAberto.set(false);
        this.mostrarOk('Despesa recorrente salva!');
        this.carregar();
      },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao salvar recorrente.')
    });
  }

  desativar(r: DespesaRecorrenteDto): void {
    this.api.desativarRecorrente(r.id).subscribe({
      next: () => {
        this.mostrarOk('Recorrente desativada.');
        this.carregar();
      },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao desativar.')
    });
  }

  reativar(r: DespesaRecorrenteDto): void {
    this.api.reativarRecorrente(r.id).subscribe({
      next: () => {
        this.mostrarOk('Recorrente reativada.');
        this.carregar();
      },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao reativar.')
    });
  }

  executarGeracao(): void {
    this.api.gerarDespesasMes(Number(this.gMes), Number(this.gAno)).subscribe({
      next: (res) => {
        this.gerarAberto.set(false);
        this.mostrarOk(`${res.quantidadeDespesasGeradas} despesa(s) e ${res.quantidadeReceitasGeradas} receita(s) gerada(s). Ignoradas: ${res.quantidadeIgnoradaPorDuplicidade}.`);
      },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao gerar mês.')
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
