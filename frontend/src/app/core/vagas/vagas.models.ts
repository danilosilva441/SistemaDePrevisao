export enum TipoVaga {
  Comum = 1,
  PcD = 2,
  CargaDescarga = 3,
  MensalistaRotativa = 4,
  VisitanteRotativa = 5
}

export const TIPO_VAGA_OPCOES: ReadonlyArray<{ valor: TipoVaga; label: string }> = [
  { valor: TipoVaga.Comum, label: 'Comum (Sala/Empresa)' },
  { valor: TipoVaga.PcD, label: 'PcD (Pessoa com Deficiência)' },
  { valor: TipoVaga.CargaDescarga, label: 'Carga / Descarga' },
  { valor: TipoVaga.MensalistaRotativa, label: 'Mensalista Rotativa' },
  { valor: TipoVaga.VisitanteRotativa, label: 'Visitante Rotativa' }
];

export interface VagaItemResponse {
  id: string;
  numero: number;
  localizacao: string;
  sala: string;
  empresa: string;
  tipo: TipoVaga;
  atualizadoEm: string;
}

export interface VagaConsolidadaItemResponse {
  localizacao: string;
  sala: string;
  empresa: string;
  tipo: TipoVaga;
  vagasIntervalo: string;
  quantidadeVagas: number;
  numeros: number[];
}

export interface CorLocalizacaoResponse {
  localizacao: string;
  corFundoHex: string;
  ordemExibicao: number;
}

export interface GrupoLocalizacaoResponse {
  localizacao: string;
  corFundoHex: string;
  ordemExibicao: number;
  totalVagas: number;
  linhas: VagaConsolidadaItemResponse[];
}

export interface ResumoVagasResponse {
  totalVagas: number;
  totalPcd: number;
  totalCargaDescarga: number;
  totalRotativas: number;
  totalSalas: number;
}

export interface PainelVagasResponse {
  unidadeId: string;
  nomeUnidade: string;
  resumo: ResumoVagasResponse;
  cores: CorLocalizacaoResponse[];
  consolidado: GrupoLocalizacaoResponse[];
  vagasIndividuais: VagaItemResponse[];
}

export interface CriarVagasRequest {
  localizacao: string;
  sala: string;
  empresa: string;
  tipo: TipoVaga;
  numeroInicial: number;
  numeroFinal?: number | null;
}

export interface AtualizarVagaRequest {
  numero: number;
  localizacao: string;
  sala: string;
  empresa: string;
  tipo: TipoVaga;
}

export interface AtualizarLoteSalaRequest {
  localizacaoAtual: string;
  salaAtual: string;
  empresaAtual: string;
  novaEmpresa: string;
  novaSala?: string | null;
  novaLocalizacao?: string | null;
  novoTipo?: TipoVaga | null;
}

export interface SalvarPaletaCoresRequest {
  cores: CorLocalizacaoResponse[];
}

export interface ResultadoImportacaoVagasResponse {
  totalImportadas: number;
  duplicadasIgnoradas: number;
  linhasIgnoradas: number;
  localizacoesIdentificadas: string[];
}

export interface PaletaPresetResponse {
  codigo: string;
  nome: string;
  coresPadrao: Record<string, string>;
}

// --- Tarifário e Mensalistas ---

export interface TarifaOperacaoDto {
  valorPrimeiraHora: number;
  valorHoraAdicional: number;
  valorDiaria: number;
  horasDiaria: number;
  toleranciaMinutos: number;
  observacoes: string | null;
}

export interface PlanoMensalistaDto {
  id: string;
  nome: string;
  valorMensal: number;
  quantidadeAtivos: number;
  ativo: boolean;
  receitaMensalEstimada: number;
}

export interface TarifarioUnidadeResponse {
  unidadeId: string;
  tarifa: TarifaOperacaoDto | null;
  planosMensalistas: PlanoMensalistaDto[];
  totalMensalistasAtivos: number;
  receitaRecorrenteMensalistas: number;
}

export interface PlanoMensalistaInput {
  nome: string;
  valorMensal: number;
  quantidadeAtivos: number;
  ativo: boolean;
}

export interface SalvarTarifarioRequest {
  valorPrimeiraHora: number;
  valorHoraAdicional: number;
  valorDiaria: number;
  horasDiaria: number;
  toleranciaMinutos: number;
  observacoes: string | null;
  planosMensalistas: PlanoMensalistaInput[];
}

export interface AnaliseTarifariaPrevisaoDto {
  receitaRecorrenteMensalistas: number;
  totalMensalistasAtivos: number;
  ticketMedioMensalista: number;
  percentualMetaPorMensalistas: number;
  metaRotativoMensal: number;
  metaDiariaRotativo: number;
  diariasEquivalentesDiaRestante: number | null;
  primeirasHorasEquivalentesDiaRestante: number | null;
  ticketsDuasHorasEquivalentesDiaRestante: number | null;
}
