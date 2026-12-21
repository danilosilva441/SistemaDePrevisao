import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import {
  AtualizarLoteSalaRequest,
  AtualizarVagaRequest,
  CorLocalizacaoResponse,
  CriarVagasRequest,
  PainelVagasResponse,
  PaletaPresetResponse,
  TIPO_VAGA_OPCOES,
  TipoVaga,
  VagaConsolidadaItemResponse,
  VagaItemResponse
} from '../../core/vagas/vagas.models';
import { VagasService } from '../../core/vagas/vagas.service';

@Component({
  selector: 'app-unidade-vagas',
  standalone: true,
  imports: [FormsModule],
  templateUrl: './unidade-vagas.component.html',
  styleUrls: ['./unidade-vagas.component.css']
})
export class UnidadeVagasComponent {
  private readonly vagasService = inject(VagasService);
  private readonly route = inject(ActivatedRoute);

  readonly unidadeIdInput = input<string | null>(null);
  readonly unidadeId = computed(
    () => this.unidadeIdInput() ?? this.route.snapshot.paramMap.get('id') ?? ''
  );

  readonly tipoOpcoes = TIPO_VAGA_OPCOES;
  readonly painel = signal<PainelVagasResponse | null>(null);
  readonly paletasProntas = signal<PaletaPresetResponse[]>([]);
  readonly busca = signal('');
  readonly modoVisualizacao = signal<'consolidado' | 'individual'>('consolidado');

  readonly carregando = signal(false);
  readonly salvando = signal(false);
  readonly importando = signal(false);
  readonly exportandoPdf = signal(false);
  readonly exportandoExcel = signal(false);

  readonly mensagemSucesso = signal<string | null>(null);
  readonly mensagemErro = signal<string | null>(null);

  readonly modalCriarAberto = signal(false);
  readonly modalLoteAberto = signal(false);
  readonly modalEditarVagaAberto = signal(false);
  readonly modalPaletaAberto = signal(false);

  formCriar: CriarVagasRequest = {
    localizacao: 'Térreo',
    sala: '',
    empresa: '',
    tipo: TipoVaga.Comum,
    numeroInicial: 1,
    numeroFinal: null
  };

  formLote: AtualizarLoteSalaRequest = {
    localizacaoAtual: '',
    salaAtual: '',
    empresaAtual: '',
    novaEmpresa: '',
    novaSala: '',
    novaLocalizacao: '',
    novoTipo: TipoVaga.Comum
  };

  vagaEmEdicaoId = '';
  formVaga: AtualizarVagaRequest = {
    numero: 1,
    localizacao: '',
    sala: '',
    empresa: '',
    tipo: TipoVaga.Comum
  };

  coresEdicao: CorLocalizacaoResponse[] = [];

  constructor() {
    effect(() => {
      const id = this.unidadeId();
      if (id) {
        untracked(() => {
          this.carregarPainel();
          this.carregarPaletasProntas();
        });
      }
    });
  }

  carregarPainel(): void {
    const id = this.unidadeId();
    if (!id) return;

    this.carregando.set(true);
    this.vagasService.obterPainel(id, this.busca()).subscribe({
      next: (res) => {
        this.painel.set(res);
        this.carregando.set(false);
      },
      error: (err: HttpErrorResponse) => {
        this.exibirErro(err, 'Erro ao carregar vagas da operação.');
        this.carregando.set(false);
      }
    });
  }

  carregarPaletasProntas(): void {
    const id = this.unidadeId();
    if (!id) return;

    this.vagasService.listarPaletasProntas(id).subscribe({
      next: (res) => this.paletasProntas.set(res),
      error: () => this.paletasProntas.set([])
    });
  }

  limparBusca(): void {
    this.busca.set('');
    this.carregarPainel();
  }

  obterCorLinha(tipo: TipoVaga, corPadraoPavimento: string): string {
    if (tipo === TipoVaga.PcD) return '#FEF08A';
    if (tipo === TipoVaga.CargaDescarga) return '#FED7AA';
    return corPadraoPavimento;
  }

  ehDestaque(tipo: TipoVaga): boolean {
    return tipo === TipoVaga.PcD || tipo === TipoVaga.CargaDescarga;
  }

  rotuloTipo(tipo: TipoVaga): string {
    return this.tipoOpcoes.find((t) => t.valor === tipo)?.label ?? 'Comum';
  }

  abrirModalCriar(): void {
    this.formCriar = {
      localizacao: this.painel()?.cores[0]?.localizacao ?? 'Térreo',
      sala: '',
      empresa: '',
      tipo: TipoVaga.Comum,
      numeroInicial: (this.painel()?.resumo.totalVagas ?? 0) + 1,
      numeroFinal: null
    };
    this.modalCriarAberto.set(true);
  }

  salvarCriacao(): void {
    this.salvando.set(true);
    this.vagasService.criarVagas(this.unidadeId(), this.formCriar).subscribe({
      next: (criadas) => {
        this.salvando.set(false);
        this.modalCriarAberto.set(false);
        this.exibirSucesso(`${criadas.length} vaga(s) adicionada(s) com sucesso.`);
        this.carregarPainel();
      },
      error: (err: HttpErrorResponse) => {
        this.salvando.set(false);
        this.exibirErro(err, 'Não foi possível adicionar as vagas.');
      }
    });
  }

  abrirModalLote(linha: VagaConsolidadaItemResponse): void {
    this.formLote = {
      localizacaoAtual: linha.localizacao,
      salaAtual: linha.sala,
      empresaAtual: linha.empresa,
      novaEmpresa: linha.empresa,
      novaSala: linha.sala,
      novaLocalizacao: linha.localizacao,
      novoTipo: linha.tipo
    };
    this.modalLoteAberto.set(true);
  }

  salvarLote(): void {
    this.salvando.set(true);
    this.vagasService.atualizarLoteSala(this.unidadeId(), this.formLote).subscribe({
      next: (res) => {
        this.salvando.set(false);
        this.modalLoteAberto.set(false);
        this.exibirSucesso(`${res.vagasAtualizadas} vaga(s) atualizada(s) em lote.`);
        this.carregarPainel();
      },
      error: (err: HttpErrorResponse) => {
        this.salvando.set(false);
        this.exibirErro(err, 'Não foi possível atualizar o grupo.');
      }
    });
  }

  abrirModalEditarVaga(vaga: VagaItemResponse): void {
    this.vagaEmEdicaoId = vaga.id;
    this.formVaga = {
      numero: vaga.numero,
      localizacao: vaga.localizacao,
      sala: vaga.sala,
      empresa: vaga.empresa,
      tipo: vaga.tipo
    };
    this.modalEditarVagaAberto.set(true);
  }

  salvarVagaIndividual(): void {
    this.salvando.set(true);
    this.vagasService.atualizarVaga(this.unidadeId(), this.vagaEmEdicaoId, this.formVaga).subscribe({
      next: () => {
        this.salvando.set(false);
        this.modalEditarVagaAberto.set(false);
        this.exibirSucesso('Vaga atualizada com sucesso.');
        this.carregarPainel();
      },
      error: (err: HttpErrorResponse) => {
        this.salvando.set(false);
        this.exibirErro(err, 'Não foi possível atualizar a vaga.');
      }
    });
  }

  excluirVaga(vaga: VagaItemResponse): void {
    if (!confirm(`Remover a vaga nº ${vaga.numero} (${vaga.empresa})?`)) return;

    this.vagasService.removerVaga(this.unidadeId(), vaga.id).subscribe({
      next: () => {
        this.exibirSucesso(`Vaga nº ${vaga.numero} removida.`);
        this.carregarPainel();
      },
      error: (err: HttpErrorResponse) => this.exibirErro(err, 'Não foi possível remover a vaga.')
    });
  }

  abrirModalPaleta(): void {
    const coresAtuais = this.painel()?.cores ?? [];
    this.coresEdicao = coresAtuais.map((c) => ({ ...c }));
    this.modalPaletaAberto.set(true);
  }

  aplicarPreset(preset: PaletaPresetResponse): void {
    const coresFallback = Object.values(preset.coresPadrao);
    this.coresEdicao = this.coresEdicao.map((item, idx) => {
      const chave = Object.keys(preset.coresPadrao).find(
        (k) => k.toLowerCase() === item.localizacao.toLowerCase()
      );
      const novaCor = chave
        ? preset.coresPadrao[chave]
        : coresFallback[idx % Math.max(1, coresFallback.length)] ?? item.corFundoHex;
      return { ...item, corFundoHex: novaCor };
    });
  }

  salvarPaleta(): void {
    this.salvando.set(true);
    this.vagasService.salvarPaletaCores(this.unidadeId(), { cores: this.coresEdicao }).subscribe({
      next: () => {
        this.salvando.set(false);
        this.modalPaletaAberto.set(false);
        this.exibirSucesso('Paleta de cores salva. PDF e Excel já usarão o novo visual.');
        this.carregarPainel();
      },
      error: (err: HttpErrorResponse) => {
        this.salvando.set(false);
        this.exibirErro(err, 'Não foi possível salvar a paleta.');
      }
    });
  }

  onSelecionarExcel(event: Event): void {
    const inputEl = event.target as HTMLInputElement;
    const arquivo = inputEl.files?.[0];
    if (!arquivo) return;

    const totalAtual = this.painel()?.resumo.totalVagas ?? 0;
    if (totalAtual > 0 && !confirm(`Importar "${arquivo.name}" substituirá as ${totalAtual} vagas atuais desta operação. Deseja continuar?`)) {
      inputEl.value = '';
      return;
    }

    this.importando.set(true);
    this.vagasService.importarExcel(this.unidadeId(), arquivo).subscribe({
      next: (res) => {
        this.importando.set(false);
        inputEl.value = '';
        this.exibirSucesso(
          `${res.totalImportadas} vagas importadas em ${res.localizacoesIdentificadas.join(', ')}.`
        );
        this.carregarPainel();
      },
      error: (err: HttpErrorResponse) => {
        this.importando.set(false);
        inputEl.value = '';
        this.exibirErro(err, 'Erro ao importar planilha Excel.');
      }
    });
  }

  baixarPdf(): void {
    this.exportandoPdf.set(true);
    this.vagasService.exportarPdf(this.unidadeId()).subscribe({
      next: (blob) => {
        this.exportandoPdf.set(false);
        this.dispararDownload(blob, `Vagas-${this.painel()?.nomeUnidade ?? 'Operacao'}.pdf`);
      },
      error: (err: HttpErrorResponse) => {
        this.exportandoPdf.set(false);
        this.exibirErro(err, 'Erro ao gerar PDF.');
      }
    });
  }

  baixarExcel(): void {
    this.exportandoExcel.set(true);
    this.vagasService.exportarExcel(this.unidadeId()).subscribe({
      next: (blob) => {
        this.exportandoExcel.set(false);
        this.dispararDownload(blob, `Vagas-${this.painel()?.nomeUnidade ?? 'Operacao'}.xlsx`);
      },
      error: (err: HttpErrorResponse) => {
        this.exportandoExcel.set(false);
        this.exibirErro(err, 'Erro ao gerar planilha Excel.');
      }
    });
  }

  private dispararDownload(blob: Blob, nomeArquivo: string): void {
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = nomeArquivo;
    link.click();
    URL.revokeObjectURL(url);
  }

  private exibirSucesso(msg: string): void {
    this.mensagemErro.set(null);
    this.mensagemSucesso.set(msg);
  }

  private exibirErro(err: HttpErrorResponse, padrao: string): void {
    this.mensagemSucesso.set(null);
    const detalhe = err.error?.detail ?? err.error?.title ?? padrao;
    this.mensagemErro.set(detalhe);
  }
}
