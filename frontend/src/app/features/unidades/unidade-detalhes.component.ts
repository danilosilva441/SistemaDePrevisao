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
import { Subscription } from 'rxjs';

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

  private routeSub?: Subscription;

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
    this.routeSub = this.route.paramMap.subscribe((params) => {
      const id = params.get('id') ?? '';
      if (!id) {
        this.voltar();
        return;
      }
      this.unidadeId = id;
      this.carregarDetalhes();
    });
  }

  ngOnDestroy(): void {
    this.lineChart?.destroy();
    this.barChart?.destroy();
    this.unidadeStore.limparDetalhes();
    this.routeSub?.unsubscribe();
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

  readonly mesSelecionado = signal(new Date().toLocaleDateString('en-CA').slice(0, 7)); // yyyy-MM


  mudarMes(event: Event): void {
    const valor = (event.target as HTMLInputElement).value;
    if (valor) {
      this.mesSelecionado.set(valor);
      this.carregarDetalhes();
    }
  }

  readonly modalMetaAberto = signal(false);
  readonly valorNovaMeta = signal<number>(0);

  abrirModalMeta(): void {
    const op = this.unidadeStore.detalhes();
    if (!op) return;
    this.valorNovaMeta.set(op.metaMensal);
    this.modalMetaAberto.set(true);
  }

  salvarMetaDoMes(): void {
    const valor = Number(this.valorNovaMeta());
    if (Number.isNaN(valor) || valor <= 0) return;

    const [ano, mes] = this.mesSelecionado().split('-').map(Number);
    this.unidadeStore.definirMetaMensal(this.unidadeId, ano, mes, valor).subscribe({
      next: () => {
        this.modalMetaAberto.set(false);
        this.carregarDetalhes();
        this.unidadeStore.listar().subscribe();
      },
    });
  }

  alternarStatusUnidade(): void {
    const op = this.unidadeStore.detalhes();
    if (!op) return;

    if (op.isAtivo) {
      if (!confirm(`Deseja desativar a operação "${op.nome}"?`)) return;
      this.unidadeStore.desativar(op.id).subscribe({
        next: () => this.carregarDetalhes(),
      });
    } else {
      this.unidadeStore.reativar(op.id).subscribe({
        next: () => this.carregarDetalhes(),
      });
    }
  }

  readonly diasSemanaOpcoes = [
    { valor: 0, label: 'Dom' },
    { valor: 1, label: 'Seg' },
    { valor: 2, label: 'Ter' },
    { valor: 3, label: 'Qua' },
    { valor: 4, label: 'Qui' },
    { valor: 5, label: 'Sex' },
    { valor: 6, label: 'Sáb' },
  ];

  readonly modalFuncionamentoAberto = signal(false);
  readonly diasSelecionados = signal<number[]>([1, 2, 3, 4, 5, 6]);
  readonly horarioAberturaEdit = signal('08:00');
  readonly horarioFechamentoEdit = signal('18:00');

  abrirModalFuncionamento(): void {
    const op = this.unidadeStore.detalhes();
    if (!op) return;

    const dias = (op.diasFuncionamento || '1,2,3,4,5,6')
      .split(',')
      .map((d) => Number(d.trim()))
      .filter((n) => !Number.isNaN(n) && n >= 0 && n <= 6);

    this.diasSelecionados.set(dias);
    this.horarioAberturaEdit.set((op.horarioAbertura || '08:00').slice(0, 5));
    this.horarioFechamentoEdit.set((op.horarioFechamento || '18:00').slice(0, 5));
    this.modalFuncionamentoAberto.set(true);
  }

  toggleDiaFuncionamento(dia: number): void {
    this.diasSelecionados.update((atual) =>
      atual.includes(dia)
        ? atual.filter((d) => d !== dia)
        : [...atual, dia].sort((a, b) => a - b)
    );
  }

  salvarFuncionamento(): void {
    const dias = this.diasSelecionados();
    if (dias.length === 0) return;

    const normalizarHora = (h: string) => (h.length === 5 ? `${h}:00` : h);

    this.unidadeStore
      .atualizarFuncionamento(this.unidadeId, {
        diasFuncionamento: dias.join(','),
        horarioAbertura: normalizarHora(this.horarioAberturaEdit()),
        horarioFechamento: normalizarHora(this.horarioFechamentoEdit()),
      })
      .subscribe({
        next: () => {
          this.modalFuncionamentoAberto.set(false);
          this.carregarDetalhes();
          this.unidadeStore.listar().subscribe();
          this.unidadeStore.obterResumoGeral().subscribe();
        },
      });
  }

  formatarDiasFuncionamento(diasStr: string): string {
    const nomes = ['Dom', 'Seg', 'Ter', 'Qua', 'Qui', 'Sex', 'Sáb'];
    return (diasStr || '')
      .split(',')
      .map((d) => nomes[Number(d.trim())])
      .filter(Boolean)
      .join(', ');
  }

    readonly exportandoCsv = signal(false);

  exportarCsv(): void {
    const op = this.unidadeStore.detalhes();
    if (!op || this.exportandoCsv()) return;

    const [ano, mes] = this.mesSelecionado().split('-').map(Number);
    this.exportandoCsv.set(true);

    this.unidadeStore.exportarCsv(this.unidadeId, ano, mes).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const link = document.createElement('a');
        const nomeSeguro = op.nome
          .normalize('NFD')
          .replace(/[\u0300-\u036f]/g, '')
          .replace(/[^a-zA-Z0-9]+/g, '-')
          .replace(/^-|-$/g, '')
          .toLowerCase();

        link.href = url;
        link.download = `relatorio-${nomeSeguro}-${ano}-${String(mes).padStart(2, '0')}.csv`;
        link.click();
        URL.revokeObjectURL(url);

        this.exportandoCsv.set(false);
      },
      error: () => {
        this.exportandoCsv.set(false);
        alert('Não foi possível exportar o relatório deste mês.');
      },
    });
  }

}
