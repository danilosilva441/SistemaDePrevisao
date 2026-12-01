import { Component, OnInit, computed, inject } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { UnidadeStore } from '../../core/unidades/unidade.store';
import { FaturamentoStore } from '../../core/faturamentos/faturamento.store';
import { FaturamentoFormComponent, NovoFaturamentoEvent } from './faturamento-form.component';

@Component({
  selector: 'app-unidade-detalhes',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, DecimalPipe, FaturamentoFormComponent],
  templateUrl: './unidade-detalhes.component.html',
  styleUrls: ['./unidade-detalhes.component.css']
})
export class UnidadeDetalhesComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  readonly unidadeStore = inject(UnidadeStore);
  readonly faturamentoStore = inject(FaturamentoStore);

  private unidadeId = '';

  readonly unidade = computed(() =>
    this.unidadeStore.unidades().find(u => u.id === this.unidadeId) ?? null
  );

  readonly todosLancamentos = computed(() =>
    this.faturamentoStore.historico().flatMap(dia =>
      dia.parciais.map(p => ({
        id: p.id,
        data: dia.data,
        valor: p.valor,
        origem: p.origem
      }))
    )
  );

  readonly totalFaturado = computed(() =>
    this.unidade()?.faturamentoAcumuladoMes ?? 0
  );

  readonly percentualMeta = computed(() => {
    const meta = this.unidade()?.metaMensal ?? 0;
    return meta > 0 ? (this.totalFaturado() / meta) * 100 : 0;
  });

  readonly saldoRestante = computed(() =>
    Math.max(0, (this.unidade()?.metaMensal ?? 0) - this.totalFaturado())
  );

  readonly mediaDiariaNecessaria = computed(() => {
    const hoje = new Date();
    const diasNoMes = new Date(hoje.getFullYear(), hoje.getMonth() + 1, 0).getDate();
    const diasRestantes = Math.max(1, diasNoMes - hoje.getDate() + 1);
    return this.saldoRestante() / diasRestantes;
  });

  ngOnInit(): void {
    this.unidadeId = this.route.snapshot.paramMap.get('id') ?? '';
    if (!this.unidadeId) {
      this.voltar();
      return;
    }

    if (this.unidadeStore.unidades().length === 0) {
      this.unidadeStore.listar().subscribe();
    }
    this.faturamentoStore.listarPorUnidade(this.unidadeId).subscribe();
  }

  salvarFaturamento(event: NovoFaturamentoEvent): void {
    // Gera uma janela de 1 minuto baseada na hora atual para evitar conflito de sobreposição
    const agora = new Date();
    const hh = String(agora.getHours()).padStart(2, '0');
    const mm = String(agora.getMinutes()).padStart(2, '0');
    const ss = String(agora.getSeconds()).padStart(2, '0');

    const inicio = new Date(`${event.data}T${hh}:${mm}:${ss}`);
    const fim = new Date(inicio.getTime() + 60_000);

    this.faturamentoStore
      .adicionarParcial(this.unidadeId, event.data, {
        valor: event.valor,
        horaInicio: inicio.toISOString(),
        horaFim: fim.toISOString(),
        origem: 'AVULSO'
      })
      .subscribe({
        next: () => {
          this.faturamentoStore.listarPorUnidade(this.unidadeId).subscribe();
          this.unidadeStore.listar().subscribe();
        }
      });
  }

  voltar(): void {
    this.router.navigate(['/dashboard']);
  }

  irParaEscalas(): void {
    this.router.navigate(['/unidades', this.unidadeId, 'escalas']);
  }
}
