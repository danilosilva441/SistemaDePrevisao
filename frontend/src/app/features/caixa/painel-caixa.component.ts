import {
  Component,
  DestroyRef,
  effect,
  inject,
  signal,
  computed,
} from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { toObservable, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { switchMap, catchError, of, tap } from 'rxjs';
import { UnidadeStore } from '../../core/unidades/unidade.store';
import { FaturamentoStore } from '../../core/faturamentos/faturamento.store';

/** Valida que horaFim > horaInicio (aceita virada de dia: 22:00 → 02:00) */
function periodoValido(group: AbstractControl): ValidationErrors | null {
  const ini = group.get('horaInicio')?.value as string;
  const fim = group.get('horaFim')?.value as string;
  if (!ini || !fim) return null;

  const [hi, mi] = ini.split(':').map(Number);
  const [hf, mf] = fim.split(':').map(Number);
  const minutosIni = hi * 60 + mi;
  const minutosFim = hf * 60 + mf;

  // Mesmo horário = inválido
  if (minutosIni === minutosFim) return { periodoInvalido: true };

  // Se fim > início, ok. Se fim < início, assume virada de dia (turno noturno) — ok também.
  // Só bloqueia se a diferença for absurda (> 24h é impossível).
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

  /** Feedback visual */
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

  /** Soma local para o card não ficar defasado */
  readonly totalExibido = computed(() => {
    const f = this.faturamentoStore.faturamento();
    if (!f) return 0;
    // Se o backend já manda totalParciais, usa; senão soma local
    if (typeof f.totalParciais === 'number' && f.totalParciais > 0) {
      return f.totalParciais;
    }
    return (f.parciais ?? []).reduce((acc, p) => acc + (p.valor ?? 0), 0);
  });

  constructor() {
    // Carrega ao mudar unidade ou data — sem race condition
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
            catchError((err) => {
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

    // Auto-limpa mensagens após 4s
    effect(
      (onCleanup) => {
        if (this.mensagemSucesso()) {
          const t = setTimeout(() => this.mensagemSucesso.set(null), 4000);
          onCleanup(() => clearTimeout(t));
        }
      },
      { allowSignalWrites: true },
    );
    effect(
      (onCleanup) => {
        if (this.mensagemErro()) {
          const t = setTimeout(() => this.mensagemErro.set(null), 6000);
          onCleanup(() => clearTimeout(t));
        }
      },
      { allowSignalWrites: true },
    );
  }

  mudarData(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (input.value) this.dataSelecionada.set(input.value);
  }

  adicionarParcial(): void {
    if (this.formParcial.invalid) {
      this.formParcial.markAllAsTouched();
      return;
    }
    const unidadeId = this.unidadeStore.unidadeAtiva()?.id;
    if (!unidadeId) return;

    const raw = this.formParcial.getRawValue();
    const data = this.dataSelecionada();

    // Envia como ISO local — se o backend espera UTC, ajuste aqui
    const payload = {
      valor: Number(raw.valor),
      horaInicio: new Date(`${data}T${raw.horaInicio}:00`).toISOString(),
      horaFim: new Date(`${data}T${raw.horaFim}:00`).toISOString(),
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
          // NÃO chama unidadeStore.listar() — o store de faturamento
          // deve atualizar o estado local. Se não atualiza, ajuste lá.
        },
        error: () => {
          this.mensagemErro.set(
            'Falha ao adicionar lançamento. Verifique a conexão e tente novamente.',
          );
        },
      });
  }

  /** Helper para o template */
  isCampoInvalido(campo: string): boolean {
    const c = this.formParcial.get(campo);
    return !!c && c.invalid && (c.dirty || c.touched);
  }
}
