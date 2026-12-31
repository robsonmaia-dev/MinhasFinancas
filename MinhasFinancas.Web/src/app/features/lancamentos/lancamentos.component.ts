import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Subscription, forkJoin } from 'rxjs';
import { CategoriaDto, ContaDto, TransacaoDto } from '../../core/models/modelos';
import { FinancasApiService } from '../../core/services/financas-api.service';
import { ModalLancamentoService } from '../../core/services/modal-lancamento.service';
import {
  dataBrParaUtcIso,
  formatarDataCurta,
  formatarMoeda,
  isoParaDataBr,
  mascararDataBr
} from '../../core/utils/formatacao';

@Component({
  selector: 'app-lancamentos',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="topo-pagina">
      <h2>Lançamentos — {{ mes() }}/{{ ano() }}</h2>
      <div class="acoes-topo">
        <button type="button" class="btn-pequeno" (click)="mudarAno(-1)">‹ {{ ano() - 1 }}</button>
        <button type="button" class="btn-pequeno" (click)="mudarAno(1)">{{ ano() + 1 }} ›</button>
        <button type="button" class="btn-pequeno primario" (click)="modalLanc.abrir('despesa')">+ Novo</button>
      </div>
    </div>

    <div class="meses-pills">
      @for (m of meses; track m) {
        <button type="button" class="mes-pill" [class.ativo]="mes() === m" (click)="selecionarMes(m)">{{ m }}</button>
      }
    </div>

    <div class="filtros-barra">
      <input class="filtro-busca" placeholder="Buscar descrição ou categoria..." [ngModel]="busca()" (ngModelChange)="busca.set($event)">
      <select class="filtro-busca" style="flex:0 0 155px" [ngModel]="filtroTipo()" (ngModelChange)="filtroTipo.set($event)">
        <option value="todos">Todos os tipos</option>
        <option value="Despesa">Despesas</option>
        <option value="Receita">Receitas</option>
        <option value="Cartao">Só Cartão</option>
        <option value="Ajuste">Ajustes</option>
      </select>
    </div>

    @if (erro()) {
      <div class="erro-caixa">{{ erro() }}</div>
    }
    @if (mensagem()) {
      <div class="aviso-ok">{{ mensagem() }}</div>
    }

    @if (carregando()) {
      <div class="cartao estado-info">Carregando lançamentos...</div>
    } @else {
      <div class="cartao" style="margin-bottom:14px">
        <div class="faixa-secao faixa-pendente">
          <span>Pendentes</span>
          <span>{{ pendentesFiltrados().length }} item(ns) • {{ moeda(somaValores(pendentesFiltrados())) }}</span>
        </div>

        @if (pendentesFiltrados().length === 0) {
          <p style="font-size:0.85rem;color:var(--texto-suave);padding:8px 4px">Nenhum lançamento pendente neste mês.</p>
        } @else {
          <div class="tabela-wrap">
            <table class="tabela-dados">
              <thead>
                <tr>
                  <th>Descrição</th>
                  <th>Data</th>
                  <th>Categoria</th>
                  <th>Tipo / Meio</th>
                  <th>Valor</th>
                  <th>Ações</th>
                </tr>
              </thead>
              <tbody>
                @for (t of pendentesFiltrados(); track t.id) {
                  <tr>
                    <td>
                      <strong>{{ t.descricao }}</strong>
                      @if (t.numeroParcela && t.totalParcelas) {
                        <span class="tag tag-azul" style="margin-left:6px">{{ t.numeroParcela }}/{{ t.totalParcelas }}</span>
                      }
                      @if (t.dataCompraOriginal && t.numeroParcela && t.totalParcelas && t.totalParcelas > 1) {
                        <div style="font-size:0.72rem;color:var(--texto-suave)">Compra em {{ dataCurta(t.dataCompraOriginal) }}</div>
                      }
                    </td>
                    <td>{{ dataCurta(t.data) }}</td>
                    <td>{{ t.categoriaNome }}</td>
                    <td>{{ t.tipo }} • {{ t.metodoPagamento }}</td>
                    <td [class.val-pos]="t.tipo === 'Receita'" [class.val-neg]="t.tipo === 'Despesa'">{{ moeda(t.valor) }}</td>
                    <td style="white-space:nowrap">
                      @if (t.metodoPagamento !== 'CartaoCredito') {
                        <button type="button" class="btn-pequeno verde" (click)="confirmar(t)">✓ {{ t.tipo === 'Receita' ? 'Receber' : 'Pagar' }}</button>
                      }
                      <button type="button" class="btn-pequeno" (click)="abrirEdicao(t)">Editar</button>
                      <button type="button" class="btn-pequeno perigo" (click)="excluir(t)">Excluir</button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>

          <div class="lista-mobile">
            @for (t of pendentesFiltrados(); track t.id) {
              <div class="item-mobile">
                <div class="item-mobile-topo">
                  <div>
                    <strong>{{ t.descricao }}</strong>
                    <div style="font-size:0.75rem;color:var(--texto-suave)">{{ dataCurta(t.data) }} • {{ t.categoriaNome }} • {{ t.metodoPagamento }}</div>
                  </div>
                  <strong [class.val-pos]="t.tipo === 'Receita'" [class.val-neg]="t.tipo === 'Despesa'">{{ moeda(t.valor) }}</strong>
                </div>
                <div class="item-mobile-acoes">
                  @if (t.metodoPagamento !== 'CartaoCredito') {
                    <button type="button" class="btn-pequeno verde" (click)="confirmar(t)">✓ {{ t.tipo === 'Receita' ? 'Receber' : 'Pagar' }}</button>
                  }
                  <button type="button" class="btn-pequeno" (click)="abrirEdicao(t)">Editar</button>
                  <button type="button" class="btn-pequeno perigo" (click)="excluir(t)">Excluir</button>
                </div>
              </div>
            }
          </div>
        }
      </div>

      <div class="cartao">
        <div class="faixa-secao faixa-pago">
          <span>Pagos / Recebidos</span>
          <span>{{ pagosFiltrados().length }} item(ns) • {{ moeda(somaValores(pagosFiltrados())) }}</span>
        </div>

        @if (pagosFiltrados().length === 0) {
          <p style="font-size:0.85rem;color:var(--texto-suave);padding:8px 4px">Nenhum lançamento efetivado neste mês.</p>
        } @else {
          <div class="tabela-wrap">
            <table class="tabela-dados">
              <thead>
                <tr>
                  <th>Descrição</th>
                  <th>Data</th>
                  <th>Categoria</th>
                  <th>Tipo / Meio</th>
                  <th>Valor</th>
                  <th>Ações</th>
                </tr>
              </thead>
              <tbody>
                @for (t of pagosFiltrados(); track t.id) {
                  <tr>
                    <td>
                      <strong>{{ t.descricao }}</strong>
                      @if (t.numeroParcela && t.totalParcelas) {
                        <span class="tag tag-azul" style="margin-left:6px">{{ t.numeroParcela }}/{{ t.totalParcelas }}</span>
                      }
                    </td>
                    <td>{{ dataCurta(t.data) }}</td>
                    <td>{{ t.categoriaNome }}</td>
                    <td>{{ t.tipo }} • {{ t.metodoPagamento }}</td>
                    <td [class.val-pos]="t.tipo === 'Receita'" [class.val-neg]="t.tipo === 'Despesa'">{{ moeda(t.valor) }}</td>
                    <td style="white-space:nowrap">
                      @if (t.metodoPagamento !== 'CartaoCredito' && (t.tipo === 'Despesa' || t.tipo === 'Receita')) {
                        <button type="button" class="btn-pequeno ambar" (click)="estornar(t)">↩ Estornar</button>
                      }
                      @if (t.tipo !== 'Ajuste') {
                        <button type="button" class="btn-pequeno" (click)="abrirEdicao(t)">Editar</button>
                      }
                      <button type="button" class="btn-pequeno perigo" (click)="excluir(t)">Excluir</button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>

          <div class="lista-mobile">
            @for (t of pagosFiltrados(); track t.id) {
              <div class="item-mobile">
                <div class="item-mobile-topo">
                  <div>
                    <strong>{{ t.descricao }}</strong>
                    <div style="font-size:0.75rem;color:var(--texto-suave)">{{ dataCurta(t.data) }} • {{ t.categoriaNome }} • {{ t.metodoPagamento }}</div>
                  </div>
                  <strong [class.val-pos]="t.tipo === 'Receita'" [class.val-neg]="t.tipo === 'Despesa'">{{ moeda(t.valor) }}</strong>
                </div>
                <div class="item-mobile-acoes">
                  @if (t.metodoPagamento !== 'CartaoCredito' && (t.tipo === 'Despesa' || t.tipo === 'Receita')) {
                    <button type="button" class="btn-pequeno ambar" (click)="estornar(t)">↩ Estornar</button>
                  }
                  @if (t.tipo !== 'Ajuste') {
                    <button type="button" class="btn-pequeno" (click)="abrirEdicao(t)">Editar</button>
                  }
                  <button type="button" class="btn-pequeno perigo" (click)="excluir(t)">Excluir</button>
                </div>
              </div>
            }
          </div>
        }
      </div>
    }

    @if (editando()) {
      <div class="modal-overlay" (click)="editando.set(null)">
        <div class="modal-janela" (click)="$event.stopPropagation()">
          <div class="modal-head">
            <h3>Editar Lançamento</h3>
            <button type="button" class="btn-x" (click)="editando.set(null)">×</button>
          </div>
          <form (ngSubmit)="salvarEdicao()">
            <div class="grupo-campo">
              <label class="rotulo-campo">Descrição</label>
              <input class="campo-entrada" name="editDesc" [(ngModel)]="editDesc" required minlength="3">
            </div>
            <div class="grade-form-2">
              <div class="grupo-campo">
                <label class="rotulo-campo">Valor (R$)</label>
                <input class="campo-entrada" name="editValor" type="number" step="0.01" min="0.01" [(ngModel)]="editValor" required>
              </div>
              <div class="grupo-campo">
                <label class="rotulo-campo">Data (DD/MM/AAAA)</label>
                <input class="campo-entrada" name="editDataBr" type="text" inputmode="numeric" maxlength="10"
                  [ngModel]="editDataBr" (ngModelChange)="editDataBr = mascarar($event)" required>
              </div>
            </div>
            @if (editando()!.metodoPagamento !== 'CartaoCredito') {
              <div class="grupo-campo">
                <label class="rotulo-campo">Conta</label>
                <select class="campo-entrada" name="editContaId" [(ngModel)]="editContaId">
                  @for (c of contas(); track c.id) {
                    <option [value]="c.id">{{ c.nome }}</option>
                  }
                </select>
              </div>
            }
            <div class="grupo-campo">
              <label class="rotulo-campo">Categoria</label>
              <select class="campo-entrada" name="editCatId" [(ngModel)]="editCatId">
                <option value="">Sem categoria</option>
                @for (cat of categorias(); track cat.id) {
                  <option [value]="cat.id">{{ cat.nome }}</option>
                }
              </select>
            </div>

            @if (editando()!.grupoParcelamentoId || editando()!.despesaRecorrenteId) {
              <div class="cartao" style="background:var(--azul-suave);border-color:#C3D8EE;margin-bottom:14px;padding:12px">
                <div style="font-size:0.78rem;font-weight:800;color:var(--azul-escuro);margin-bottom:8px">
                  Este lançamento faz parte de um contrato/parcelamento. Onde aplicar?
                </div>
                <label class="check-linha" style="margin-bottom:6px;font-size:0.84rem">
                  <input type="radio" name="alcanceEdit" value="somente" [(ngModel)]="alcanceEdicao" style="width:16px;height:16px">
                  <span>Alterar apenas este mês</span>
                </label>
                <label class="check-linha" style="margin-bottom:6px;font-size:0.84rem">
                  <input type="radio" name="alcanceEdit" value="meses" [(ngModel)]="alcanceEdicao" style="width:16px;height:16px">
                  <span>Alterar pelos próximos</span>
                  @if (alcanceEdicao === 'meses') {
                    <input type="number" name="qtdMeses" min="1" max="360" [(ngModel)]="qtdMesesFrente"
                      style="width:68px;height:30px;padding:0 6px;border:1px solid var(--borda);border-radius:6px">
                    <span>meses</span>
                  }
                </label>
                <label class="check-linha" style="margin-bottom:0;font-size:0.84rem">
                  <input type="radio" name="alcanceEdit" value="todos" [(ngModel)]="alcanceEdicao" style="width:16px;height:16px">
                  <span>Alterar este e todos os meses futuros</span>
                </label>
              </div>
            }

            <button type="submit" class="botao botao-primario botao-bloco">Salvar Alterações</button>
          </form>
        </div>
      </div>
    }
  `
})
export class LancamentosComponent implements OnInit, OnDestroy {
  private readonly api = inject(FinancasApiService);
  readonly modalLanc = inject(ModalLancamentoService);
  private sub?: Subscription;

  readonly meses = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12];
  readonly ano = signal(new Date().getFullYear());
  readonly mes = signal(new Date().getMonth() + 1);
  readonly busca = signal('');
  readonly filtroTipo = signal('todos');
  readonly carregando = signal(true);
  readonly erro = signal<string | null>(null);
  readonly mensagem = signal<string | null>(null);

  readonly pendentes = signal<TransacaoDto[]>([]);
  readonly pagos = signal<TransacaoDto[]>([]);
  readonly contas = signal<ContaDto[]>([]);
  readonly categorias = signal<CategoriaDto[]>([]);
  readonly editando = signal<TransacaoDto | null>(null);

  readonly pendentesFiltrados = computed(() => this.filtrar(this.pendentes()));
  readonly pagosFiltrados = computed(() => this.filtrar(this.pagos()));

  editDesc = '';
  editValor = 0;
  editDataBr = '';
  editContaId = '';
  editCatId = '';
  alcanceEdicao: 'somente' | 'meses' | 'todos' = 'somente';
  qtdMesesFrente = 12;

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

  selecionarMes(m: number): void {
    this.mes.set(m);
    this.carregar();
  }

  mudarAno(delta: number): void {
    this.ano.set(this.ano() + delta);
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    this.erro.set(null);
    forkJoin({
      lista: this.api.listarTransacoesMes(this.ano(), this.mes()),
      contas: this.api.listarContas(),
      categorias: this.api.listarCategorias()
    }).subscribe({
      next: ({ lista, contas, categorias }) => {
        this.pendentes.set(lista.pendente);
        this.pagos.set(lista.jaPago);
        this.contas.set(contas);
        this.categorias.set(categorias);
        this.carregando.set(false);
      },
      error: (err: { error?: { erro?: string } }) => {
        this.carregando.set(false);
        this.erro.set(err?.error?.erro ?? 'Erro ao carregar lançamentos.');
      }
    });
  }

  confirmar(t: TransacaoDto): void {
    this.erro.set(null);
    this.api.confirmarTransacao(t.id).subscribe({
      next: () => {
        this.mostrarOk(`${t.descricao} efetivado com sucesso!`);
        this.carregar();
      },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao efetivar transação.')
    });
  }

  estornar(t: TransacaoDto): void {
    if (!confirm(`Estornar efetivação de "${t.descricao}"?`)) return;
    this.erro.set(null);
    this.api.estornarTransacao(t.id).subscribe({
      next: () => {
        this.mostrarOk('Efetivação estornada.');
        this.carregar();
      },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao estornar transação.')
    });
  }

  excluir(t: TransacaoDto): void {
    let excluirGrupo = false;
    if (t.metodoPagamento === 'CartaoCredito' && t.totalParcelas && t.totalParcelas > 1) {
      const resp = prompt(
        `Esta compra tem ${t.totalParcelas} parcelas.
Digite 1 para excluir SOMENTE esta parcela.
Digite 2 para excluir TODAS as parcelas em aberto do grupo.`,
        '1'
      );
      if (resp === null) return;
      excluirGrupo = resp.trim() === '2';
    } else if (!confirm(`Excluir "${t.descricao}" (${this.moeda(t.valor)})?`)) {
      return;
    }

    this.erro.set(null);
    this.api.excluirTransacao(t.id, excluirGrupo).subscribe({
      next: (res) => {
        const extra = res.quantidadePreservadaPorFaturaPaga > 0
          ? ` (${res.quantidadePreservadaPorFaturaPaga} preservada(s) por fatura já paga.)`
          : '';
        this.mostrarOk(`${res.quantidadeExcluida} lançamento(s) excluído(s).${extra}`);
        this.carregar();
      },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao excluir lançamento.')
    });
  }

  abrirEdicao(t: TransacaoDto): void {
    this.editando.set(t);
    this.editDesc = t.descricao;
    this.editValor = t.valor;
    this.editDataBr = isoParaDataBr(t.data);
    this.editContaId = t.contaId ?? '';
    const cat = this.categorias().find((c) => c.nome === t.categoriaNome);
    this.editCatId = cat?.id ?? '';
    this.alcanceEdicao = 'somente';
    this.qtdMesesFrente = 12;
  }

  salvarEdicao(): void {
    const t = this.editando();
    if (!t) return;
    const dataUtc = dataBrParaUtcIso(this.editDataBr);
    if (!dataUtc) {
      this.erro.set('Data inválida. Use o formato DD/MM/AAAA.');
      return;
    }

    const aplicarFuturos = this.alcanceEdicao !== 'somente';
    const mesesFrente = this.alcanceEdicao === 'meses' ? Number(this.qtdMesesFrente) : null;

    this.api.editarTransacao(t.id, {
      descricao: this.editDesc.trim(),
      valor: Number(this.editValor),
      data: dataUtc,
      contaId: t.metodoPagamento === 'CartaoCredito' ? null : (this.editContaId || null),
      categoriaId: this.editCatId || null,
      aplicarAosFuturos: aplicarFuturos,
      quantidadeMesesFrente: mesesFrente
    }).subscribe({
      next: (res) => {
        this.editando.set(null);
        this.mostrarOk(`${res.quantidadeAtualizada} lançamento(s) atualizado(s)!`);
        this.carregar();
      },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao editar lançamento.')
    });
  }

  somaValores(lista: TransacaoDto[]): number {
    return lista.reduce((acc, t) => acc + t.valor, 0);
  }

  moeda(v: number): string {
    return formatarMoeda(v);
  }

  dataCurta(iso: string): string {
    return formatarDataCurta(iso);
  }

  private filtrar(lista: TransacaoDto[]): TransacaoDto[] {
    const termo = this.busca().trim().toLowerCase();
    const tipo = this.filtroTipo();
    return lista.filter((t) => {
      if (tipo === 'Cartao' && t.metodoPagamento !== 'CartaoCredito') return false;
      if (tipo !== 'todos' && tipo !== 'Cartao' && t.tipo !== tipo) return false;
      if (termo && !`${t.descricao} ${t.categoriaNome}`.toLowerCase().includes(termo)) return false;
      return true;
    });
  }

  private mostrarOk(msg: string): void {
    this.mensagem.set(msg);
    setTimeout(() => this.mensagem.set(null), 3500);
  }
}
