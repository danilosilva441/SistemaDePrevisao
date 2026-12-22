import { Injectable, signal } from '@angular/core';

const STORAGE_KEY = 'pf_sidebar_collapsed';

export type AcaoRapidaDashboard = 'NOVA_OPERACAO' | 'LANCAR_FATURAMENTO';

@Injectable({ providedIn: 'root' })
export class LayoutStore {
  private readonly _isSidebarOpen = signal(false);
  private readonly _isSidebarCollapsed = signal(this.carregarEstadoInicial());
  private readonly _mesSelecionado = signal(new Date().toLocaleDateString('en-CA').slice(0, 7));
private readonly _acaoDashboard = signal<AcaoRapidaDashboard | null>(null);


  readonly isSidebarOpen = this._isSidebarOpen.asReadonly();
  readonly isSidebarCollapsed = this._isSidebarCollapsed.asReadonly();
  readonly mesSelecionado = this._mesSelecionado.asReadonly();
  readonly acaoDashboard = this._acaoDashboard.asReadonly();

  toggleSidebarMobile(): void {
    this._isSidebarOpen.update((aberto) => !aberto);
  }

  closeSidebarMobile(): void {
    this._isSidebarOpen.set(false);
  }

  toggleSidebarCollapse(): void {
    this._isSidebarCollapsed.update((colapsado) => {
      const proximo = !colapsado;
      try {
        localStorage.setItem(STORAGE_KEY, String(proximo));
      } catch {
        // Ignora caso storage esteja bloqueado
      }
      return proximo;
    });
  }

    setMesSelecionado(mes: string): void {
    if (!mes || mes === this._mesSelecionado()) return;
    this._mesSelecionado.set(mes);
  }

  solicitarAcao(acao: AcaoRapidaDashboard): void {
    this._acaoDashboard.set(acao);
  }

  limparAcao(): void {
    this._acaoDashboard.set(null);
  }

  private carregarEstadoInicial(): boolean {
    try {
      return localStorage.getItem(STORAGE_KEY) === 'true';
    } catch {
      return false;
    }
  }
}
