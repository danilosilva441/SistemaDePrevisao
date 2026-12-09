import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';

export interface StatusLicencaResponse {
  licenciada: boolean;
  codigoMaquina: string;
}

@Injectable({ providedIn: 'root' })
export class LicencaService {
  private readonly http = inject(HttpClient);

  readonly status = signal<StatusLicencaResponse | null>(null);

  verificarStatus(): Observable<StatusLicencaResponse> {
    return this.http.get<StatusLicencaResponse>('/api/licenca/status').pipe(
      tap((res) => this.status.set(res))
    );
  }

  ativar(chave: string): Observable<StatusLicencaResponse> {
    return this.http.post<StatusLicencaResponse>('/api/licenca/ativar', { chave }).pipe(
      tap((res) => this.status.set(res))
    );
  }
}
