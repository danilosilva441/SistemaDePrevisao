import { Component, computed, inject, input, signal } from '@angular/core';
import { LayoutStore } from '../../layout/layout.store'; // ajuste o path se necessário

const MESES_CURTOS = [
  'Jan', 'Fev', 'Mar', 'Abr', 'Mai', 'Jun',
  'Jul', 'Ago', 'Set', 'Out', 'Nov', 'Dez',
] as const;

@Component({
  selector: 'app-competencia-picker',
  standalone: true,
  host: {
    '(document:click)': 'fechar()',
  },
  templateUrl: './competencia-picker.component.html',
  styleUrl: './competencia-picker.component.css',
})
export class CompetenciaPickerComponent {
  readonly layoutStore = inject(LayoutStore);

  /** Alinhamento do popover em relação à pílula */
  readonly alinhamento = input<'left' | 'right'>('right');

  readonly meses = MESES_CURTOS;
  readonly mesAtualIso = new Date().toLocaleDateString('en-CA').slice(0, 7);

  readonly aberto = signal(false);
  readonly anoVisualizado = signal(Number(this.mesAtualIso.slice(0, 4)));

  readonly mesFormatado = computed(() => {
    const [ano, mes] = this.layoutStore.mesSelecionado().split('-').map(Number);
    if (!ano || !mes) return this.layoutStore.mesSelecionado();
    return `${MESES_CURTOS[mes - 1]} ${ano}`;
  });

  toggle(event: Event): void {
    event.stopPropagation();
    const vaiAbrir = !this.aberto();
    if (vaiAbrir) {
      const anoAtual = Number(this.layoutStore.mesSelecionado().slice(0, 4));
      this.anoVisualizado.set(anoAtual || Number(this.mesAtualIso.slice(0, 4)));
    }
    this.aberto.set(vaiAbrir);
  }

  fechar(): void {
    if (this.aberto()) {
      this.aberto.set(false);
    }
  }

  navegarMes(delta: number, event: Event): void {
    event.stopPropagation();
    const [ano, mes] = this.layoutStore.mesSelecionado().split('-').map(Number);
    const data = new Date(ano, mes - 1 + delta, 1);
    const novoAno = data.getFullYear();
    const novoMes = String(data.getMonth() + 1).padStart(2, '0');
    this.layoutStore.setMesSelecionado(`${novoAno}-${novoMes}`);
    this.anoVisualizado.set(novoAno);
  }

  alterarAno(delta: number): void {
    this.anoVisualizado.update((ano) => ano + delta);
  }

  selecionarMes(indiceMes: number): void {
    const mm = String(indiceMes + 1).padStart(2, '0');
    this.layoutStore.setMesSelecionado(`${this.anoVisualizado()}-${mm}`);
    this.aberto.set(false);
  }

  irParaMesAtual(): void {
    this.layoutStore.setMesSelecionado(this.mesAtualIso);
    this.anoVisualizado.set(Number(this.mesAtualIso.slice(0, 4)));
    this.aberto.set(false);
  }

  isMesSelecionado(indiceMes: number): boolean {
    const mm = String(indiceMes + 1).padStart(2, '0');
    return this.layoutStore.mesSelecionado() === `${this.anoVisualizado()}-${mm}`;
  }

  isMesAtual(indiceMes: number): boolean {
    const mm = String(indiceMes + 1).padStart(2, '0');
    return this.mesAtualIso === `${this.anoVisualizado()}-${mm}`;
  }
}
