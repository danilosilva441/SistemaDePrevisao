import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import {
  Component,
  ElementRef,
  OnDestroy,
  OnInit,
  computed,
  effect,
  inject,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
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
import { Subscription } from 'rxjs';
import { FaturamentoStore } from '../../core/faturamentos/faturamento.store';
import { PontoGraficoDiarioDto } from '../../core/unidades/unidade.models';
import { UnidadeStore } from '../../core/unidades/unidade.store';
import { SalvarTarifarioRequest } from '../../core/vagas/vagas.models';
import { VagasService } from '../../core/vagas/vagas.service';
import { LayoutStore } from '../../layout/layout.store';
import { UnidadeVagasComponent } from '../vagas/unidade-vagas.component';
import { FaturamentoFormComponent, NovoFaturamentoEvent } from './faturamento-form.component';
import { OpcaoPaleta, ThemeStore } from '../../core/theme/theme.store';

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
  imports: [CurrencyPipe, DatePipe, DecimalPipe, FormsModule, FaturamentoFormComponent, UnidadeVagasComponent],
  templateUrl: './unidade-detalhes.component.html',
  styleUrls: ['./unidade-detalhes.component.css'],
})
export class UnidadeDetalhesComponent implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly vagasService = inject(VagasService);
  readonly unidadeStore = inject(UnidadeStore);
  readonly faturamentoStore = inject(FaturamentoStore);
  readonly layoutStore = inject(LayoutStore);

  readonly themeStore = inject(ThemeStore);

  readonly lineCanvas = viewChild<ElementRef<HTMLCanvasElement>>('lineCanvas');
  readonly barCanvas = viewChild<ElementRef<HTMLCanvasElement>>('barCanvas');

  private lineChart?: Chart;
  private barChart?: Chart;
  private routeSub?: Subscription;

  private readonly unidadeId = signal('');
  readonly mesSelecionado = this.layoutStore.mesSelecionado;

  readonly mesCompetenciaLabel = computed(() => {
    const [ano, mes] = this.mesSelecionado().split('-').map(Number);
    if (!ano || !mes) return this.mesSelecionado();
    return new Date(ano, mes - 1, 1).toLocaleDateString('pt-BR', {
      month: 'long',
      year: 'numeric',
    });
  });

  readonly abaAtiva = signal<'geral' | 'vagas'>('geral');
  readonly alternandoControleVagas = signal(false);

  // Modal de Tarifário e Mensalistas
  readonly modalTarifarioAberto = signal(false);
  readonly salvandoTarifario = signal(false);
  readonly erroTarifario = signal<string | null>(null);
  readonly cobraRotativo = signal(true);
  readonly cobraDiaria = signal(false);

  formTarifario: SalvarTarifarioRequest = {
    valorPrimeiraHora: 10,
    valorHoraAdicional: 4,
    valorDiaria: 30,
    horasDiaria: 12,
    toleranciaMinutos: 15,
    observacoes: '',
    planosMensalistas: [],
  };

  readonly modalMetaAberto = signal(false);
  readonly valorNovaMeta = signal<number>(0);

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

  readonly exportandoCsv = signal(false);

  constructor() {
    // Recarrega automaticamente quando mudar a unidade na URL OU o mês na sidebar
    effect(() => {
      const id = this.unidadeId();
      const mes = this.mesSelecionado();
      if (!id) return;

      untracked(() => this.carregarDetalhes(id, mes));
    });

    // Atualiza gráficos quando mudam os detalhes, os canvas, o modo Dark ou a paleta
    effect(() => {
      const detalhes = this.unidadeStore.detalhes();
      const lCanvas = this.lineCanvas()?.nativeElement;
      const bCanvas = this.barCanvas()?.nativeElement;
      const dark = this.themeStore.isDark();
      const paleta = this.themeStore.paletaAtual();

      if (!detalhes || !lCanvas) {
        this.lineChart?.destroy();
        this.lineChart = undefined;
      } else {
        untracked(() =>
          this.renderLineChart(lCanvas, detalhes.serieGrafico, detalhes.metaMensal, dark, paleta),
        );
      }

      if (!detalhes || !bCanvas) {
        this.barChart?.destroy();
        this.barChart = undefined;
      } else {
        untracked(() => this.renderBarChart(bCanvas, detalhes.serieGrafico, dark, paleta));
      }
    });
  }

  ngOnInit(): void {
    this.routeSub = this.route.paramMap.subscribe((params) => {
      const id = params.get('id') ?? '';
      if (!id) {
        this.voltar();
        return;
      }
      this.abaAtiva.set('geral');
      this.unidadeId.set(id);
    });
  }

  ngOnDestroy(): void {
    this.lineChart?.destroy();
    this.barChart?.destroy();
    this.unidadeStore.limparDetalhes();
    this.routeSub?.unsubscribe();
  }

  private getAnoMes(): [number, number] {
    const [ano, mes] = this.mesSelecionado().split('-').map(Number);
    return [ano, mes];
  }

  private carregarDetalhes(id = this.unidadeId(), mesRef = this.mesSelecionado()): void {
    if (!id) return;
    const [ano, mes] = mesRef.split('-').map(Number);
    this.unidadeStore.obterDetalhes(id, ano, mes).subscribe();
  }

  // ---- Gráficos (harmonizados com o tema DS SysTech) ----

  private renderLineChart(
    canvas: HTMLCanvasElement,
    serie: PontoGraficoDiarioDto[],
    meta: number,
    dark: boolean,
    paleta: OpcaoPaleta,
  ): void {
    this.lineChart?.destroy();
    if (serie.length === 0) return;

    const corTexto = dark ? '#cbd5e1' : '#475569';
    const corTicks = dark ? '#94a3b8' : '#64748b';
    const corGrade = dark ? 'rgba(148, 163, 184, 0.14)' : 'rgba(148, 163, 184, 0.18)';

    const corLinha = dark ? '#34d399' : '#22c55e';
    const corMeta = paleta.id === 'rose'
      ? dark ? '#fbbf24' : '#d97706'
      : dark ? '#fb7185' : '#f43f5e';

    this.lineChart = new Chart(canvas, {
      type: 'line',
      data: {
        labels: serie.map((p) => p.label),
        datasets: [
          {
            label: 'Progresso Acumulado',
            data: serie.map((p) => p.valorAcumulado),
            borderColor: corLinha,
            backgroundColor: dark ? 'rgba(52, 211, 153, 0.16)' : 'rgba(34, 197, 94, 0.12)',
            borderWidth: 2.5,
            pointRadius: 3,
            pointBackgroundColor: corLinha,
            fill: true,
            tension: 0.35,
          },
          {
            label: 'Meta Mensal',
            data: serie.map(() => meta),
            borderColor: corMeta,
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
        animation: { duration: 600, easing: 'easeOutQuart' },
        plugins: {
          legend: {
            position: 'bottom',
            labels: {
              usePointStyle: true,
              pointStyle: 'circle',
              padding: 14,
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
            ticks: { color: corTicks },
          },
          y: {
            beginAtZero: true,
            grid: { color: corGrade },
            ticks: {
              color: corTicks,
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

  private renderBarChart(
    canvas: HTMLCanvasElement,
    serie: PontoGraficoDiarioDto[],
    dark: boolean,
    paleta: OpcaoPaleta,
  ): void {
    this.barChart?.destroy();
    if (serie.length === 0) return;

    const corTexto = dark ? '#cbd5e1' : '#475569';
    const corTicks = dark ? '#94a3b8' : '#64748b';
    const corGrade = dark ? 'rgba(148, 163, 184, 0.14)' : 'rgba(148, 163, 184, 0.18)';
    const corBarra = dark ? paleta.corClara : paleta.corPrincipal;

    this.barChart = new Chart(canvas, {
      type: 'bar',
      data: {
        labels: serie.map((p) => p.label),
        datasets: [
          {
            label: 'Faturamento Diário',
            data: serie.map((p) => p.valorDia),
            backgroundColor: `${corBarra}D1`,
            borderColor: corBarra,
            borderWidth: 1,
            borderRadius: 6,
          },
        ],
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        animation: false,
        plugins: {
          legend: {
            position: 'bottom',
            labels: {
              usePointStyle: true,
              pointStyle: 'circle',
              padding: 14,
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
            ticks: { color: corTicks },
          },
          y: {
            beginAtZero: true,
            grid: { color: corGrade },
            ticks: {
              color: corTicks,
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

  // ---- Controle de Vagas ----

  alternarControleVagas(): void {
    const op = this.unidadeStore.detalhes();
    if (!op || this.alternandoControleVagas()) return;

    const novoEstado = !op.possuiControleVagas;
    this.alternandoControleVagas.set(true);

    this.vagasService.atualizarControleVagas(op.id, novoEstado).subscribe({
      next: () => {
        this.alternandoControleVagas.set(false);
        if (!novoEstado && this.abaAtiva() === 'vagas') {
          this.abaAtiva.set('geral');
        }
        const [ano, mes] = this.getAnoMes();
        this.carregarDetalhes();
        this.unidadeStore.listar(ano, mes).subscribe();
      },
      error: () => {
        this.alternandoControleVagas.set(false);
        alert('Não foi possível alterar o controle de vagas.');
      },
    });
  }

  // ---- Tarifário e Planos de Mensalistas ----

  abrirModalTarifario(): void {
    const op = this.unidadeStore.detalhes();
    if (!op) return;

    const temTarifa = op.tarifa !== null;
    const possuiRotativo = temTarifa ? op.tarifa!.valorPrimeiraHora > 0 : true;
    const possuiDiaria = temTarifa ? op.tarifa!.valorDiaria > 0 : false;

    this.cobraRotativo.set(possuiRotativo);
    this.cobraDiaria.set(possuiDiaria);
    this.erroTarifario.set(null);

    this.formTarifario = {
      valorPrimeiraHora: op.tarifa?.valorPrimeiraHora ?? 10,
      valorHoraAdicional: op.tarifa?.valorHoraAdicional ?? 4,
      valorDiaria: op.tarifa?.valorDiaria ?? 0,
      horasDiaria: possuiDiaria ? (op.tarifa?.horasDiaria ?? 12) : 0,
      toleranciaMinutos: possuiRotativo ? (op.tarifa?.toleranciaMinutos ?? 15) : 0,
      observacoes: op.tarifa?.observacoes ?? '',
      planosMensalistas:
        op.planosMensalistas.length > 0
          ? op.planosMensalistas.map((p) => ({
            nome: p.nome,
            valorMensal: p.valorMensal,
            quantidadeAtivos: p.quantidadeAtivos,
            ativo: p.ativo,
          }))
          : [
            { nome: 'Mensalista Padrão', valorMensal: 190, quantidadeAtivos: 0, ativo: true },
          ],
    };

    this.modalTarifarioAberto.set(true);
  }

  aoAlternarCobraRotativo(ativo: boolean): void {
    this.cobraRotativo.set(ativo);
    if (!ativo) {
      this.formTarifario.valorPrimeiraHora = 0;
      this.formTarifario.valorHoraAdicional = 0;
      this.formTarifario.toleranciaMinutos = 0;
    } else if (this.formTarifario.toleranciaMinutos === 0) {
      this.formTarifario.toleranciaMinutos = 15;
    }
  }

  aoAlternarCobraDiaria(ativo: boolean): void {
    this.cobraDiaria.set(ativo);
    if (ativo) {
      if (!this.formTarifario.horasDiaria || this.formTarifario.horasDiaria < 1) {
        this.formTarifario.horasDiaria = 12;
      }
    } else {
      this.formTarifario.valorDiaria = 0;
      this.formTarifario.horasDiaria = 0;
    }
  }

  salvarTarifario(): void {
    const numeroOuZero = (v: unknown): number => {
      if (v === null || v === undefined || v === '') return 0;
      const n = Number(String(v).replace(',', '.'));
      return Number.isFinite(n) ? n : 0;
    };

    const valorPrimeiraHora = this.cobraRotativo() ? numeroOuZero(this.formTarifario.valorPrimeiraHora) : 0;
    const valorHoraAdicional = this.cobraRotativo() ? numeroOuZero(this.formTarifario.valorHoraAdicional) : 0;
    const toleranciaMinutos = this.cobraRotativo() ? Math.trunc(numeroOuZero(this.formTarifario.toleranciaMinutos)) : 0;

    if (this.cobraRotativo() && valorPrimeiraHora <= 0) {
      this.erroTarifario.set('Informe o valor da 1ª hora ou desmarque a cobrança rotativa.');
      return;
    }

    if (this.cobraRotativo() && (toleranciaMinutos < 0 || toleranciaMinutos > 120)) {
      this.erroTarifario.set('A tolerância deve estar entre 0 e 120 minutos.');
      return;
    }

    const valorDiaria = this.cobraDiaria() ? numeroOuZero(this.formTarifario.valorDiaria) : 0;
    const horasDiaria = this.cobraDiaria() ? Math.trunc(numeroOuZero(this.formTarifario.horasDiaria)) : 0;

    if (this.cobraDiaria() && valorDiaria <= 0) {
      this.erroTarifario.set('Informe o valor da diária ou desmarque a cobrança de diária.');
      return;
    }

    if (this.cobraDiaria() && (horasDiaria < 1 || horasDiaria > 24)) {
      this.erroTarifario.set('As horas da diária devem estar entre 1 e 24.');
      return;
    }

    const planosPreenchidos = this.formTarifario.planosMensalistas
      .filter((p) => p.nome.trim().length > 0)
      .map((p) => ({
        nome: p.nome.trim(),
        valorMensal: numeroOuZero(p.valorMensal),
        quantidadeAtivos: Math.max(0, Math.trunc(numeroOuZero(p.quantidadeAtivos))),
        ativo: Boolean(p.ativo),
      }));

    const planoInvalido = planosPreenchidos.find((p) => p.valorMensal <= 0);
    if (planoInvalido) {
      this.erroTarifario.set(`Informe um valor mensal maior que zero para "${planoInvalido.nome}".`);
      return;
    }

    const payload: SalvarTarifarioRequest = {
      valorPrimeiraHora,
      valorHoraAdicional,
      valorDiaria,
      horasDiaria,
      toleranciaMinutos,
      observacoes: this.formTarifario.observacoes?.trim() || null,
      planosMensalistas: planosPreenchidos,
    };

    this.salvandoTarifario.set(true);
    this.erroTarifario.set(null);

    this.vagasService.salvarTarifario(this.unidadeId(), payload).subscribe({
      next: () => {
        this.salvandoTarifario.set(false);
        this.modalTarifarioAberto.set(false);
        this.carregarDetalhes();
      },
      error: (err: HttpErrorResponse) => {
        this.salvandoTarifario.set(false);
        this.erroTarifario.set(this.extrairMensagemErro(err, 'Não foi possível salvar o tarifário.'));
      },
    });
  }

  adicionarPlanoMensalista(): void {
    this.formTarifario.planosMensalistas = [
      ...this.formTarifario.planosMensalistas,
      { nome: '', valorMensal: 190, quantidadeAtivos: 0, ativo: true },
    ];
  }

  removerPlanoMensalista(indice: number): void {
    this.formTarifario.planosMensalistas = this.formTarifario.planosMensalistas.filter(
      (_, i) => i !== indice
    );
  }

  private extrairMensagemErro(err: HttpErrorResponse, padrao: string): string {
    const corpo = err.error as
      | { detail?: string; title?: string; errors?: Record<string, string[]> }
      | null;

    if (corpo?.errors) {
      const mensagens = Object.entries(corpo.errors)
        .flatMap(([campo, msgs]) => msgs.map((m) => `${campo}: ${m}`));
      if (mensagens.length > 0) return mensagens.join(' | ');
    }

    return corpo?.detail ?? corpo?.title ?? padrao;
  }

  // ---- Faturamentos, Metas e Funcionamento ----

  salvarFaturamento(event: NovoFaturamentoEvent): void {
    const agora = new Date();
    const hh = String(agora.getHours()).padStart(2, '0');
    const mm = String(agora.getMinutes()).padStart(2, '0');
    const ss = String(agora.getSeconds()).padStart(2, '0');

    const inicio = new Date(`${event.data}T${hh}:${mm}:${ss}`);
    const fim = new Date(inicio.getTime() + 60_000);

    this.faturamentoStore
      .adicionarParcial(this.unidadeId(), event.data, {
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

    this.faturamentoStore.removerParcial(this.unidadeId(), data, parcialId).subscribe({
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
    this.router.navigate(['/unidades', this.unidadeId(), 'escalas']);
  }

  voltar(): void {
    this.router.navigate(['/dashboard']);
  }

  abrirModalMeta(): void {
    const op = this.unidadeStore.detalhes();
    if (!op) return;
    this.valorNovaMeta.set(op.metaMensal);
    this.modalMetaAberto.set(true);
  }

  salvarMetaDoMes(): void {
    const valor = Number(this.valorNovaMeta());
    if (Number.isNaN(valor) || valor <= 0) return;

    const [ano, mes] = this.getAnoMes();
    this.unidadeStore.definirMetaMensal(this.unidadeId(), ano, mes, valor).subscribe({
      next: () => {
        this.modalMetaAberto.set(false);
        this.carregarDetalhes();
        this.unidadeStore.listar(ano, mes).subscribe();
      },
    });
  }

  alternarStatusUnidade(): void {
    const op = this.unidadeStore.detalhes();
    if (!op) return;

    const [ano, mes] = this.getAnoMes();

    if (op.isAtivo) {
      if (!confirm(`Deseja desativar a operação "${op.nome}"?`)) return;
      this.unidadeStore.desativar(op.id).subscribe({
        next: () => {
          this.carregarDetalhes();
          this.unidadeStore.listar(ano, mes).subscribe();
        },
      });
    } else {
      this.unidadeStore.reativar(op.id).subscribe({
        next: () => {
          this.carregarDetalhes();
          this.unidadeStore.listar(ano, mes).subscribe();
        },
      });
    }
  }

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
    const [ano, mes] = this.getAnoMes();

    this.unidadeStore
      .atualizarFuncionamento(this.unidadeId(), {
        diasFuncionamento: dias.join(','),
        horarioAbertura: normalizarHora(this.horarioAberturaEdit()),
        horarioFechamento: normalizarHora(this.horarioFechamentoEdit()),
      })
      .subscribe({
        next: () => {
          this.modalFuncionamentoAberto.set(false);
          this.carregarDetalhes();
          this.unidadeStore.listar(ano, mes).subscribe();
          this.unidadeStore.obterResumoGeral(ano, mes).subscribe();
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

  exportarCsv(): void {
    const op = this.unidadeStore.detalhes();
    if (!op || this.exportandoCsv()) return;

    const [ano, mes] = this.getAnoMes();
    this.exportandoCsv.set(true);

    this.unidadeStore.exportarCsv(this.unidadeId(), ano, mes).subscribe({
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
