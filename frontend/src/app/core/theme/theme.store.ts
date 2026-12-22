import { Injectable, computed, effect, signal } from '@angular/core';

export type ModoTema = 'light' | 'dark' | 'system';
export type PaletaCor = 'blue' | 'emerald' | 'violet' | 'amber' | 'rose';

export interface OpcaoPaleta {
  id: PaletaCor;
  nome: string;
  corPrincipal: string;
  corClara: string;
}

export const PALETAS_DISPONIVEIS: readonly OpcaoPaleta[] = [
  { id: 'blue',    nome: 'Azul DS',   corPrincipal: '#0B5FFF', corClara: '#3B82F6' },
  { id: 'emerald', nome: 'Esmeralda', corPrincipal: '#059669', corClara: '#10B981' },
  { id: 'violet',  nome: 'Violeta',   corPrincipal: '#7C3AED', corClara: '#8B5CF6' },
  { id: 'amber',   nome: 'Âmbar',     corPrincipal: '#D97706', corClara: '#F59E0B' },
  { id: 'rose',    nome: 'Rosa',      corPrincipal: '#E11D48', corClara: '#F43F5E' },
] as const;

const STORAGE_MODO = 'pf_theme_mode';
const STORAGE_PALETA = 'pf_theme_accent';

@Injectable({ providedIn: 'root' })
export class ThemeStore {
  readonly paletas = PALETAS_DISPONIVEIS;

  private readonly mediaQuery =
    typeof window !== 'undefined'
      ? window.matchMedia('(prefers-color-scheme: dark)')
      : null;

  private readonly _sistemaEscuro = signal(this.mediaQuery?.matches ?? false);
  private readonly _modo = signal<ModoTema>(this.carregarModoInicial());
  private readonly _paleta = signal<PaletaCor>(this.carregarPaletaInicial());

  readonly modo = this._modo.asReadonly();
  readonly paleta = this._paleta.asReadonly();

  /** True quando o tema efetivamente exibido está em modo escuro */
  readonly isDark = computed(() => {
    const m = this._modo();
    return m === 'dark' || (m === 'system' && this._sistemaEscuro());
  });

  /** Metadados da paleta ativa (útil para Chart.js e badges) */
  readonly paletaAtual = computed(
    () => this.paletas.find((p) => p.id === this._paleta()) ?? this.paletas[0],
  );

  constructor() {
    this.mediaQuery?.addEventListener('change', (e) => {
      this._sistemaEscuro.set(e.matches);
    });

    effect(() => {
      const dark = this.isDark();
      const paleta = this._paleta();
      const root = document.documentElement;

      root.dataset['theme'] = dark ? 'dark' : 'light';
      root.dataset['accent'] = paleta;
      root.classList.toggle('dark', dark);
    });
  }

  setModo(modo: ModoTema): void {
    this._modo.set(modo);
    this.salvarStorage(STORAGE_MODO, modo);
  }

  alternarClaroEscuro(): void {
    this.setModo(this.isDark() ? 'light' : 'dark');
  }

  setPaleta(paleta: PaletaCor): void {
    this._paleta.set(paleta);
    this.salvarStorage(STORAGE_PALETA, paleta);
  }

  private carregarModoInicial(): ModoTema {
    try {
      const salvo = localStorage.getItem(STORAGE_MODO);
      if (salvo === 'light' || salvo === 'dark' || salvo === 'system') return salvo;
    } catch {
      // Ignora storage bloqueado
    }
    return 'light';
  }

  private carregarPaletaInicial(): PaletaCor {
    try {
      const salvo = localStorage.getItem(STORAGE_PALETA) as PaletaCor | null;
      if (salvo && PALETAS_DISPONIVEIS.some((p) => p.id === salvo)) return salvo;
    } catch {
      // Ignora storage bloqueado
    }
    return 'blue';
  }

  private salvarStorage(chave: string, valor: string): void {
    try {
      localStorage.setItem(chave, valor);
    } catch {
      // Ignora storage bloqueado
    }
  }
}
