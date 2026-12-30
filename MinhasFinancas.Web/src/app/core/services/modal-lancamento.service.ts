import { Injectable, signal } from '@angular/core';
import { Subject } from 'rxjs';
import { TipoLancamentoModal } from '../models/modelos';

@Injectable({ providedIn: 'root' })
export class ModalLancamentoService {
  readonly aberto = signal(false);
  readonly tipoInicial = signal<TipoLancamentoModal>('despesa');
  readonly cartaoPreSelecionadoId = signal<string | null>(null);

  private readonly _dadosAlterados = new Subject<void>();
  readonly dadosAlterados$ = this._dadosAlterados.asObservable();

  abrir(tipo: TipoLancamentoModal = 'despesa', cartaoId: string | null = null): void {
    this.tipoInicial.set(tipo);
    this.cartaoPreSelecionadoId.set(cartaoId);
    this.aberto.set(true);
  }

  fechar(): void {
    this.aberto.set(false);
  }

  notificarAtualizacao(): void {
    this._dadosAlterados.next();
  }
}
