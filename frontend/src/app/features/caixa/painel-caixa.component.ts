import { CurrencyPipe, DatePipe } from '@angular/common';
import {
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { catchError, of, switchMap } from 'rxjs';
import { FaturamentoStore } from '../../core/faturamentos/faturamento.store';
import { UnidadeStore } from '../../core/unidades/unidade.store';

/** Valida que horaFim !== horaInicio (aceita virada de dia: 22:00 → 02:00) */
function periodoValido(group: AbstractControl): ValidationErrors | null {
  const ini = group.get('horaInicio')?.value as string;
  const fim = group.get('horaFim')?.value as string;
  if (!ini || !fim) return null;

  const [hi, mi] = ini.split(':').map(Number);
  const [hf, mf] = fim.split(':').map(Number);

  if (hi * 60 + mi === hf * 60 + mf) {
    return { periodoInvalido: true };
  }

  return null;
}

@Component({
  selector: 'app-painel-caixa',
  standalone: true,
  imports: [ReactiveFormsModule, CurrencyPipe, DatePipe],
  templateUrl: './painel-caixa.component.html',
  styleUrls: ['./painel-caixa.component.css'],
})
export class PainelCaixaComponent {
  readonly unidadeStore = inject(UnidadeStore);
  readonly faturamentoStore = inject(FaturamentoStore);
  private readonly fb = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);

  readonly mensagemSucesso = signal<string | null>(null);
  readonly mensagemErro = signal<string | null>(null);

  readonly dataSelecionada = signal<string>(
    new Date().toLocaleDateString('en-CA'),
  );

  readonly formParcial = this.fb.nonNullable.group(
    {
      valor: [null as number | null, [Validators.required, Validators.min(0.01)]],
      horaInicio: ['', Validators.required],
      horaFim: ['', Validators.required],
      origem: ['', [Validators.required, Validators.minLength(2)]],
    },
    { validators: periodoValido },
  );

  /** Usa o total calculado pelo backend quando disponível */
  readonly totalExibido = computed(() => {
    const f = this.faturamentoStore.faturamento();
    if (!f) return 0;
    if (typeof f.totalParciais === 'number') return f.totalParciais;
    return (f.parciais ?? []).reduce((acc, p) => acc + (p.valor ?? 0), 0);
  });

  constructor() {
    toObservable(
      computed(() => ({
        unidadeId: this.unidadeStore.unidadeAtiva()?.id,
        data: this.dataSelecionada(),
      })),
    )
      .pipe(
        switchMap(({ unidadeId, data }) => {
          if (!unidadeId || !data) {
            this.faturamentoStore.limparFaturamento();
            return of(null);
          }
          return this.faturamentoStore.carregarPorData(unidadeId, data).pipe(
            catchError(() => {
              this.mensagemErro.set(
                'Não foi possível carregar os lançamentos desta data.',
              );
              return of(null);
            }),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();

    effect((onCleanup) => {
      if (!this.mensagemSucesso()) return;
      const t = setTimeout(() => this.mensagemSucesso.set(null), 4000);
      onCleanup(() => clearTimeout(t));
    });

    effect((onCleanup) => {
      if (!this.mensagemErro()) return;
      const t = setTimeout(() => this.mensagemErro.set(null), 6000);
      onCleanup(() => clearTimeout(t));
    });
  }

  mudarData(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (input.value) this.dataSelecionada.set(input.value);
  }

  navegarDia(delta: number): void {
    const [ano, mes, dia] = this.dataSelecionada().split('-').map(Number);
    if (!ano || !mes || !dia) return;
    const novaData = new Date(ano, mes - 1, dia + delta);
    this.dataSelecionada.set(novaData.toLocaleDateString('en-CA'));
  }

  adicionarParcial(): void {
    this.formParcial.markAllAsTouched();
    if (this.formParcial.invalid) return;

    const unidadeId = this.unidadeStore.unidadeAtiva()?.id;
    if (!unidadeId) return;

    const raw = this.formParcial.getRawValue();
    const valorNumerico = Number(String(raw.valor).replace(',', '.'));
    if (!Number.isFinite(valorNumerico) || valorNumerico <= 0) return;

    const data = this.dataSelecionada();
    const inicio = new Date(`${data}T${raw.horaInicio}:00`);
    const fim = new Date(`${data}T${raw.horaFim}:00`);

    // Turno noturno com virada de dia (ex.: 22:00 → 02:00)
    if (fim.getTime() <= inicio.getTime()) {
      fim.setDate(fim.getDate() + 1);
    }

    const payload = {
      valor: valorNumerico,
      horaInicio: inicio.toISOString(),
      horaFim: fim.toISOString(),
      origem: raw.origem.trim(),
    };

    this.faturamentoStore
      .adicionarParcial(unidadeId, data, payload)
      .subscribe({
        next: () => {
          this.formParcial.reset({
            valor: null,
            horaInicio: '',
            horaFim: '',
            origem: '',
          });
          this.mensagemSucesso.set('Lançamento adicionado com sucesso.');
        },
        error: () => {
          this.mensagemErro.set(
            'Falha ao adicionar lançamento. Verifique a conexão e tente novamente.',
          );
        },
      });
  }

  isCampoInvalido(campo: string): boolean {
    const c = this.formParcial.get(campo);
    return !!c && c.invalid && (c.dirty || c.touched);
  }
}
