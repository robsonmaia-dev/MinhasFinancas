import { Component, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';

@Component({
  selector: 'app-em-construcao',
  standalone: true,
  template: `
    <div class="cartao" style="max-width:600px">
      <div class="cartao-titulo">{{ titulo }}</div>
      <p style="font-size:0.9rem;color:var(--texto-suave)">
        Esta tela será implementada nas próximas etapas (<strong>Front 2</strong> ou <strong>Front 3</strong>),
        já conectada nos endpoints existentes da API no Render.
      </p>
    </div>
  `
})
export class EmConstrucaoComponent {
  private readonly route = inject(ActivatedRoute);
  readonly titulo = (this.route.snapshot.data['titulo'] as string) ?? 'Em construção';
}
