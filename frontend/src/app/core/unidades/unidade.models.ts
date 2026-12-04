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

export interface UnidadeDetalhesResponse {
  id: string;
  nome: string;
  descricao?: string;
  endereco?: string;
  metaMensal: number;
  totalFaturadoMes: number;
  projecaoFaturamento: number;
  percentualMeta: number;
  saldoRestante: number;
  mediaDiariaNecessaria: number;
  totalRegistros: number;
  isAtivo: boolean;
  serieGrafico: PontoGraficoDiarioDto[];
  lancamentos: LancamentoResumoDto[];
}
