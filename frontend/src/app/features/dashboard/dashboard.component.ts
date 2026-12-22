import { CurrencyPipe, DecimalPipe } from '@angular/common';
import {
  Component,
  ElementRef,
  OnDestroy,
  computed,
  effect,
  inject,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import {
  BarController,
  BarElement,
  CategoryScale,
  Chart,
  Legend,
  LinearScale,
  Tooltip,
} from 'chart.js';
import { FaturamentoStore } from '../../core/faturamentos/faturamento.store';
import { UnidadeResponse } from '../../core/unidades/unidade.models';
import { UnidadeStore } from '../../core/unidades/unidade.store';
import { LayoutStore } from '../../layout/layout.store';
import { OpcaoPaleta, ThemeStore } from '../../core/theme/theme.store';

Chart.register(BarController, BarElement, CategoryScale, LinearScale, Tooltip, Legend);

type Classificacao = 'ALTA' | 'MEDIA' | 'BAIXA';
type Tendencia = 'SUBINDO' | 'CAINDO' | 'ESTAVEL';


interface FaixaStatus {
  min: number;
  cor: string;
  corTexto: string;
  corPonto: string;
  texto: string;
}

/** ✅ Faixas unificadas — mudar aqui reflete em todos os helpers */
const FAIXAS_STATUS: FaixaStatus[] = [
  { min: 150, cor: 'bg-purple-100 text-purple-800', corTexto: 'text-purple-700', corPonto: 'bg-purple-400', texto: 'Excelente' },
  { min: 120, cor: 'bg-indigo-100 text-indigo-800', corTexto: 'text-indigo-700', corPonto: 'bg-indigo-400', texto: 'Ótimo' },
  { min: 100, cor: 'bg-green-100 text-green-800', corTexto: 'text-green-700', corPonto: 'bg-green-400', texto: 'Meta Batida' },
  { min: 80, cor: 'bg-blue-100 text-blue-800', corTexto: 'text-blue-600', corPonto: 'bg-blue-400', texto: 'Quase Lá' },
  { min: 60, cor: 'bg-yellow-100 text-yellow-800', corTexto: 'text-yellow-600', corPonto: 'bg-yellow-400', texto: 'Em Andamento' },
  { min: 40, cor: 'bg-orange-100 text-orange-800', corTexto: 'text-orange-600', corPonto: 'bg-orange-400', texto: 'Atenção' },
  { min: 20, cor: 'bg-red-100 text-red-800', corTexto: 'text-red-600', corPonto: 'bg-red-400', texto: 'Crítico' },
  { min: 0, cor: 'bg-slate-100 text-slate-600', corTexto: 'text-slate-500', corPonto: 'bg-slate-400', texto: 'Iniciando' },
];

const FAIXAS_PROGRESSO: { min: number; cor: string }[] = [
  { min: 150, cor: 'bg-purple-600' },
  { min: 120, cor: 'bg-indigo-600' },
  { min: 100, cor: 'bg-green-600' },
  { min: 80, cor: 'bg-green-500' },
  { min: 60, cor: 'bg-yellow-500' },
  { min: 40, cor: 'bg-orange-500' },
  { min: 20, cor: 'bg-red-500' },
  { min: 0, cor: 'bg-red-600' },
];

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [ReactiveFormsModule, CurrencyPipe, DecimalPipe],
  host: {
    '(document:keydown.escape)': 'fecharModais()',
  },
  templateUrl: './dashboard.component.html',
  styleUrls: ['./dashboard.component.css'],
})
export class DashboardComponent implements OnDestroy {
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder);
  readonly unidadeStore = inject(UnidadeStore);
  readonly faturamentoStore = inject(FaturamentoStore);
  readonly layoutStore = inject(LayoutStore);

  readonly themeStore = inject(ThemeStore);

  /** ✅ `Math` exposto como propriedade (sem usar `Math.min` no template) */
  readonly Math = Math;

  readonly comparativoCanvas = viewChild<ElementRef<HTMLCanvasElement>>('comparativoCanvas');
  private comparativoChart?: Chart;

  readonly hojeIso = new Date().toLocaleDateString('en-CA');
  readonly mesSelecionado = this.layoutStore.mesSelecionado;
  readonly termoBusca = signal('');
  readonly filtroStatus = signal<'ATIVAS' | 'INATIVAS'>('ATIVAS');


  readonly modalAtivo = signal<'nova-operacao' | 'lancamento-rapido' | null>(null);
  readonly modalAberto = computed(() => this.modalAtivo() === 'nova-operacao');
  readonly modalLancamentoAberto = computed(() => this.modalAtivo() === 'lancamento-rapido');
  readonly reativandoId = signal<string | null>(null);

  readonly unidadesAtivas = computed(() =>
    this.unidadeStore.unidades().filter((u) => u.isAtivo),
  );

  readonly totalAtivas = computed(() => this.unidadesAtivas().length);
  readonly totalInativas = computed(
    () => this.unidadeStore.unidades().filter((u) => !u.isAtivo).length,
  );

  readonly unidadesFiltradas = computed(() => {
    const termo = this.termoBusca().trim().toLowerCase();
    return this.unidadeStore.unidades().filter((u) => {
      const correspondeStatus = this.filtroStatus() === 'ATIVAS' ? u.isAtivo : !u.isAtivo;
      if (!correspondeStatus) return false;
      if (!termo) return true;
      return (
        u.nome.toLowerCase().includes(termo) ||
        (u.descricao?.toLowerCase().includes(termo) ?? false) ||
        (u.endereco?.toLowerCase().includes(termo) ?? false)
      );
    });
  });

  readonly formUnidade = this.fb.nonNullable.group({
    nome: ['', Validators.required],
    descricao: [''],
    endereco: [''],
    metaMensal: [null as number | null, [Validators.required, Validators.min(0.01)]],
    possuiControleVagas: [false],
  });


  readonly formLancamentoRapido = this.fb.nonNullable.group({
    unidadeId: ['', Validators.required],
    valor: [null as number | null, [Validators.required, Validators.min(0.01)]],
    data: [this.hojeIso, Validators.required],
  });

  readonly mesCompetenciaLabel = computed(() => {
    const [ano, mes] = this.mesSelecionado().split('-').map(Number);
    if (!ano || !mes) return this.mesSelecionado();
    return new Date(ano, mes - 1, 1).toLocaleDateString('pt-BR', {
      month: 'long',
      year: 'numeric',
    });
  });

constructor() {
    // 1. Gráfico: reage às unidades ativas, ao modo Claro/Escuro e à variação de cor
    effect(() => {
      const ativas = this.unidadesAtivas();
      const canvas = this.comparativoCanvas()?.nativeElement;
      const dark = this.themeStore.isDark();
      const paleta = this.themeStore.paletaAtual();

      if (!canvas || ativas.length === 0) {
        this.comparativoChart?.destroy();
        this.comparativoChart = undefined;
        return;
      }

      untracked(() => this.renderComparativoChart(canvas, ativas, dark, paleta));
    });

    // 2. Recarrega dados ao trocar o mês de competência
    effect(() => {
      const mes = this.mesSelecionado();
      untracked(() => this.carregarDados(mes));
    });

    // 3. Ações rápidas vindas da sidebar (sem duplicação)
    effect(() => {
      const acao = this.layoutStore.acaoDashboard();
      if (!acao) return;

      untracked(() => {
        if (acao === 'NOVA_OPERACAO') {
          this.abrirModalNovaOperacao();
        } else if (acao === 'LANCAR_FATURAMENTO') {
          this.abrirModalLancamentoRapido();
        }
        this.layoutStore.limparAcao();
      });
    });

    // 4. Trava a rolagem enquanto houver modal aberto
    effect((onCleanup) => {
      const temModal = this.modalAtivo() !== null;
      if (!temModal) return;

      const mainEl = document.getElementById('main-content');
      const prevMainOverflow = mainEl?.style.overflowY ?? '';
      const prevBodyOverflow = document.body.style.overflow;

      if (mainEl) mainEl.style.overflowY = 'hidden';
      document.body.style.overflow = 'hidden';

      onCleanup(() => {
        if (mainEl) mainEl.style.overflowY = prevMainOverflow;
        document.body.style.overflow = prevBodyOverflow;
      });
    });
  }

  ngOnDestroy(): void {
    this.comparativoChart?.destroy();
  }

  carregarDados(mesRef = this.mesSelecionado()): void {
    const [ano, mes] = mesRef.split('-').map(Number);
    this.unidadeStore.listar(ano, mes).subscribe({ error: () => { } });
    this.unidadeStore.obterResumoGeral(ano, mes).subscribe({ error: () => { } });
  }



  atualizarBusca(event: Event): void {
    this.termoBusca.set((event.target as HTMLInputElement).value);
  }

  selecionar(op: UnidadeResponse): void {
    this.abrirOperacaoPorId(op.id);
  }

  abrirOperacaoPorId(id: string): void {
    this.unidadeStore.selecionarUnidade(id);
    this.router.navigate(['/unidades', id]);
  }

  criarUnidade(): void {
    if (this.formUnidade.invalid) {
      this.formUnidade.markAllAsTouched();
      return;
    }
    const raw = this.formUnidade.getRawValue();

    this.unidadeStore
      .criar({
        ...raw,
        metaMensal: Number(String(raw.metaMensal).replace(',', '.')),
        dataInicio: this.hojeIso,
      })
      .subscribe({
        next: () => {
          this.formUnidade.reset({
            nome: '',
            descricao: '',
            endereco: '',
            metaMensal: null,
            possuiControleVagas: false,
          });
          this.modalAtivo.set(null  );
          this.carregarDados();
        },
      });
  }

  reativarUnidade(op: UnidadeResponse, event: Event): void {
    event.stopPropagation();
    if (this.reativandoId()) return;
    this.reativandoId.set(op.id);
    this.unidadeStore.reativar(op.id).subscribe({
      next: () => {
        this.reativandoId.set(null);
        this.carregarDados();
      },
      error: () => this.reativandoId.set(null),
    });
  }

  abrirModalNovaOperacao(): void {
    this.modalAtivo.set('nova-operacao');
  }

  abrirModalLancamentoRapido(): void {
    const ativas = this.unidadesAtivas();
    if (ativas.length === 0) return;

    this.faturamentoStore.limparFaturamento();
    this.formLancamentoRapido.reset({
      unidadeId: ativas[0].id,
      valor: null,
      data: new Date().toLocaleDateString('en-CA'),
    });
    this.modalAtivo.set('lancamento-rapido');
  }

  fecharModalLancamentoRapido(): void {
    this.modalAtivo.set(null);
    this.faturamentoStore.limparFaturamento();
  }

  fecharModais(): void {
    this.modalAtivo.set(null);
    this.faturamentoStore.limparFaturamento();
  }

  salvarLancamentoRapido(): void {
    if (this.formLancamentoRapido.invalid || this.faturamentoStore.carregando()) {
      this.formLancamentoRapido.markAllAsTouched();
      return;
    }

    const { unidadeId, valor, data } = this.formLancamentoRapido.getRawValue();
    const valorNumerico = Number(String(valor).replace(',', '.'));
    if (!Number.isFinite(valorNumerico) || valorNumerico <= 0) return;

    const agora = new Date();
    const hh = String(agora.getHours()).padStart(2, '0');
    const mm = String(agora.getMinutes()).padStart(2, '0');
    const ss = String(agora.getSeconds()).padStart(2, '0');

    const inicio = new Date(`${data}T${hh}:${mm}:${ss}`);
    const fim = new Date(inicio.getTime() + 60_000);

    this.faturamentoStore
      .adicionarParcial(unidadeId!, data, {
        valor: valorNumerico,
        horaInicio: inicio.toISOString(),
        horaFim: fim.toISOString(),
        origem: 'AVULSO',
      })
      .subscribe({
        next: () => {
          this.modalAtivo.set(null);
          this.faturamentoStore.limparFaturamento();
          this.carregarDados();
        },
      });
  }

  // ============================================================
  // Helpers unificados
  // ============================================================

  private faixaDe(percentual: number): FaixaStatus {
    return FAIXAS_STATUS.find((f) => percentual >= f.min) ?? FAIXAS_STATUS[FAIXAS_STATUS.length - 1];
  }

  getCorClassificacao(classificacao: Classificacao | string): string {
    if (classificacao === 'ALTA') return 'bg-emerald-100 text-emerald-700';
    if (classificacao === 'MEDIA') return 'bg-amber-100 text-amber-700';
    return 'bg-rose-100 text-rose-700';
  }

  getTextoClassificacao(classificacao: Classificacao | string): string {
    if (classificacao === 'ALTA') return 'Previsão Alta';
    if (classificacao === 'MEDIA') return 'Previsão Média';
    return 'Previsão Baixa';
  }

  getCorTendencia(tendencia: Tendencia | string): string {
    if (tendencia === 'SUBINDO') return 'bg-emerald-50 text-emerald-700';
    if (tendencia === 'CAINDO') return 'bg-rose-50 text-rose-700';
    return 'bg-slate-100 text-slate-600';
  }

  getCorProgresso(percentual: number): string {
    return (FAIXAS_PROGRESSO.find((f) => percentual >= f.min) ?? FAIXAS_PROGRESSO[FAIXAS_PROGRESSO.length - 1]).cor;
  }

  getCorTextoPercentual(percentual: number): string {
    return this.faixaDe(percentual).corTexto;
  }

  getTextoPercentual(percentual: number): string {
    if (percentual > 100) return `${Math.round(percentual)}% (Ultrapassou)`;
    return `${Math.round(percentual)}%`;
  }

  getCorStatus(op: UnidadeResponse): string {
    if (!op.isAtivo) return 'bg-slate-100 text-slate-600';
    return this.faixaDe(op.percentualAtingido).cor;
  }

  getCorPontoStatus(op: UnidadeResponse): string {
    if (!op.isAtivo) return 'bg-slate-400';
    return this.faixaDe(op.percentualAtingido).corPonto;
  }

  getTextoStatus(op: UnidadeResponse): string {
    if (!op.isAtivo) return 'Inativa';
    return this.faixaDe(op.percentualAtingido).texto;
  }

  /** ✅ Largura segura da barra (evita `Math.min` no template) */
  larguraBarra(percentual: number): number {
    return Math.min(Math.max(percentual, 0), 100);
  }

  /** ✅ Helper para validação visível */
  campoUnidadeInvalido(campo: string): boolean {
    const c = this.formUnidade.get(campo);
    return !!c && c.invalid && (c.dirty || c.touched);
  }

  campoLancamentoInvalido(campo: string): boolean {
    const c = this.formLancamentoRapido.get(campo);
    return !!c && c.invalid && (c.dirty || c.touched);
  }

  // ============================================================
  // Chart.js
  // ============================================================

  private renderComparativoChart(
    canvas: HTMLCanvasElement,
    ativas: UnidadeResponse[],
    dark: boolean,
    paleta: OpcaoPaleta,
  ): void {
    this.comparativoChart?.destroy();

    const corTexto = dark ? '#cbd5e1' : '#475569';
    const corTicksY = dark ? '#94a3b8' : '#64748b';
    const corGrade = dark ? 'rgba(148, 163, 184, 0.14)' : 'rgba(148, 163, 184, 0.18)';

    // Acumulado usa a cor escolhida pelo usuário; Projeção troca para azul-celeste se a paleta já for Esmeralda
    const corAcumulado = dark ? paleta.corClara : paleta.corPrincipal;
    const corProjecao =
      paleta.id === 'emerald'
        ? dark ? '#38bdf8' : '#0284c7'
        : dark ? '#34d399' : '#16a34a';

    this.comparativoChart = new Chart(canvas, {
      type: 'bar',
      data: {
        labels: ativas.map((u) => u.nome),
        datasets: [
          {
            label: 'Meta Mensal',
            data: ativas.map((u) => u.metaMensal),
            backgroundColor: dark ? 'rgba(148, 163, 184, 0.28)' : 'rgba(148, 163, 184, 0.45)',
            borderColor: dark ? '#64748b' : '#94a3b8',
            borderWidth: 1,
            borderRadius: 6,
          },
          {
            label: 'Acumulado',
            data: ativas.map((u) => u.faturamentoAcumuladoMes),
            backgroundColor: `${corAcumulado}D9`,
            borderColor: corAcumulado,
            borderWidth: 1,
            borderRadius: 6,
          },
          {
            label: 'Projeção',
            data: ativas.map((u) => u.projecaoFaturamento),
            backgroundColor: `${corProjecao}CC`,
            borderColor: corProjecao,
            borderWidth: 1,
            borderRadius: 6,
          },
        ],
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        animation: { duration: 600, easing: 'easeOutQuart' },
        plugins: {
          legend: {
            position: 'bottom',
            labels: {
              usePointStyle: true,
              pointStyle: 'circle',
              padding: 16,
              color: corTexto,
            },
          },
          tooltip: {
            backgroundColor: dark ? 'rgba(2, 6, 23, 0.95)' : 'rgba(15, 23, 42, 0.92)',
            borderColor: dark ? 'rgba(148, 163, 184, 0.25)' : 'transparent',
            borderWidth: dark ? 1 : 0,
            titleColor: '#f8fafc',
            bodyColor: '#e2e8f0',
            padding: 10,
            cornerRadius: 10,
            callbacks: {
              label: (ctx) => {
                const valor = Number(ctx.parsed.y ?? 0);
                return ` ${ctx.dataset.label}: ${valor.toLocaleString('pt-BR', {
                  style: 'currency',
                  currency: 'BRL',
                })}`;
              },
            },
          },
        },
        scales: {
          x: {
            grid: { display: false },
            ticks: { color: corTexto },
          },
          y: {
            beginAtZero: true,
            grid: { color: corGrade },
            ticks: {
              color: corTicksY,
              callback: (value) =>
                Number(value).toLocaleString('pt-BR', {
                  style: 'currency',
                  currency: 'BRL',
                  maximumFractionDigits: 0,
                }),
            },
          },
        },
      },
    });
  }

}
