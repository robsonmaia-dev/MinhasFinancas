import { CommonModule } from '@angular/common';
import { Component, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Observable, forkJoin } from 'rxjs';
import { CartaoDto, CategoriaDto, ContaDto, TipoLancamentoModal } from '../../core/models/modelos';
import { FinancasApiService } from '../../core/services/financas-api.service';
import { ModalLancamentoService } from '../../core/services/modal-lancamento.service';
import { dataBrParaUtcIso, formatarMoeda, hojeDataBr, mascararDataBr } from '../../core/utils/formatacao';

@Component({
  selector: 'app-modal-lancamento',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    @if (modal.aberto()) {
      <div class="modal-overlay" (click)="modal.fechar()">
        <div class="modal-janela" (click)="$event.stopPropagation()">
          <div class="modal-head">
            <h3>Novo Lançamento</h3>
            <button type="button" class="btn-x" (click)="modal.fechar()">×</button>
          </div>

          <div class="tabs-tipo-lanc">
            <button type="button" class="tab-tipo-lanc" [class.ativa]="tipo() === 'despesa'" (click)="trocarTipo('despesa')">Despesa</button>
            <button type="button" class="tab-tipo-lanc" [class.ativa]="tipo() === 'cartao'" (click)="trocarTipo('cartao')">Cartão</button>
            <button type="button" class="tab-tipo-lanc" [class.ativa]="tipo() === 'receita'" (click)="trocarTipo('receita')">Receita</button>
            <button type="button" class="tab-tipo-lanc" [class.ativa]="tipo() === 'transferencia'" (click)="trocarTipo('transferencia')">Transf.</button>
          </div>

          @if (erro()) {
            <div class="erro-caixa">{{ erro() }}</div>
          }

          <form (ngSubmit)="salvar()">
            <div class="grupo-campo">
              <label class="rotulo-campo">Descrição</label>
              <input class="campo-entrada" name="descricao" [(ngModel)]="descricao"
                list="sugestoes-desc" placeholder="Ex.: Padaria, Mercado, Luz..." required minlength="3">
              <datalist id="sugestoes-desc">
                <option value="Mercado"></option>
                <option value="Pão"></option>
                <option value="Combustível"></option>
                <option value="Farmácia"></option>
                <option value="Salário"></option>
                <option value="Luz"></option>
                <option value="Condomínio"></option>
                <option value="Transferência entre contas"></option>
              </datalist>
            </div>

            <div class="grade-form-2">
              <div class="grupo-campo">
                <label class="rotulo-campo">Valor (R$)</label>
                <input class="campo-entrada" name="valor" type="number" step="0.01" min="0.01"
                  [(ngModel)]="valor" placeholder="0,00" required>
              </div>
              <div class="grupo-campo">
                <label class="rotulo-campo">Data (DD/MM/AAAA)</label>
                <input class="campo-entrada" name="dataBr" type="text" inputmode="numeric" maxlength="10"
                  [ngModel]="dataBr" (ngModelChange)="aoDigitarData($event)" placeholder="DD/MM/AAAA" required>
              </div>
            </div>

            @if (tipo() === 'cartao') {
              <div class="grade-form-2">
                <div class="grupo-campo">
                  <label class="rotulo-campo">Cartão</label>
                  <select class="campo-entrada" name="cartaoId" [(ngModel)]="cartaoId" required>
                    @for (c of cartoes(); track c.id) {
                      <option [value]="c.id">{{ c.nome }} (Disp. {{ moeda(c.limiteDisponivel) }})</option>
                    }
                  </select>
                </div>
                <div class="grupo-campo">
                  <label class="rotulo-campo">Parcelas</label>
                  <select class="campo-entrada" name="parcelas" [(ngModel)]="parcelas">
                    @for (p of opcoesParcelas; track p) {
                      <option [ngValue]="p">{{ p }}x {{ p === 1 ? '(à vista)' : '' }}</option>
                    }
                  </select>
                </div>
              </div>

              @if (parcelas > 1 && valor && valor > 0) {
                <div class="hint-parcelas">
                  {{ parcelas }}x de {{ moeda(valor / parcelas) }} distribuídas nas próximas faturas.
                </div>
              }
            } @else if (tipo() === 'transferencia') {
              <div class="grade-form-2">
                <div class="grupo-campo">
                  <label class="rotulo-campo">Conta Origem</label>
                  <select class="campo-entrada" name="contaId" [(ngModel)]="contaId" required>
                    @for (c of contas(); track c.id) {
                      <option [value]="c.id">{{ c.nome }} ({{ moeda(c.saldo) }})</option>
                    }
                  </select>
                </div>
                <div class="grupo-campo">
                  <label class="rotulo-campo">Conta Destino</label>
                  <select class="campo-entrada" name="contaDestinoId" [(ngModel)]="contaDestinoId" required>
                    @for (c of contas(); track c.id) {
                      <option [value]="c.id">{{ c.nome }}</option>
                    }
                  </select>
                </div>
              </div>
            } @else {
              <div class="grade-form-2">
                <div class="grupo-campo">
                  <label class="rotulo-campo">Conta</label>
                  <select class="campo-entrada" name="contaId" [(ngModel)]="contaId" required>
                    @for (c of contas(); track c.id) {
                      <option [value]="c.id">{{ c.nome }} ({{ moeda(c.saldo) }})</option>
                    }
                  </select>
                </div>
                @if (tipo() === 'despesa') {
                  <div class="grupo-campo">
                    <label class="rotulo-campo">Meio</label>
                    <select class="campo-entrada" name="metodo" [(ngModel)]="metodo">
                      <option [ngValue]="1">Débito / Pix</option>
                      <option [ngValue]="0">Dinheiro</option>
                    </select>
                  </div>
                }
              </div>
            }

            @if (tipo() !== 'transferencia') {
              <div class="grupo-campo">
                <label class="rotulo-campo">Categoria</label>
                <select class="campo-entrada" name="categoriaId" [(ngModel)]="categoriaId" [required]="tipo() !== 'receita'">
                  @if (tipo() === 'receita') {
                    <option value="">Sem categoria</option>
                  }
                  @for (cat of categorias(); track cat.id) {
                    <option [value]="cat.id">{{ cat.nome }}</option>
                  }
                </select>
              </div>
            }

            @if (tipo() === 'despesa' || tipo() === 'receita') {
              <label class="check-linha">
                <input type="checkbox" name="estaPago" [(ngModel)]="estaPago">
                <span>{{ tipo() === 'despesa' ? 'Já foi pago (debitar agora da conta)' : 'Já foi recebido (creditar agora na conta)' }}</span>
              </label>
            }

            <button type="submit" class="botao botao-primario botao-bloco" [disabled]="salvando()">
              {{ salvando() ? 'Salvando...' : 'Salvar Lançamento' }}
            </button>
          </form>
        </div>
      </div>
    }
  `
})
export class ModalLancamentoComponent {
  readonly modal = inject(ModalLancamentoService);
  private readonly api = inject(FinancasApiService);

  readonly tipo = signal<TipoLancamentoModal>('despesa');
  readonly contas = signal<ContaDto[]>([]);
  readonly categorias = signal<CategoriaDto[]>([]);
  readonly cartoes = signal<CartaoDto[]>([]);
  readonly salvando = signal(false);
  readonly erro = signal<string | null>(null);

  readonly opcoesParcelas = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 12, 15, 18, 24];

  descricao = '';
  valor: number | null = null;
  dataBr = hojeDataBr();
  contaId = '';
  contaDestinoId = '';
  categoriaId = '';
  cartaoId = '';
  metodo = 1;
  parcelas = 1;
  estaPago = true;

  constructor() {
    effect(() => {
      if (this.modal.aberto()) {
        this.erro.set(null);
        this.tipo.set(this.modal.tipoInicial());
        this.dataBr = hojeDataBr();
        this.descricao = '';
        this.valor = null;
        this.parcelas = 1;
        this.estaPago = true;
        this.carregarListas();
      }
    });
  }

  aoDigitarData(valor: string): void {
    this.dataBr = mascararDataBr(valor);
  }

  trocarTipo(novo: TipoLancamentoModal): void {
    this.tipo.set(novo);
    this.erro.set(null);
    if (novo === 'receita') {
      this.categoriaId = '';
    } else if (this.categorias().length > 0 && !this.categoriaId) {
      this.categoriaId = this.categorias()[0].id;
    }
  }

  moeda(valor: number): string {
    return formatarMoeda(valor);
  }

  private carregarListas(): void {
    forkJoin({
      contas: this.api.listarContas(),
      categorias: this.api.listarCategorias(),
      cartoes: this.api.listarCartoes()
    }).subscribe({
      next: ({ contas, categorias, cartoes }) => {
        this.contas.set(contas);
        this.categorias.set(categorias);
        this.cartoes.set(cartoes);

        if (contas.length > 0 && !this.contaId) this.contaId = contas[0].id;
        if (contas.length > 1 && !this.contaDestinoId) this.contaDestinoId = contas[1].id;
        else if (contas.length === 1) this.contaDestinoId = contas[0].id;

        if (categorias.length > 0 && this.tipo() !== 'receita') {
          this.categoriaId = categorias[0].id;
        }

        const pre = this.modal.cartaoPreSelecionadoId();
        if (pre) {
          this.cartaoId = pre;
        } else if (cartoes.length > 0 && !this.cartaoId) {
          this.cartaoId = cartoes[0].id;
        }
      },
      error: () => this.erro.set('Erro ao carregar contas, categorias ou cartões.')
    });
  }

  salvar(): void {
    if (!this.descricao || this.descricao.trim().length < 3) {
      this.erro.set('A descrição deve ter pelo menos 3 caracteres.');
      return;
    }
    if (!this.valor || this.valor <= 0) {
      this.erro.set('Informe um valor maior que zero.');
      return;
    }
    const dataUtc = dataBrParaUtcIso(this.dataBr);
    if (!dataUtc) {
      this.erro.set('Informe uma data válida no formato DD/MM/AAAA.');
      return;
    }

    this.erro.set(null);
    this.salvando.set(true);
    const obs$: Observable<unknown> = this.montarRequisicao(dataUtc);

    obs$.subscribe({
      next: () => {
        this.salvando.set(false);
        this.modal.fechar();
        this.modal.notificarAtualizacao();
      },
      error: (err: { error?: { erro?: string } }) => {
        this.salvando.set(false);
        this.erro.set(err?.error?.erro ?? 'Erro ao salvar lançamento.');
      }
    });
  }

  private montarRequisicao(dataUtc: string): Observable<unknown> {
    const desc = this.descricao.trim();
    const val = Number(this.valor);

    switch (this.tipo()) {
      case 'despesa':
        return this.api.registrarDespesa({
          descricao: desc,
          valor: val,
          contaId: this.contaId,
          categoriaId: this.categoriaId,
          data: dataUtc,
          estaPago: this.estaPago,
          metodo: this.metodo
        });
      case 'receita':
        return this.api.registrarReceita({
          descricao: desc,
          valor: val,
          contaId: this.contaId,
          data: dataUtc,
          estaRecebido: this.estaPago,
          categoriaId: this.categoriaId || null
        });
      case 'cartao':
        return this.api.registrarGastoCartao({
          descricao: desc,
          valor: val,
          cartaoId: this.cartaoId,
          categoriaId: this.categoriaId,
          data: dataUtc,
          parcelas: Number(this.parcelas)
        });
      case 'transferencia':
        return this.api.realizarTransferencia({
          descricao: desc,
          valor: val,
          contaOrigemId: this.contaId,
          contaDestinoId: this.contaDestinoId,
          data: dataUtc
        });
    }
  }
}
