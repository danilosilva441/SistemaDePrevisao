import { Component, effect, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { UnidadeStore } from '../../core/unidades/unidade.store';
import { FaturamentoStore } from '../../core/faturamentos/faturamento.store';

@Component({
  selector: 'app-painel-caixa',
  standalone: true,
  imports: [ReactiveFormsModule, CurrencyPipe, DatePipe],
  template: `
    <div class="bg-white rounded-xl border border-slate-200 shadow-sm overflow-hidden mt-6">
      <!-- Header -->
      <div class="bg-slate-900 px-6 py-4 flex items-center justify-between">
        <div>
          <h2 class="text-lg font-bold text-white">Lançamentos Diários</h2>
          <p class="text-slate-400 text-sm">
            Unidade: {{ unidadeStore.unidadeAtiva()?.nome || 'Nenhuma selecionada' }}
          </p>
        </div>
        <div class="flex items-center gap-3">
          <label class="text-slate-300 text-sm font-medium">Data:</label>
          <input
            type="date"
            [value]="dataSelecionada()"
            (change)="mudarData($event)"
            class="px-3 py-1.5 rounded-lg border-0 bg-slate-800 text-white text-sm focus:ring-2 focus:ring-blue-500"
          />
        </div>
      </div>

      <div class="p-6">
        @if (unidadeStore.unidadeAtiva(); as unidade) {

          <div class="grid grid-cols-1 lg:grid-cols-3 gap-6">

            <!-- Coluna Esquerda: Resumo Simplificado -->
            <div class="bg-slate-50 rounded-xl p-5 border border-slate-200 h-fit">
              <h3 class="text-sm font-bold text-slate-500 uppercase tracking-wider mb-2">Total Arrecadado</h3>
              <div class="text-4xl font-black text-slate-900 mb-1">
                {{ (faturamentoStore.faturamento()?.totalParciais || 0) | currency:'BRL' }}
              </div>
              <p class="text-sm text-slate-500">Referente ao dia {{ dataSelecionada() | date:'dd/MM/yyyy' }}</p>
            </div>

            <!-- Coluna Direita: Lançamentos -->
            <div class="lg:col-span-2">

              <!-- Formulário de Lançamento -->
              <form [formGroup]="formParcial" (ngSubmit)="adicionarParcial()" class="bg-blue-50 rounded-xl p-4 border border-blue-100 mb-6 flex flex-wrap gap-3 items-end">
                <div class="flex-1 min-w-[120px]">
                  <label class="block text-xs font-medium text-blue-900 mb-1">Valor do Turno (R$) *</label>
                  <input type="number" formControlName="valor" class="w-full px-3 py-1.5 text-sm rounded-lg border border-blue-200 focus:ring-2 focus:ring-blue-500 focus:outline-none" />
                </div>
                <div class="w-24">
                  <label class="block text-xs font-medium text-blue-900 mb-1">Início *</label>
                  <input type="time" formControlName="horaInicio" class="w-full px-2 py-1.5 text-sm rounded-lg border border-blue-200 focus:ring-2 focus:ring-blue-500 focus:outline-none" />
                </div>
                <div class="w-24">
                  <label class="block text-xs font-medium text-blue-900 mb-1">Fim *</label>
                  <input type="time" formControlName="horaFim" class="w-full px-2 py-1.5 text-sm rounded-lg border border-blue-200 focus:ring-2 focus:ring-blue-500 focus:outline-none" />
                </div>
                <div class="flex-1 min-w-[120px]">
                  <label class="block text-xs font-medium text-blue-900 mb-1">Observação / Turno *</label>
                  <input type="text" formControlName="origem" placeholder="Ex: Turno Manhã" class="w-full px-3 py-1.5 text-sm rounded-lg border border-blue-200 focus:ring-2 focus:ring-blue-500 focus:outline-none" />
                </div>
                <button type="submit" [disabled]="formParcial.invalid || faturamentoStore.carregando()" class="px-4 py-1.5 bg-blue-600 text-white text-sm font-medium rounded-lg hover:bg-blue-700 disabled:opacity-50">
                  Adicionar
                </button>
              </form>

              <!-- Tabela de Lançamentos -->
              <h3 class="font-bold text-slate-900 mb-3">Lançamentos Registrados ({{ faturamentoStore.faturamento()?.parciais?.length || 0 }})</h3>

              @if (!faturamentoStore.faturamento() || faturamentoStore.faturamento()?.parciais?.length === 0) {
                <p class="text-sm text-slate-500 italic">Nenhum lançamento registrado nesta data.</p>
              } @else {
                <div class="bg-white border border-slate-200 rounded-lg overflow-hidden">
                  <table class="w-full text-left text-sm">
                    <thead class="bg-slate-50 border-b border-slate-200 text-slate-600">
                      <tr>
                        <th class="px-4 py-2 font-medium">Período</th>
                        <th class="px-4 py-2 font-medium">Observação</th>
                        <th class="px-4 py-2 font-medium text-right">Valor</th>
                      </tr>
                    </thead>
                    <tbody class="divide-y divide-slate-100">
                      @for (p of faturamentoStore.faturamento()?.parciais; track p.id) {
                        <tr class="hover:bg-slate-50 transition-colors">
                          <td class="px-4 py-2">{{ p.horaInicio | date:'HH:mm' }} às {{ p.horaFim | date:'HH:mm' }}</td>
                          <td class="px-4 py-2">{{ p.origem }}</td>
                          <td class="px-4 py-2 font-medium text-right text-slate-900">{{ p.valor | currency:'BRL' }}</td>
                        </tr>
                      }
                    </tbody>
                  </table>
                </div>
              }
            </div>
          </div>

        } @else {
          <div class="text-center py-12 text-slate-500">
            <span class="text-3xl block mb-2">🏢</span>
            Selecione uma unidade no cabeçalho para registrar faturamentos.
          </div>
        }
      </div>
    </div>
  `
})
export class PainelCaixaComponent {
  readonly unidadeStore = inject(UnidadeStore);
  readonly faturamentoStore = inject(FaturamentoStore);
  private readonly fb = inject(FormBuilder);

  readonly dataSelecionada = signal<string>(new Date().toLocaleDateString('en-CA'));

  readonly formParcial = this.fb.nonNullable.group({
    valor: [0, [Validators.required, Validators.min(0.01)]],
    horaInicio: ['', Validators.required],
    horaFim: ['', Validators.required],
    origem: ['', Validators.required]
  });

  constructor() {
    effect(() => {
      const unidadeId = this.unidadeStore.unidadeAtiva()?.id;
      const data = this.dataSelecionada();

      if (unidadeId && data) {
        this.faturamentoStore.carregarPorData(unidadeId, data).subscribe();
      } else {
        this.faturamentoStore.limparFaturamento();
      }
    });
  }

  mudarData(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (input.value) {
      this.dataSelecionada.set(input.value);
    }
  }

  adicionarParcial(): void {
    if (this.formParcial.invalid) return;
    const unidadeId = this.unidadeStore.unidadeAtiva()?.id;
    if (!unidadeId) return;

    const raw = this.formParcial.getRawValue();
    const payload = {
      valor: raw.valor,
      horaInicio: new Date(`${this.dataSelecionada()}T${raw.horaInicio}:00`).toISOString(),
      horaFim: new Date(`${this.dataSelecionada()}T${raw.horaFim}:00`).toISOString(),
      origem: raw.origem
    };

    this.faturamentoStore.adicionarParcial(unidadeId, this.dataSelecionada(), payload).subscribe({
      next: () => {
        this.formParcial.reset({ valor: 0, horaInicio: '', horaFim: '', origem: '' });
        this.unidadeStore.listar().subscribe(); // Atualiza o acumulado e a barra de progresso nos cards
      }
    });
  }
}
