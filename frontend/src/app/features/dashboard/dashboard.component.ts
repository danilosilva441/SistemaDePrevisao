import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { UnidadeResponse } from '../../core/unidades/unidade.models';
import { UnidadeStore } from '../../core/unidades/unidade.store';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [ReactiveFormsModule, CurrencyPipe],
  templateUrl: './dashboard.component.html',
  styleUrls: ['./dashboard.component.css'],
})
export class DashboardComponent implements OnInit {
  private readonly router = inject(Router);
  readonly unidadeStore = inject(UnidadeStore);
  private readonly fb = inject(FormBuilder);
  readonly Math = Math;

  readonly modalAberto = signal(false);
  readonly filtroStatus = signal<'ATIVAS' | 'INATIVAS'>('ATIVAS');

  readonly totalAtivas = computed(
    () => this.unidadeStore.unidades().filter((u) => u.isAtivo).length
  );

  readonly totalInativas = computed(
    () => this.unidadeStore.unidades().filter((u) => !u.isAtivo).length
  );

  readonly unidadesFiltradas = computed(() =>
    this.unidadeStore.unidades().filter((u) =>
      this.filtroStatus() === 'ATIVAS' ? u.isAtivo : !u.isAtivo
    )
  );

  readonly formUnidade = this.fb.nonNullable.group({
    nome: ['', Validators.required],
    descricao: [''],
    endereco: [''],
    metaMensal: [0, [Validators.required, Validators.min(1)]],
  });

  ngOnInit(): void {
    this.unidadeStore.listar().subscribe();
    this.unidadeStore.obterResumoGeral().subscribe();
  }

  selecionar(op: UnidadeResponse): void {
    this.unidadeStore.selecionarUnidade(op.id);
    this.router.navigate(['/unidades', op.id]);
  }

  criarUnidade(): void {
    if (this.formUnidade.invalid) return;
    const raw = this.formUnidade.getRawValue();
    this.unidadeStore
      .criar({
        ...raw,
        dataInicio: new Date().toLocaleDateString('en-CA'),
      })
      .subscribe({
        next: () => {
          this.formUnidade.reset({ nome: '', descricao: '', endereco: '', metaMensal: 0 });
          this.modalAberto.set(false);
        },
      });
  }

  reativarUnidade(op: UnidadeResponse, event: Event): void {
    event.stopPropagation();
    this.unidadeStore.reativar(op.id).subscribe();
  }

  // Lê o percentual calculado no backend (ex: percentualAtingido / percentualMeta no seu DTO)
  obterPercentual(op: UnidadeResponse): number {
    const percentualApi = (op as UnidadeResponse & { percentualAtingido?: number; percentualMeta?: number })
      .percentualAtingido
      ?? (op as UnidadeResponse & { percentualMeta?: number }).percentualMeta;

    if (typeof percentualApi === 'number') return percentualApi;
    if (!op.metaMensal || op.metaMensal <= 0) return 0;
    return ((op.faturamentoAcumuladoMes || 0) / op.metaMensal) * 100;
  }

  getCorProgresso(percentual: number): string {
    if (percentual >= 150) return 'bg-purple-600';
    if (percentual >= 120) return 'bg-indigo-600';
    if (percentual >= 100) return 'bg-green-600';
    if (percentual >= 80) return 'bg-green-500';
    if (percentual >= 60) return 'bg-yellow-500';
    if (percentual >= 40) return 'bg-orange-500';
    if (percentual >= 20) return 'bg-red-500';
    return 'bg-red-600';
  }

  getCorTextoPercentual(percentual: number): string {
    if (percentual >= 150) return 'text-purple-700';
    if (percentual >= 120) return 'text-indigo-700';
    if (percentual >= 100) return 'text-green-700';
    if (percentual >= 80) return 'text-green-600';
    if (percentual >= 60) return 'text-yellow-600';
    if (percentual >= 40) return 'text-orange-600';
    if (percentual >= 20) return 'text-red-600';
    return 'text-red-700';
  }

  getTextoPercentual(percentual: number): string {
    if (percentual > 100) return `${Math.round(percentual)}% (Ultrapassou)`;
    return `${Math.round(percentual)}%`;
  }

  getCorStatus(op: UnidadeResponse): string {
    if (!op.isAtivo) return 'bg-slate-100 text-slate-600';
    const percentual = this.obterPercentual(op);
    if (percentual >= 100) return 'bg-green-100 text-green-800';
    if (percentual >= 80) return 'bg-blue-100 text-blue-800';
    if (percentual >= 60) return 'bg-yellow-100 text-yellow-800';
    if (percentual >= 40) return 'bg-orange-100 text-orange-800';
    return 'bg-red-100 text-red-800';
  }

  getCorPontoStatus(op: UnidadeResponse): string {
    if (!op.isAtivo) return 'bg-slate-400';
    const percentual = this.obterPercentual(op);
    if (percentual >= 100) return 'bg-green-400';
    if (percentual >= 80) return 'bg-blue-400';
    if (percentual >= 60) return 'bg-yellow-400';
    if (percentual >= 40) return 'bg-orange-400';
    return 'bg-red-400';
  }

  getTextoStatus(op: UnidadeResponse): string {
    if (!op.isAtivo) return 'Inativa';
    const percentual = this.obterPercentual(op);
    if (percentual >= 150) return 'Excelente';
    if (percentual >= 120) return 'Ótimo';
    if (percentual >= 100) return 'Meta Batida';
    if (percentual >= 80) return 'Quase Lá';
    if (percentual >= 60) return 'Em Andamento';
    if (percentual >= 40) return 'Atenção';
    if (percentual >= 20) return 'Crítico';
    return 'Muito Crítico';
  }
}
