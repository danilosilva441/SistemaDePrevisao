import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, catchError, tap, throwError } from 'rxjs';
import {
  CriarFuncionarioRequest,
  FuncionarioResponse,
  RegistrarAusenciaRequest,
} from './escala.models';

@Injectable({ providedIn: 'root' })
export class EscalaStore {
  private readonly http = inject(HttpClient);

  private readonly _funcionarios = signal<FuncionarioResponse[]>([]);
  private readonly _carregando = signal(false);
  private readonly _erro = signal<string | null>(null);

  readonly funcionarios = this._funcionarios.asReadonly();
  readonly carregando = this._carregando.asReadonly();
  readonly erro = this._erro.asReadonly();

  listar(unidadeId: string): Observable<FuncionarioResponse[]> {
    this._carregando.set(true);
    this._erro.set(null);

    return this.http.get<FuncionarioResponse[]>(`/api/unidades/${unidadeId}/escalas`).pipe(
      tap((res) => {
        this._funcionarios.set(res);
        this._carregando.set(false);
      }),
      catchError((err) => this.tratarErro(err))
    );
  }

  criarFuncionario(unidadeId: string, req: CriarFuncionarioRequest): Observable<FuncionarioResponse> {
    this._carregando.set(true);
    this._erro.set(null);

    return this.http
      .post<FuncionarioResponse>(`/api/unidades/${unidadeId}/escalas/funcionarios`, req)
      .pipe(
        tap((novo) => {
          this._funcionarios.update((lista) => [...lista, novo].sort((a, b) => a.nome.localeCompare(b.nome)));
          this._carregando.set(false);
        }),
        catchError((err) => this.tratarErro(err))
      );
  }

  registrarAusencia(
    unidadeId: string,
    funcionarioId: string,
    req: RegistrarAusenciaRequest
  ): Observable<FuncionarioResponse> {
    this._carregando.set(true);
    this._erro.set(null);

    return this.http
      .post<FuncionarioResponse>(
        `/api/unidades/${unidadeId}/escalas/funcionarios/${funcionarioId}/ausencias`,
        req
      )
      .pipe(
        tap((atualizado) => {
          this._funcionarios.update((lista) =>
            lista.map((f) => (f.id === atualizado.id ? atualizado : f))
          );
          this._carregando.set(false);
        }),
        catchError((err) => this.tratarErro(err))
      );
  }

  desativarFuncionario(unidadeId: string, funcionarioId: string): Observable<void> {
    this._carregando.set(true);
    this._erro.set(null);

    return this.http
      .delete<void>(`/api/unidades/${unidadeId}/escalas/funcionarios/${funcionarioId}`)
      .pipe(
        tap(() => {
          this._funcionarios.update((lista) => lista.filter((f) => f.id !== funcionarioId));
          this._carregando.set(false);
        }),
        catchError((err) => this.tratarErro(err))
      );
  }

  private tratarErro(err: any): Observable<never> {
    this._carregando.set(false);
    this._erro.set(err?.error?.detail || 'Erro ao processar operação de escala.');
    return throwError(() => err);
  }

  limparAusencias(
    unidadeId: string,
    funcionarioId: string,
    dataInicio: string,
    dataFim: string
  ): Observable<FuncionarioResponse> {
    this._carregando.set(true);
    this._erro.set(null);

    return this.http
      .delete<FuncionarioResponse>(
        `/api/unidades/${unidadeId}/escalas/funcionarios/${funcionarioId}/ausencias`,
        { params: { dataInicio, dataFim } }
      )
      .pipe(
        tap((atualizado) => {
          this._funcionarios.update((lista) =>
            lista.map((f) => (f.id === atualizado.id ? atualizado : f))
          );
          this._carregando.set(false);
        }),
        catchError((err) => this.tratarErro(err))
      );
  }
}
