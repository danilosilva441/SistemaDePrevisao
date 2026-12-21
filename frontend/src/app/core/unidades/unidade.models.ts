import {
  AnaliseTarifariaPrevisaoDto,
  PlanoMensalistaDto,
  TarifaOperacaoDto
} from '../vagas/vagas.models';


export interface CriarUnidadeRequest {
  nome: string;
  descricao?: string;
  endereco?: string;
  metaMensal: number;
  dataInicio?: string;
  dataFim?: string;
  possuiControleVagas?: boolean;

}

export interface UnidadeResponse {
  id: string;
  nome: string;
  descricao: string | null;
  endereco: string | null;
  metaMensal: number;
  projecaoFaturamento: number;
  faturamentoAcumuladoMes: number;
  percentualAtingido: number;
  dataInicio: string;
  dataFim: string | null;
  isAtivo: boolean;
  percentualProjetado: number;
  mediaDiariaRealizada: number;
  tendencia: 'SUBINDO' | 'CAINDO' | 'ESTAVEL' | string;
  possuiControleVagas?: boolean;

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

export interface OperacaoRankingDto {
  id: string;
  nome: string;
  metaMensal: number;
  faturamentoAcumuladoMes: number;
  projecaoFaturamento: number;
  percentualAtingido: number;
  percentualProjetado: number;
  tendencia: 'SUBINDO' | 'CAINDO' | 'ESTAVEL' | string;
}

export interface ResumoGeralResponse {
  totalOperacoesAtivas: number;
  metaTotalMes: number;
  acumuladoTotalMes: number;
  saldoRestanteTotal: number;
  projecaoTotalMes: number;
  percentualMetaGeral: number;
  percentualProjetadoGeral: number;
  ano: number;
  mes: number;
  diaReferencia: number;
  totalDiasMes: number;
  diasRestantesMes: number;
  totalOperacoes: number;
  mediaDiariaAtual: number;
  classificacaoPrevisao: 'ALTA' | 'MEDIA' | 'BAIXA' | string;
  topOperacoes: OperacaoRankingDto[];
  operacoesAtencao: OperacaoRankingDto[];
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
  totalFaturadoMesAnterior: number;
  variacaoMesAnteriorPercentual: number | null;
  comparativoMesAnteriorParcial: boolean;

  totalRegistros: number;
  isAtivo: boolean;
  serieGrafico: PontoGraficoDiarioDto[];
  lancamentos: LancamentoResumoDto[];

  possuiControleVagas: boolean;
tarifa: TarifaOperacaoDto | null;
planosMensalistas: PlanoMensalistaDto[];
analiseTarifaria: AnaliseTarifariaPrevisaoDto | null;

}


