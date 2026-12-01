export enum TipoEscala {
  CincoPorDois = 1,
  DozePorTrintaESeis = 2,
  SeisPorUm = 3,
}

export enum TipoAusencia {
  Ferias = 1,
  FolgaExtra = 2,
  Atestado = 3,
  Falta = 4,
  Trabalho = 5,
}

export interface AusenciaResponse {
  id: string;
  tipo: TipoAusencia;
  dataInicio: string; // yyyy-MM-dd
  dataFim: string;    // yyyy-MM-dd
  observacao?: string;
}

export interface FuncionarioResponse {
  id: string;
  unidadeId: string;
  nome: string;
  cargo: string;
  tipoEscala: TipoEscala;
  horarioEntrada: string; // HH:mm:ss
  horarioSaida: string;   // HH:mm:ss
  dataInicioCiclo: string; // yyyy-MM-dd
  diasFolgaSemana: string; // ex: "0,6"
  ausencias: AusenciaResponse[];
}

export interface CriarFuncionarioRequest {
  nome: string;
  cargo: string;
  tipoEscala: TipoEscala;
  horarioEntrada: string;
  horarioSaida: string;
  dataInicioCiclo: string;
  diasFolgaSemana?: string;
}

export interface RegistrarAusenciaRequest {
  tipo: TipoAusencia;
  dataInicio: string;
  dataFim: string;
  observacao?: string;
}
