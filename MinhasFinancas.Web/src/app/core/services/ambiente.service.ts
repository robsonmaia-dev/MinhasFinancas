import { Injectable, computed, signal } from '@angular/core';
import { TipoAmbiente } from '../models/modelos';

const CHAVE_AMBIENTE = 'mf_ambiente_ativo';

@Injectable({ providedIn: 'root' })
export class AmbienteService {
  private readonly _ambiente = signal<TipoAmbiente>(this.carregarInicial());

  readonly ambiente = this._ambiente.asReadonly();
  readonly emHomologacao = computed(() => this._ambiente() === 'Homologacao');

  definir(novo: TipoAmbiente): void {
    this._ambiente.set(novo);
    localStorage.setItem(CHAVE_AMBIENTE, novo);
  }

  alternar(): TipoAmbiente {
    const proximo: TipoAmbiente = this._ambiente() === 'Producao' ? 'Homologacao' : 'Producao';
    this.definir(proximo);
    return proximo;
  }

  private carregarInicial(): TipoAmbiente {
    return localStorage.getItem(CHAVE_AMBIENTE) === 'Homologacao' ? 'Homologacao' : 'Producao';
  }
}
