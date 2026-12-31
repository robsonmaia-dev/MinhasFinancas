import { CommonModule } from '@angular/common';
import { Component, ElementRef, EventEmitter, Input, Output, ViewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { isoParaDataBr, mascararDataBr } from '../../core/utils/formatacao';

@Component({
  selector: 'app-campo-data-br',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div style="position:relative;display:flex;align-items:center;gap:6px">
      <input
        class="campo-entrada"
        type="text"
        inputmode="numeric"
        maxlength="10"
        placeholder="DD/MM/AAAA"
        [name]="name"
        [ngModel]="valor"
        (ngModelChange)="aoDigitar($event)"
        [required]="required"
        style="padding-right:42px">
      <input
        #pickerNativo
        type="date"
        [value]="paraInputDate()"
        (change)="aoEscolherNoCalendario($event)"
        tabindex="-1"
        aria-hidden="true"
        style="position:absolute;right:8px;width:28px;height:28px;opacity:0;pointer-events:none">
      <button
        type="button"
        title="Abrir calendário"
        (click)="abrirCalendario()"
        style="position:absolute;right:6px;width:34px;height:34px;border:none;background:transparent;cursor:pointer;font-size:1.15rem;display:grid;place-items:center">
        📅
      </button>
    </div>
  `
})
export class CampoDataBrComponent {
  @ViewChild('pickerNativo') pickerRef?: ElementRef<HTMLInputElement>;

  @Input() valor = '';
  @Input() name = 'dataBr';
  @Input() required = false;
  @Output() valorChange = new EventEmitter<string>();

  aoDigitar(texto: string): void {
    const formatado = mascararDataBr(texto);
    this.valor = formatado;
    this.valorChange.emit(formatado);
  }

  abrirCalendario(): void {
    const input = this.pickerRef?.nativeElement;
    if (!input) return;
    if (typeof input.showPicker === 'function') {
      input.showPicker();
    } else {
      input.click();
    }
  }

  aoEscolherNoCalendario(evento: Event): void {
    const alvo = evento.target as HTMLInputElement;
    if (!alvo?.value) return;
    const br = isoParaDataBr(alvo.value);
    this.valor = br;
    this.valorChange.emit(br);
  }

  paraInputDate(): string {
    const match = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec((this.valor || '').trim());
    if (!match) return '';
    return `${match[3]}-${match[2]}-${match[1]}`;
  }
}
