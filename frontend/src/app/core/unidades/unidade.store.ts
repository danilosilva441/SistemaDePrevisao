import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, catchError, tap, throwError } from 'rxjs';
import { CriarUnidadeRequest, UnidadeDetalhesResponse, UnidadeResponse, ResumoGeralResponse, AtualizarFuncionamentoRequest } from './unidade.models';

const UNIDADE_ATIVA_KEY = 'pf_unidade_ativa';

@Injectable({ providedIn: 'root' })
export class UnidadeStore {
  private readonly http = inject(HttpClient);

  // Signals de Estado
  private readonly _unidades = signal<UnidadeResponse[]>([]);
  private readonly _unidadeAtivaId = signal<string | null>(localStorage.getItem(UNIDADE_ATIVA_KEY));
  private readonly _carregando = signal<boolean>(false);
  private readonly _erro = signal<string | null>(null);
  private readonly _detalhes = signal<UnidadeDetalhesResponse | null>(null);

  // Signals Públicos Somente-Leitura
  readonly unidades = this._unidades.asReadonly();
  readonly carregando = this._carregando.asReadonly();
  readonly erro = this._erro.asReadonly();
  readonly detalhes = this._detalhes.asReadonly();

  // Computed Signal: Encontra o objeto completo da unidade ativa selecionada
  readonly unidadeAtiva = computed(() => {
    const id = this._unidadeAtivaId();
    if (!id) return null;
    return this._unidades().find(u => u.id === id) || null;
  });

  listar(ano?: number, mes?: number): Observable<UnidadeResponse[]> {
    this._carregando.set(true);
    this._erro.set(null);

    const params: Record<string, string> = {};
    if (ano && mes) {
      params['ano'] = ano.toString();
      params['mes'] = mes.toString();
    }

    return this.http.get<UnidadeResponse[]>('/api/unidades', { params }).pipe(
      tap((res) => {
        this._unidades.set(res);
        this._carregando.set(false);
      }),
      catchError((err) => this.tratarErro(err))
    );
  }

  obterResumoGeral(ano?: number, mes?: number): Observable<ResumoGeralResponse> {
    const params: Record<string, string> = {};
    if (ano && mes) {
      params['ano'] = ano.toString();
      params['mes'] = mes.toString();
    }

    return this.http
      .get<ResumoGeralResponse>('/api/unidades/resumo-geral', { params })
      .pipe(
        tap((res) => this._resumoGeral.set(res)),
        catchError((err) => this.tratarErro(err))
      );
  }


  criar(payload: CriarUnidadeRequest): Observable<UnidadeResponse> {
    this._carregando.set(true);
    this._erro.set(null);

    return this.http.post<UnidadeResponse>('/api/unidades', payload).pipe(
      tap((novaUnidade) => {
        // Atualiza a lista na memória e seleciona a nova unidade automaticamente
        this._unidades.update(lista => [...lista, novaUnidade]);
        this.selecionarUnidade(novaUnidade.id);
        this._carregando.set(false);
      }),
      catchError(err => this.tratarErro(err))
    );
  }

  selecionarUnidade(id: string): void {
    this._unidadeAtivaId.set(id);
    localStorage.setItem(UNIDADE_ATIVA_KEY, id);
  }

  limparErro(): void {
    this._erro.set(null);
  }

  private verificarSelecaoAutomatica(lista: UnidadeResponse[]): void {
    const idAtivoAtual = this._unidadeAtivaId();
    // Se não tem nenhuma ativa no localstorage, ou a que tem não existe mais, pega a primeira
    if (lista.length > 0 && (!idAtivoAtual || !lista.some(u => u.id === idAtivoAtual))) {
      this.selecionarUnidade(lista[0].id);
    }
  }

  private tratarErro(err: HttpErrorResponse): Observable<never> {
    this._carregando.set(false);
    // RFC 7807 (ProblemDetails)
    const problem = err.error;
    const mensagem = problem?.detail || 'Erro ao processar a requisição.';
    this._erro.set(mensagem);
    return throwError(() => err);
  }

  obterDetalhes(id: string, ano?: number, mes?: number): Observable<UnidadeDetalhesResponse> {
    this._carregando.set(true);
    const params: Record<string, string> = {};
    if (ano) params['ano'] = String(ano);
    if (mes) params['mes'] = String(mes);

    return this.http.get<UnidadeDetalhesResponse>(`/api/unidades/${id}/detalhes`, { params }).pipe(
      tap((res) => {
        this._detalhes.set(res);
        this._carregando.set(false);
      })
    );
  }

  limparDetalhes(): void {
    this._detalhes.set(null);
  }

  desativar(id: string): Observable<void> {
    this._carregando.set(true);
    return this.http.patch<void>(`/api/unidades/${id}/desativar`, {}).pipe(
      tap(() => {
        this._unidades.update((lista) =>
          lista.map((u) => (u.id === id ? { ...u, isAtivo: false } : u))
        );
        this._carregando.set(false);
      })
    );
  }

  definirMetaMensal(id: string, ano: number, mes: number, valor: number): Observable<void> {
    this._carregando.set(true);
    return this.http.put<void>(`/api/unidades/${id}/meta-mensal`, { ano, mes, valor }).pipe(
      tap(() => this._carregando.set(false))
    );
  }


  reativar(id: string): Observable<void> {
    this._carregando.set(true);
    return this.http.patch<void>(`/api/unidades/${id}/reativar`, {}).pipe(
      tap(() => {
        this._unidades.update((lista) =>
          lista.map((u) => (u.id === id ? { ...u, isAtivo: true } : u))
        );
        this._carregando.set(false);
      })
    );
  }

  // Dentro da classe UnidadeStore:
  private readonly _resumoGeral = signal<ResumoGeralResponse | null>(null);
  readonly resumoGeral = this._resumoGeral.asReadonly();


  atualizarFuncionamento(id: string, payload: AtualizarFuncionamentoRequest): Observable<void> {
    this._carregando.set(true);
    return this.http.put<void>(`/api/unidades/${id}/funcionamento`, payload).pipe(
      tap(() => this._carregando.set(false))
    );
  }

  exportarCsv(id: string, ano: number, mes: number): Observable<Blob> {
    return this.http.get(`/api/unidades/${id}/exportar`, {
      params: { ano: ano.toString(), mes: mes.toString() },
      responseType: 'blob',
    });
  }

}
