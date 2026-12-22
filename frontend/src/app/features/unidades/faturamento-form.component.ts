import { Component, computed, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';

export interface NovoFaturamentoEvent {
  valor: number;
  data: string; // yyyy-MM-dd
}

interface DiaCalendario {
  dia: number;
  dataIso: string;
  futuro: boolean;
}

const MESES_CURTOS = [
  'Jan', 'Fev', 'Mar', 'Abr', 'Mai', 'Jun',
  'Jul', 'Ago', 'Set', 'Out', 'Nov', 'Dez',
] as const;

@Component({
  selector: 'app-faturamento-form',
  standalone: true,
  imports: [ReactiveFormsModule],
  host: {
    '(document:click)': 'fecharCalendario()',
    '(document:keydown.escape)': 'fecharCalendario()',
  },
  templateUrl: './faturamento-form.component.html',
  styleUrls: ['./faturamento-form.component.css'],
})
export class FaturamentoFormComponent {
  private readonly fb = inject(FormBuilder);

  readonly hojeIso = new Date().toLocaleDateString('en-CA');
  readonly errorMessage = input<string | null>(null);
  readonly carregando = input<boolean>(false);
  readonly submitFaturamento = output<NovoFaturamentoEvent>();

  readonly form = this.fb.nonNullable.group({
    valor: [null as number | null, [Validators.required, Validators.min(0.01)]],
    data: [this.hojeIso, Validators.required],
  });

  // Estado do calendário glassy
  readonly calendarioAberto = signal(false);
  readonly dataSelecionada = signal(this.hojeIso);
  readonly mesVisualizado = signal(Number(this.hojeIso.slice(5, 7)) - 1); // 0..11
  readonly anoVisualizado = signal(Number(this.hojeIso.slice(0, 4)));

  readonly dataFormatada = computed(() => {
    const [ano, mes, dia] = this.dataSelecionada().split('-');
    if (!ano || !mes || !dia) return this.dataSelecionada();
    return `${dia}/${mes}/${ano}`;
  });

  readonly tituloMesAno = computed(
    () => `${MESES_CURTOS[this.mesVisualizado()]} ${this.anoVisualizado()}`,
  );

  readonly podeAvancarDia = computed(() => this.dataSelecionada() < this.hojeIso);

  readonly celulasCalendario = computed<(DiaCalendario | null)[]>(() => {
    const ano = this.anoVisualizado();
    const mes = this.mesVisualizado();
    const primeiroDiaSemana = new Date(ano, mes, 1).getDay();
    const totalDias = new Date(ano, mes + 1, 0).getDate();

    const vazios: null[] = Array(primeiroDiaSemana).fill(null);
    const dias: DiaCalendario[] = Array.from({ length: totalDias }, (_, i) => {
      const dia = i + 1;
      const dataIso = `${ano}-${String(mes + 1).padStart(2, '0')}-${String(dia).padStart(2, '0')}`;
      return {
        dia,
        dataIso,
        futuro: dataIso > this.hojeIso,
      };
    });

    return [...vazios, ...dias];
  });

  toggleCalendario(event: Event): void {
    event.stopPropagation();
    const vaiAbrir = !this.calendarioAberto();
    if (vaiAbrir) {
      const [ano, mes] = this.dataSelecionada().split('-').map(Number);
      this.anoVisualizado.set(ano || Number(this.hojeIso.slice(0, 4)));
      this.mesVisualizado.set((mes || Number(this.hojeIso.slice(5, 7))) - 1);
    }
    this.calendarioAberto.set(vaiAbrir);
  }

  fecharCalendario(): void {
    if (this.calendarioAberto()) {
      this.calendarioAberto.set(false);
    }
  }

  navegarDia(delta: number, event: Event): void {
    event.stopPropagation();
    const [ano, mes, dia] = this.dataSelecionada().split('-').map(Number);
    const nova = new Date(ano, mes - 1, dia + delta);
    const iso = nova.toLocaleDateString('en-CA');
    if (iso > this.hojeIso) return;

    this.definirData(iso);
  }

  alterarMes(delta: number): void {
    const nova = new Date(this.anoVisualizado(), this.mesVisualizado() + delta, 1);
    this.anoVisualizado.set(nova.getFullYear());
    this.mesVisualizado.set(nova.getMonth());
  }

  selecionarDia(celula: DiaCalendario): void {
    if (celula.futuro) return;
    this.definirData(celula.dataIso);
    this.calendarioAberto.set(false);
  }

  irParaHoje(): void {
    this.definirData(this.hojeIso);
    this.calendarioAberto.set(false);
  }

  private definirData(iso: string): void {
    this.dataSelecionada.set(iso);
    this.form.controls.data.setValue(iso);
    this.form.controls.data.markAsDirty();
    const [ano, mes] = iso.split('-').map(Number);
    this.anoVisualizado.set(ano);
    this.mesVisualizado.set(mes - 1);
  }

  onSubmit(): void {
    if (this.form.invalid || this.carregando()) {
      this.form.markAllAsTouched();
      return;
    }

    const { valor, data } = this.form.getRawValue();
    if (valor === null || valor <= 0) return;

    this.submitFaturamento.emit({ valor, data });
    this.form.patchValue({ valor: null });
    this.form.controls.valor.markAsPristine();
    this.form.controls.valor.markAsUntouched();
  }
}
