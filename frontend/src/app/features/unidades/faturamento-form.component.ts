import { Component, inject, input, output } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';

export interface NovoFaturamentoEvent {
  valor: number;
  data: string; // yyyy-MM-dd
}

@Component({
  selector: 'app-faturamento-form',
  standalone: true,
  imports: [ReactiveFormsModule],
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
