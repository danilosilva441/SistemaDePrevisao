import {
  Component,
  ElementRef,
  HostListener,
  OnInit,
  computed,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { toPng } from 'html-to-image';
import {
  FuncionarioResponse,
  TipoAusencia,
  TipoEscala,
} from '../../core/escalas/escala.models';
import { EscalaStore } from '../../core/escalas/escala.store';
import { UnidadeStore } from '../../core/unidades/unidade.store';

interface DiaMes {
  dia: number;
  dataIso: string;
  semana: string;
  fimDeSemana: boolean;
}

interface StatusDia {
  sigla: string;
  classe: string;
  titulo: string;
}

@Component({
  selector: 'app-unidade-escalas',
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './unidade-escalas.component.html',
  styleUrls: ['./unidade-escalas.component.css'],
})
export class UnidadeEscalasComponent implements OnInit {
  readonly TipoAusencia = TipoAusencia;

  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder);
  readonly unidadeStore = inject(UnidadeStore);
  readonly escalaStore = inject(EscalaStore);


  readonly areaPrint = viewChild<ElementRef<HTMLElement>>('areaPrint');

  private unidadeId = '';
  readonly mesSelecionado = signal(new Date().toISOString().slice(0, 7));
  readonly modalFuncionarioAberto = signal(false);
  readonly funcionarioAusencia = signal<FuncionarioResponse | null>(null);
  readonly exportando = signal(false);

  /** ✅ Confirmação customizada (substitui confirm() nativo) */
  readonly confirmacaoRemocao = signal<FuncionarioResponse | null>(null);

  readonly unidade = computed(
    () => this.unidadeStore.unidades().find((u) => u.id === this.unidadeId) ?? null,
  );

  readonly tituloMes = computed(() => {
    const [ano, mes] = this.mesSelecionado().split('-').map(Number);
    return new Date(ano, mes - 1, 1).toLocaleDateString('pt-BR', {
      month: 'long',
      year: 'numeric',
    });
  });

  readonly diasDoMes = computed<DiaMes[]>(() => {
    const [ano, mes] = this.mesSelecionado().split('-').map(Number);
    const totalDias = new Date(ano, mes, 0).getDate();
    const nomesSemana = ['Dom', 'Seg', 'Ter', 'Qua', 'Qui', 'Sex', 'Sáb'];

    return Array.from({ length: totalDias }, (_, i) => {
      const dia = i + 1;
      const dt = new Date(ano, mes - 1, dia);
      const dow = dt.getDay();
      return {
        dia,
        dataIso: `${ano}-${String(mes).padStart(2, '0')}-${String(dia).padStart(2, '0')}`,
        semana: nomesSemana[dow],
        fimDeSemana: dow === 0 || dow === 6,
      };
    });
  });

  readonly formFuncionario = this.fb.nonNullable.group({
    nome: ['', Validators.required],
    cargo: ['Operador', Validators.required],
    tipoEscala: [TipoEscala.CincoPorDois, Validators.required],
    horarioEntrada: ['08:00', Validators.required],
    horarioSaida: ['17:00', Validators.required],
    dataInicioCiclo: [new Date().toLocaleDateString('en-CA'), Validators.required],
    diasFolgaSemana: ['0,6'],
  });

  readonly formAusencia = this.fb.nonNullable.group({
    tipo: [TipoAusencia.Ferias, Validators.required],
    dataInicio: [new Date().toLocaleDateString('en-CA'), Validators.required],
    dataFim: [new Date().toLocaleDateString('en-CA'), Validators.required],
    observacao: [''],
  });

  /** ✅ Escala atual do formulário (para esconder "Folgas" no 12x36) */
  readonly tipoEscalaSelecionado = computed(() => {
    return this.formFuncionario.controls.tipoEscala.value;
  });

  ngOnInit(): void {
    this.unidadeId = this.route.snapshot.paramMap.get('id') ?? '';
    if (!this.unidadeId) {
      this.router.navigate(['/dashboard']);
      return;
    }

    if (this.unidadeStore.unidades().length === 0) {
      this.unidadeStore.listar().subscribe();
    }
    this.escalaStore.listar(this.unidadeId).subscribe();
  }

  mudarMes(event: Event): void {
    const valor = (event.target as HTMLInputElement).value;
    if (valor) this.mesSelecionado.set(valor);
  }

  salvarFuncionario(): void {
    if (this.formFuncionario.invalid) {
      this.formFuncionario.markAllAsTouched();
      return;
    }
    const raw = this.formFuncionario.getRawValue();

    this.escalaStore
      .criarFuncionario(this.unidadeId, {
        ...raw,
        horarioEntrada:
          raw.horarioEntrada.length === 5
            ? `${raw.horarioEntrada}:00`
            : raw.horarioEntrada,
        horarioSaida:
          raw.horarioSaida.length === 5
            ? `${raw.horarioSaida}:00`
            : raw.horarioSaida,
      })
      .subscribe({
        next: () => {
          this.modalFuncionarioAberto.set(false);
          this.formFuncionario.reset({
            nome: '',
            cargo: 'Operador',
            tipoEscala: TipoEscala.CincoPorDois,
            horarioEntrada: '08:00',
            horarioSaida: '17:00',
            dataInicioCiclo: new Date().toLocaleDateString('en-CA'),
            diasFolgaSemana: '0,6',
          });
        },
      });
  }

  abrirModalAusencia(f: FuncionarioResponse): void {
    this.funcionarioAusencia.set(f);
  }

  salvarAusencia(): void {
    const func = this.funcionarioAusencia();
    if (!func || this.formAusencia.invalid) return;

    this.escalaStore
      .registrarAusencia(this.unidadeId, func.id, this.formAusencia.getRawValue())
      .subscribe({
        next: () => this.funcionarioAusencia.set(null),
      });
  }

  /** ✅ Abre confirmação customizada em vez de confirm() nativo */
  removerFuncionario(f: FuncionarioResponse): void {
    this.confirmacaoRemocao.set(f);
  }

  /** ✅ Confirma remoção */
  confirmarRemocao(): void {
    const f = this.confirmacaoRemocao();
    if (!f) return;
    this.escalaStore.desativarFuncionario(this.unidadeId, f.id).subscribe({
      next: () => {
        this.confirmacaoRemocao.set(null);
        this.fecharCalendario();
      },
    });
  }

  cancelarRemocao(): void {
    this.confirmacaoRemocao.set(null);
  }

  labelEscala(tipo: TipoEscala): string {
    if (tipo === TipoEscala.DozePorTrintaESeis) return '12x36';
    if (tipo === TipoEscala.SeisPorUm) return '6x1';
    return '5x2';
  }

  calcularStatusDia(f: FuncionarioResponse, dataIso: string): StatusDia {
    // 1. Ausências primeiro
    const ausencia = f.ausencias.find(
      (a) => dataIso >= a.dataInicio && dataIso <= a.dataFim,
    );
    if (ausencia) {
      if (ausencia.tipo === TipoAusencia.Ferias)
        return { sigla: 'FÉR', classe: 'bg-amber-100 text-amber-800', titulo: 'Férias' };
      if (ausencia.tipo === TipoAusencia.Atestado)
        return { sigla: 'AT', classe: 'bg-rose-100 text-rose-800', titulo: 'Atestado' };
      if (ausencia.tipo === TipoAusencia.FolgaExtra)
        return { sigla: 'FE', classe: 'bg-purple-100 text-purple-800', titulo: 'Folga Extra' };
      if (ausencia.tipo === TipoAusencia.Trabalho)
        return { sigla: 'T', classe: 'bg-emerald-50 text-emerald-700', titulo: 'Trabalho' };
      return { sigla: 'FLT', classe: 'bg-red-200 text-red-900', titulo: 'Falta' };
    }

    // 2. 12x36
    if (f.tipoEscala === TipoEscala.DozePorTrintaESeis) {
      const d1 = new Date(`${f.dataInicioCiclo}T12:00:00`);
      const d2 = new Date(`${dataIso}T12:00:00`);
      const diffDias = Math.round((d2.getTime() - d1.getTime()) / 86_400_000);
      const trabalha = diffDias >= 0 && diffDias % 2 === 0;
      return trabalha
        ? { sigla: 'T', classe: 'bg-emerald-50 text-emerald-700', titulo: 'Plantão 12x36' }
        : { sigla: 'F', classe: 'bg-slate-100 text-slate-400', titulo: 'Folga 12x36' };
    }

    // 3. 5x2 / 6x1
    const folgas = f.diasFolgaSemana
      .split(',')
      .map((s) => Number(s.trim()))
      .filter((n) => !Number.isNaN(n));
    const dow = new Date(`${dataIso}T12:00:00`).getDay();

    return folgas.includes(dow)
      ? { sigla: 'F', classe: 'bg-slate-100 text-slate-400', titulo: 'Folga' }
      : { sigla: 'T', classe: 'bg-emerald-50 text-emerald-700', titulo: 'Trabalho' };
  }

  /** ✅ Matriz pré-calculada (performance — evita recalcular no template) */
  readonly gradeMensal = computed<Map<string, Map<string, StatusDia>>>(() => {
    const mapa = new Map<string, Map<string, StatusDia>>();
    const dias = this.diasDoMes();
    for (const f of this.escalaStore.funcionarios()) {
      const linha = new Map<string, StatusDia>();
      for (const d of dias) {
        linha.set(d.dataIso, this.calcularStatusDia(f, d.dataIso));
      }
      mapa.set(f.id, linha);
    }
    return mapa;
  });

  /** Status para uma célula da grade geral */
  statusNaGrade(funcId: string, dataIso: string): StatusDia {
    return (
      this.gradeMensal().get(funcId)?.get(dataIso) ?? {
        sigla: '',
        classe: '',
        titulo: '',
      }
    );
  }

  async exportarImagem(): Promise<void> {
    const el = this.areaPrint()?.nativeElement;
    if (!el) return;

    this.exportando.set(true);
    try {
      // ✅ Captura largura total (tabela pode ser mais larga que o container)
      const dataUrl = await toPng(el, {
        backgroundColor: '#ffffff',
        pixelRatio: 2,
        width: el.scrollWidth,
        height: el.scrollHeight,
      });
      const link = document.createElement('a');
      link.download = `escala-${this.unidade()?.nome || 'unidade'}-${this.mesSelecionado()}.png`;
      link.href = dataUrl;
      link.click();
    } catch {
      // silencioso — pode adicionar toast
    } finally {
      this.exportando.set(false);
    }
  }

  voltar(): void {
    this.router.navigate(['/unidades', this.unidadeId]);
  }

  // ============ Pincel / drag-to-paint ============
  readonly pincelAtivo = signal<TipoAusencia | 'LIMPAR'>(TipoAusencia.Ferias);

  readonly arrastandoFuncId = signal<string | null>(null);
  readonly arrastandoInicio = signal<string | null>(null);
  readonly arrastandoFim = signal<string | null>(null);

  iniciarArraste(funcId: string, dataIso: string, event?: Event): void {
    event?.preventDefault();
    this.arrastandoFuncId.set(funcId);
    this.arrastandoInicio.set(dataIso);
    this.arrastandoFim.set(dataIso);
  }

  atualizarArraste(funcId: string, dataIso: string, event?: Event): void {
    if (this.arrastandoFuncId() === funcId) {
      event?.preventDefault();
      this.arrastandoFim.set(dataIso);
    }
  }

  finalizarArraste(): void {
    const funcId = this.arrastandoFuncId();
    const inicio = this.arrastandoInicio();
    const fim = this.arrastandoFim();

    this.arrastandoFuncId.set(null);
    this.arrastandoInicio.set(null);
    this.arrastandoFim.set(null);

    if (!funcId || !inicio || !fim) return;

    const [dataInicio, dataFim] = inicio <= fim ? [inicio, fim] : [fim, inicio];
    const pincel = this.pincelAtivo();

    if (pincel === 'LIMPAR') {
      this.escalaStore
        .limparAusencias(this.unidadeId, funcId, dataInicio, dataFim)
        .subscribe();
    } else {
      this.escalaStore
        .registrarAusencia(this.unidadeId, funcId, {
          tipo: pincel,
          dataInicio,
          dataFim,
        })
        .subscribe();
    }
  }

  /** ✅ Captura pointerup (funciona mouse + touch + caneta) */
  @HostListener('document:pointerup')
  onPointerUpGlobal(): void {
    if (this.arrastandoFuncId()) this.finalizarArraste();
  }

  /** ✅ Fecha modais com ESC */
  @HostListener('document:keydown.escape')
  onEsc(): void {
    if (this.confirmacaoRemocao()) {
      this.cancelarRemocao();
      return;
    }
    if (this.funcionarioEditandoId()) {
      this.fecharCalendario();
      return;
    }
    if (this.modalFuncionarioAberto()) {
      this.modalFuncionarioAberto.set(false);
    }
  }

  estaSelecionadoNoArraste(funcId: string, dataIso: string): boolean {
    if (this.arrastandoFuncId() !== funcId) return false;
    const inicio = this.arrastandoInicio();
    const fim = this.arrastandoFim();
    if (!inicio || !fim) return false;
    const [min, max] = inicio <= fim ? [inicio, fim] : [fim, inicio];
    return dataIso >= min && dataIso <= max;
  }

  readonly funcionarioEditandoId = signal<string | null>(null);

  readonly funcionarioEditando = computed(() => {
    const id = this.funcionarioEditandoId();
    if (!id) return null;
    return this.escalaStore.funcionarios().find((f) => f.id === id) ?? null;
  });

  /** ✅ Grade do calendário individual pré-calculada (performance) */
  readonly gradeIndividual = computed<Map<string, StatusDia>>(() => {
    const f = this.funcionarioEditando();
    if (!f) return new Map();
    const mapa = new Map<string, StatusDia>();
    for (const d of this.diasDoMes()) {
      mapa.set(d.dataIso, this.calcularStatusDia(f, d.dataIso));
    }
    return mapa;
  });

  statusIndividual(dataIso: string): StatusDia {
    return (
      this.gradeIndividual().get(dataIso) ?? {
        sigla: '',
        classe: '',
        titulo: '',
      }
    );
  }

  readonly celulasCalendario = computed<(DiaMes | null)[]>(() => {
    const dias = this.diasDoMes();
    if (dias.length === 0) return [];

    const [ano, mes] = this.mesSelecionado().split('-').map(Number);
    const primeiroDiaSemana = new Date(ano, mes - 1, 1).getDay();

    const vazios: null[] = Array(primeiroDiaSemana).fill(null);
    return [...vazios, ...dias];
  });

  abrirCalendario(f: FuncionarioResponse): void {
    this.funcionarioEditandoId.set(f.id);
  }

  fecharCalendario(): void {
    this.finalizarArraste();
    this.funcionarioEditandoId.set(null);
  }

  /** Helper: formata horário com fallback */
  formatarHora(h: string | null | undefined): string {
    return (h ?? '00:00').slice(0, 5);
  }

  /** Helper: valida campo do form de funcionário */
  campoFuncionarioInvalido(campo: string): boolean {
    const c = this.formFuncionario.get(campo);
    return !!c && c.invalid && (c.dirty || c.touched);
  }
}
