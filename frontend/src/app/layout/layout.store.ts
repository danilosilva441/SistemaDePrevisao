import { Injectable, signal } from '@angular/core';

const STORAGE_KEY = 'pf_sidebar_collapsed';

@Injectable({ providedIn: 'root' })
export class LayoutStore {
  private readonly _isSidebarOpen = signal(false);
  private readonly _isSidebarCollapsed = signal(this.carregarEstadoInicial());

  readonly isSidebarOpen = this._isSidebarOpen.asReadonly();
  readonly isSidebarCollapsed = this._isSidebarCollapsed.asReadonly();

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

  private carregarEstadoInicial(): boolean {
    try {
      return localStorage.getItem(STORAGE_KEY) === 'true';
    } catch {
      return false;
    }
  }
}
