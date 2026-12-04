import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { Component, ElementRef, OnDestroy, OnInit, effect, inject, signal, viewChild } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import {
  BarController,
  BarElement,
  CategoryScale,
  Chart,
  Filler,
  Legend,
  LineController,
  LineElement,
  LinearScale,
  PointElement,
  Tooltip,
} from 'chart.js';
import { FaturamentoStore } from '../../core/faturamentos/faturamento.store';
import { PontoGraficoDiarioDto } from '../../core/unidades/unidade.models';
import { UnidadeStore } from '../../core/unidades/unidade.store';
import { FaturamentoFormComponent, NovoFaturamentoEvent } from './faturamento-form.component';

Chart.register(
  BarController,
  BarElement,
  LineController,
  LineElement,
  PointElement,
  CategoryScale,
  LinearScale,
  Tooltip,
  Legend,
  Filler
);

@Component({
  selector: 'app-unidade-detalhes',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, DecimalPipe, FaturamentoFormComponent],
  templateUrl: './unidade-detalhes.component.html',
  styleUrls: ['./unidade-detalhes.component.css'],
})
export class UnidadeDetalhesComponent implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  readonly unidadeStore = inject(UnidadeStore);
  readonly faturamentoStore = inject(FaturamentoStore);

  readonly lineCanvas = viewChild<ElementRef<HTMLCanvasElement>>('lineCanvas');
  readonly barCanvas = viewChild<ElementRef<HTMLCanvasElement>>('barCanvas');

  private lineChart?: Chart;
  private barChart?: Chart;
  private unidadeId = '';

  constructor() {
    effect(() => {
      const detalhes = this.unidadeStore.detalhes();
      const lCanvas = this.lineCanvas()?.nativeElement;
      const bCanvas = this.barCanvas()?.nativeElement;

      if (!detalhes) return;
      if (lCanvas) this.renderLineChart(lCanvas, detalhes.serieGrafico, detalhes.metaMensal);
      if (bCanvas) this.renderBarChart(bCanvas, detalhes.serieGrafico);
    });
  }

  ngOnInit(): void {
    this.unidadeId = this.route.snapshot.paramMap.get('id') ?? '';
    if (!this.unidadeId) {
      this.voltar();
      return;
    }

    this.carregarDetalhes();
  }

  ngOnDestroy(): void {
    this.lineChart?.destroy();
    this.barChart?.destroy();
    this.unidadeStore.limparDetalhes();
  }

  private carregarDetalhes(): void {
    const [ano, mes] = this.mesSelecionado().split('-').map(Number);
    this.unidadeStore.obterDetalhes(this.unidadeId, ano, mes).subscribe();
  }

  private renderLineChart(
    canvas: HTMLCanvasElement,
    serie: PontoGraficoDiarioDto[],
    meta: number
  ): void {
    this.lineChart?.destroy();
    if (serie.length === 0) return;

    this.lineChart = new Chart(canvas, {
      type: 'line',
      data: {
        labels: serie.map((p) => p.label),
        datasets: [
          {
            label: 'Progresso Acumulado',
            data: serie.map((p) => p.valorAcumulado),
            borderColor: '#10b981',
            backgroundColor: 'rgba(16, 185, 129, 0.12)',
            borderWidth: 2,
            fill: true,
            tension: 0.35,
          },
          {
            label: 'Meta Mensal',
            data: serie.map(() => meta),
            borderColor: '#ef4444',
            borderWidth: 2,
            borderDash: [5, 5],
            fill: false,
            pointRadius: 0,
          },
        ],
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        plugins: { legend: { position: 'bottom' } },
        scales: {
          y: {
            beginAtZero: true,
          },
        },
      },
    });
  }

  private renderBarChart(
    canvas: HTMLCanvasElement,
    serie: PontoGraficoDiarioDto[]
  ): void {
    this.barChart?.destroy();
    if (serie.length === 0) return;

    this.barChart = new Chart(canvas, {
      type: 'bar',
      data: {
        labels: serie.map((p) => p.label),
        datasets: [
          {
            label: 'Faturamento Diário',
            data: serie.map((p) => p.valorDia),
            backgroundColor: '#38bdf8',
            borderColor: '#0284c7',
            borderWidth: 1,
            borderRadius: 4,
          },
        ],
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        plugins: { legend: { position: 'bottom' } },
        scales: {
          y: {
            beginAtZero: true,
          },
        },
      },
    });
  }

  salvarFaturamento(event: NovoFaturamentoEvent): void {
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
        origem: 'AVULSO',
      })
      .subscribe({
        next: () => this.carregarDetalhes(),
      });
  }

  excluirFaturamento(data: string, parcialId: string): void {
    if (!confirm('Deseja excluir este lançamento de faturamento?')) return;

    this.faturamentoStore.removerParcial(this.unidadeId, data, parcialId).subscribe({
      next: () => this.carregarDetalhes(),
    });
  }

  excluirUnidade(): void {
    const op = this.unidadeStore.detalhes();
    if (!op) return;
    if (!confirm(`Tem certeza que deseja desativar a operação "${op.nome}"?`)) return;

    this.unidadeStore.desativar(op.id).subscribe({
      next: () => this.voltar(),
    });
  }

  irParaEscalas(): void {
    this.router.navigate(['/unidades', this.unidadeId, 'escalas']);
  }

  voltar(): void {
    this.router.navigate(['/dashboard']);
  }

  readonly mesSelecionado = signal(new Date().toISOString().slice(0, 7)); // yyyy-MM

  mudarMes(event: Event): void {
    const valor = (event.target as HTMLInputElement).value;
    if (valor) {
      this.mesSelecionado.set(valor);
      this.carregarDetalhes();
    }
  }


}
