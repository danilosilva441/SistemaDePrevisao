export interface CriarUnidadeRequest {
  nome: string;
  descricao?: string;
  endereco?: string;
  metaMensal: number;
  dataInicio?: string;
  dataFim?: string;
}

export interface UnidadeResponse {
  id: string;
  nome: string;
  descricao?: string;
  endereco?: string;
  metaMensal: number;
  projecaoFaturamento: number;
  faturamentoAcumuladoMes: number;
  percentualAtingido: number;
  dataInicio: string;
  dataFim?: string;
  isAtivo: boolean;
}

export interface LancamentoResumoDto {
  id: string;
  data: string; // yyyy-MM-dd
  valor: number;
  origem: string;
}

export interface PontoGraficoDiarioDto {
  data: string;
  label: string; // dd/MM
  valorDia: number;
  valorAcumulado: number;
}

export interface ResumoGeralResponse {
  totalOperacoesAtivas: number;
  metaTotalMes: number;
  acumuladoTotalMes: number;
  saldoRestanteTotal: number;
  projecaoTotalMes: number;
  percentualMetaGeral: number;
  percentualProjetadoGeral: number;
}

export interface AtualizarFuncionamentoRequest {
  diasFuncionamento: string;
  horarioAbertura: string;
  horarioFechamento: string;
}

export interface UnidadeDetalhesResponse {
  id: string;
  nome: string;
  descricao?: string | null;
  endereco?: string | null;
  diasFuncionamento: string;
  horarioAbertura: string;
  horarioFechamento: string;
  diasOperacionaisMes: number;
  diasOperacionaisRestantes: number;
  metaMensal: number;
  totalFaturadoMes: number;
  projecaoFaturamento: number;
  projecaoLinear: number;
  percentualMeta: number;
  percentualProjetado: number;
  saldoRestante: number;
  mediaDiariaRealizada: number;
  mediaDiariaNecessaria: number;
  tendencia: 'SUBINDO' | 'ESTAVEL' | 'CAINDO';
  variacaoTendenciaPercentual: number;
  nivelConfiancaPrevisao: 'BAIXA' | 'MEDIA' | 'ALTA';
  totalRegistros: number;
  isAtivo: boolean;
  serieGrafico: PontoGraficoDiarioDto[];
  lancamentos: LancamentoResumoDto[];
}
