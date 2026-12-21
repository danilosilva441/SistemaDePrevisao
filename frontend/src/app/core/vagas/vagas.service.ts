import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  AtualizarLoteSalaRequest,
  AtualizarVagaRequest,
  CriarVagasRequest,
  PainelVagasResponse,
  PaletaPresetResponse,
  ResultadoImportacaoVagasResponse,
  SalvarPaletaCoresRequest,
  SalvarTarifarioRequest,
  TarifarioUnidadeResponse,
  VagaItemResponse
} from './vagas.models';

@Injectable({ providedIn: 'root' })
export class VagasService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/unidades';

  obterPainel(unidadeId: string, busca?: string): Observable<PainelVagasResponse> {
    let params = new HttpParams();
    if (busca && busca.trim().length > 0) {
      params = params.set('busca', busca.trim());
    }
    return this.http.get<PainelVagasResponse>(`${this.baseUrl}/${unidadeId}/vagas`, { params });
  }

  listarPaletasProntas(unidadeId: string): Observable<PaletaPresetResponse[]> {
    return this.http.get<PaletaPresetResponse[]>(`${this.baseUrl}/${unidadeId}/vagas/paletas-prontas`);
  }

  criarVagas(unidadeId: string, payload: CriarVagasRequest): Observable<VagaItemResponse[]> {
    return this.http.post<VagaItemResponse[]>(`${this.baseUrl}/${unidadeId}/vagas`, payload);
  }

  atualizarVaga(unidadeId: string, vagaId: string, payload: AtualizarVagaRequest): Observable<VagaItemResponse> {
    return this.http.put<VagaItemResponse>(`${this.baseUrl}/${unidadeId}/vagas/${vagaId}`, payload);
  }

  atualizarLoteSala(unidadeId: string, payload: AtualizarLoteSalaRequest): Observable<{ vagasAtualizadas: number }> {
    return this.http.put<{ vagasAtualizadas: number }>(`${this.baseUrl}/${unidadeId}/vagas/lote-sala`, payload);
  }

  removerVaga(unidadeId: string, vagaId: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${unidadeId}/vagas/${vagaId}`);
  }

  salvarPaletaCores(unidadeId: string, payload: SalvarPaletaCoresRequest): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${unidadeId}/vagas/cores`, payload);
  }

  importarExcel(unidadeId: string, arquivo: File): Observable<ResultadoImportacaoVagasResponse> {
    const formData = new FormData();
    formData.append('arquivo', arquivo);
    return this.http.post<ResultadoImportacaoVagasResponse>(
      `${this.baseUrl}/${unidadeId}/vagas/importar-excel`,
      formData
    );
  }

  exportarPdf(unidadeId: string): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/${unidadeId}/vagas/exportar-pdf`, {
      responseType: 'blob'
    });
  }

  exportarExcel(unidadeId: string): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/${unidadeId}/vagas/exportar-excel`, {
      responseType: 'blob'
    });
  }

  // --- Controle de Vagas e Tarifário da Unidade ---

  atualizarControleVagas(unidadeId: string, possuiControleVagas: boolean): Observable<void> {
    return this.http.patch<void>(`${this.baseUrl}/${unidadeId}/controle-vagas`, { possuiControleVagas });
  }

  obterTarifario(unidadeId: string): Observable<TarifarioUnidadeResponse> {
    return this.http.get<TarifarioUnidadeResponse>(`${this.baseUrl}/${unidadeId}/tarifario`);
  }

  salvarTarifario(unidadeId: string, payload: SalvarTarifarioRequest): Observable<TarifarioUnidadeResponse> {
    return this.http.put<TarifarioUnidadeResponse>(`${this.baseUrl}/${unidadeId}/tarifario`, payload);
  }
}
