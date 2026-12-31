import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Observable } from 'rxjs';
import { CategoriaDto, UsuarioDto } from '../../core/models/modelos';
import { AuthService } from '../../core/services/auth.service';
import { FinancasApiService } from '../../core/services/financas-api.service';
import { formatarMoeda } from '../../core/utils/formatacao';

@Component({
  selector: 'app-cadastros',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="topo-pagina">
      <h2>Cadastros e Segurança</h2>
    </div>

    @if (erro()) {
      <div class="erro-caixa">{{ erro() }}</div>
    }
    @if (mensagem()) {
      <div class="aviso-ok">{{ mensagem() }}</div>
    }

    <div class="grade-base">
      <div class="cartao">
        <div class="cartao-titulo">
          <span>Categorias e Metas</span>
          <button type="button" class="btn-pequeno primario" (click)="abrirFormCat()">+ Nova</button>
        </div>
        @for (cat of categorias(); track cat.id) {
          <div class="linha-kv">
            <div>
              <strong>{{ cat.nome }}</strong>
              <span class="tag" style="margin-left:6px" [class.tag-verde]="cat.ativa" [class.tag-salmao]="!cat.ativa">{{ cat.ativa ? 'Ativa' : 'Inativa' }}</span>
              <div style="font-size:0.74rem;color:var(--texto-suave)">
                {{ cat.metaMensal ? 'Meta: ' + moeda(cat.metaMensal) : 'Sem meta definida' }}
              </div>
            </div>
            <div style="display:flex;gap:6px">
              <button type="button" class="btn-pequeno" (click)="abrirFormCat(cat)">Editar</button>
              @if (cat.ativa) {
                <button type="button" class="btn-pequeno perigo" (click)="desativarCat(cat)">Desativar</button>
              } @else {
                <button type="button" class="btn-pequeno verde" (click)="reativarCat(cat)">Reativar</button>
              }
            </div>
          </div>
        }
      </div>

      <div>
        <div class="cartao" style="margin-bottom:14px">
          <div class="cartao-titulo">Alterar Minha Senha</div>
          <form (ngSubmit)="trocarSenha()">
            <div class="grupo-campo">
              <label class="rotulo-campo">Senha Atual</label>
              <input class="campo-entrada" type="password" name="senhaAtual" [(ngModel)]="senhaAtual" required>
            </div>
            <div class="grupo-campo">
              <label class="rotulo-campo">Nova Senha</label>
              <input class="campo-entrada" type="password" name="novaSenha" [(ngModel)]="novaSenha" required minlength="6">
            </div>
            <button type="submit" class="botao botao-primario botao-bloco">Atualizar Senha</button>
          </form>
        </div>

        @if (auth.usuario()?.admin) {
          <div class="cartao">
            <div class="cartao-titulo">
              <span>Usuários Autorizados (Admin)</span>
              <button type="button" class="btn-pequeno primario" (click)="formUsuarioAberto.set(true)">+ Novo Usuário</button>
            </div>
            @for (u of usuarios(); track u.id) {
              <div class="linha-kv">
                <div>
                  <strong>{{ u.nome }}</strong>
                  <div style="font-size:0.74rem;color:var(--texto-suave)">{{ u.email }}</div>
                </div>
                <div style="display:flex;gap:4px">
                  @if (u.admin) { <span class="tag tag-azul">Admin</span> }
                  @if (u.podeUsarHomologacao) { <span class="tag tag-ambar">HML</span> }
                </div>
              </div>
            }
          </div>
        }
      </div>
    </div>

    @if (formCatAberto()) {
      <div class="modal-overlay" (click)="formCatAberto.set(false)">
        <div class="modal-janela" (click)="$event.stopPropagation()">
          <div class="modal-head">
            <h3>{{ catEditando() ? 'Editar Categoria' : 'Nova Categoria' }}</h3>
            <button type="button" class="btn-x" (click)="formCatAberto.set(false)">×</button>
          </div>
          <form (ngSubmit)="salvarCat()">
            <div class="grupo-campo">
              <label class="rotulo-campo">Nome</label>
              <input class="campo-entrada" name="catNome" [(ngModel)]="catNome" required minlength="3">
            </div>
            <div class="grupo-campo">
              <label class="rotulo-campo">Meta Mensal (R$, opcional)</label>
              <input class="campo-entrada" name="catMeta" type="number" step="0.01" min="0" [(ngModel)]="catMeta">
            </div>
            <button type="submit" class="botao botao-primario botao-bloco">Salvar Categoria</button>
          </form>
        </div>
      </div>
    }

    @if (formUsuarioAberto()) {
      <div class="modal-overlay" (click)="formUsuarioAberto.set(false)">
        <div class="modal-janela" (click)="$event.stopPropagation()">
          <div class="modal-head">
            <h3>Novo Usuário</h3>
            <button type="button" class="btn-x" (click)="formUsuarioAberto.set(false)">×</button>
          </div>
          <form (ngSubmit)="salvarUsuario()">
            <div class="grupo-campo"><label class="rotulo-campo">Nome</label><input class="campo-entrada" name="uNome" [(ngModel)]="uNome" required></div>
            <div class="grupo-campo"><label class="rotulo-campo">E-mail</label><input class="campo-entrada" type="email" name="uEmail" [(ngModel)]="uEmail" required></div>
            <div class="grupo-campo"><label class="rotulo-campo">Senha inicial</label><input class="campo-entrada" type="password" name="uSenha" [(ngModel)]="uSenha" required minlength="6"></div>
            <label class="check-linha"><input type="checkbox" name="uAdmin" [(ngModel)]="uAdmin"><span>Administrador</span></label>
            <label class="check-linha"><input type="checkbox" name="uHml" [(ngModel)]="uHml"><span>Pode usar Modo Homologação</span></label>
            <button type="submit" class="botao botao-primario botao-bloco">Cadastrar Usuário</button>
          </form>
        </div>
      </div>
    }
  `
})
export class CadastrosComponent implements OnInit {
  private readonly api = inject(FinancasApiService);
  readonly auth = inject(AuthService);

  readonly categorias = signal<CategoriaDto[]>([]);
  readonly usuarios = signal<UsuarioDto[]>([]);
  readonly erro = signal<string | null>(null);
  readonly mensagem = signal<string | null>(null);

  readonly formCatAberto = signal(false);
  readonly catEditando = signal<CategoriaDto | null>(null);
  catNome = '';
  catMeta: number | null = null;

  senhaAtual = '';
  novaSenha = '';

  readonly formUsuarioAberto = signal(false);
  uNome = '';
  uEmail = '';
  uSenha = '';
  uAdmin = false;
  uHml = false;

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    this.api.listarCategorias().subscribe({
      next: (lista) => this.categorias.set(lista),
      error: () => this.erro.set('Erro ao carregar categorias.')
    });

    if (this.auth.usuario()?.admin) {
      this.api.listarUsuarios().subscribe({
        next: (lista) => this.usuarios.set(lista),
        error: () => {}
      });
    }
  }

  abrirFormCat(cat?: CategoriaDto): void {
    this.catEditando.set(cat ?? null);
    this.catNome = cat?.nome ?? '';
    this.catMeta = cat?.metaMensal ?? null;
    this.formCatAberto.set(true);
  }

  desativarCat(cat: CategoriaDto): void {
    this.api.desativarCategoria(cat.id).subscribe({
      next: () => { this.mostrarOk('Categoria desativada.'); this.carregar(); },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao desativar categoria.')
    });
  }

  reativarCat(cat: CategoriaDto): void {
    this.api.reativarCategoria(cat.id).subscribe({
      next: () => { this.mostrarOk('Categoria reativada.'); this.carregar(); },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao reativar categoria.')
    });
  }

  salvarCat(): void {
    const edit = this.catEditando();
    const obs$: Observable<unknown> = edit
      ? this.api.editarCategoria(edit.id, { nome: this.catNome.trim(), metaMensal: this.catMeta ? Number(this.catMeta) : null })
      : this.api.criarCategoria({ nome: this.catNome.trim(), metaMensal: this.catMeta ? Number(this.catMeta) : null });

    obs$.subscribe({
      next: () => {
        this.formCatAberto.set(false);
        this.mostrarOk('Categoria salva!');
        this.carregar();
      },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao salvar categoria.')
    });
  }

  trocarSenha(): void {
    this.api.alterarSenha(this.senhaAtual, this.novaSenha).subscribe({
      next: () => {
        this.senhaAtual = '';
        this.novaSenha = '';
        this.mostrarOk('Senha atualizada com sucesso!');
      },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao alterar senha.')
    });
  }

  salvarUsuario(): void {
    this.api.cadastrarUsuario({
      nome: this.uNome.trim(),
      email: this.uEmail.trim(),
      senha: this.uSenha,
      admin: this.uAdmin,
      podeUsarHomologacao: this.uHml
    }).subscribe({
      next: () => {
        this.formUsuarioAberto.set(false);
        this.uNome = '';
        this.uEmail = '';
        this.uSenha = '';
        this.uAdmin = false;
        this.uHml = false;
        this.mostrarOk('Usuário cadastrado!');
        this.carregar();
      },
      error: (err: { error?: { erro?: string } }) => this.erro.set(err?.error?.erro ?? 'Erro ao cadastrar usuário.')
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
