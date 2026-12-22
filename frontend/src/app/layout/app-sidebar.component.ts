import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { AuthStore } from '../core/auth/auth.store';
import { UnidadeStore } from '../core/unidades/unidade.store';
import { AcaoRapidaDashboard, LayoutStore } from './layout.store';

const MESES_CURTOS = [
  'Jan', 'Fev', 'Mar', 'Abr', 'Mai', 'Jun',
  'Jul', 'Ago', 'Set', 'Out', 'Nov', 'Dez',
] as const;

@Component({
  selector: 'app-sidebar',
  standalone: true,
  imports: [RouterLink, RouterLinkActive],
  host: {
    '(window:keydown)': 'onKeydown($event)',
    '(document:click)': 'onDocumentClick($event)',
  },
  templateUrl: './app-sidebar.component.html',
  styleUrl: './app-sidebar.component.css',
})
export class AppSidebarComponent {
  private readonly router = inject(Router);
  readonly authStore = inject(AuthStore);
  readonly unidadeStore = inject(UnidadeStore);
  readonly layoutStore = inject(LayoutStore);

  readonly meses = MESES_CURTOS;
  readonly mesAtualIso = new Date().toLocaleDateString('en-CA').slice(0, 7);

  readonly seletorMesAberto = signal(false);
  readonly anoVisualizado = signal(Number(this.mesAtualIso.slice(0, 4)));

  readonly unidadesAtivas = computed(() =>
    this.unidadeStore.unidades().filter((u) => u.isAtivo),
  );

  readonly temOperacoesAtivas = computed(() => this.unidadesAtivas().length > 0);

  readonly userName = computed(() => this.authStore.usuario()?.nome || 'Gestor');

  readonly userInitials = computed(() => {
    const parts = this.userName().trim().split(/\s+/);
    return parts.length >= 2
      ? (parts[0][0] + parts[1][0]).toUpperCase()
      : this.userName().substring(0, 2).toUpperCase();
  });

  /** Ex: "Dez 2026" para a pílula no dock */
  readonly mesFormatadoDock = computed(() => {
    const [ano, mes] = this.layoutStore.mesSelecionado().split('-').map(Number);
    if (!ano || !mes) return this.layoutStore.mesSelecionado();
    return `${MESES_CURTOS[mes - 1]} ${ano}`;
  });

  /** Ex: "DEZ 26" para o rótulo vertical do trilho */
  readonly mesAbreviado = computed(() => {
    const [ano, mes] = this.layoutStore.mesSelecionado().split('-').map(Number);
    if (!ano || !mes) return this.layoutStore.mesSelecionado();
    return `${MESES_CURTOS[mes - 1].toUpperCase()} ${String(ano).slice(-2)}`;
  });

  toggleSeletorMes(event: Event): void {
    event.stopPropagation();
    const vaiAbrir = !this.seletorMesAberto();
    if (vaiAbrir) {
      const anoAtualSelecao = Number(this.layoutStore.mesSelecionado().slice(0, 4));
      this.anoVisualizado.set(anoAtualSelecao || Number(this.mesAtualIso.slice(0, 4)));
    }
    this.seletorMesAberto.set(vaiAbrir);
  }

  navegarMes(delta: number, event: Event): void {
    event.stopPropagation();
    const [ano, mes] = this.layoutStore.mesSelecionado().split('-').map(Number);
    const data = new Date(ano, mes - 1 + delta, 1);
    const novoAno = data.getFullYear();
    const novoMes = String(data.getMonth() + 1).padStart(2, '0');
    this.layoutStore.setMesSelecionado(`${novoAno}-${novoMes}`);
    this.anoVisualizado.set(novoAno);
  }

  alterarAno(delta: number): void {
    this.anoVisualizado.update((ano) => ano + delta);
  }

  selecionarMes(indiceMes: number): void {
    const mm = String(indiceMes + 1).padStart(2, '0');
    this.layoutStore.setMesSelecionado(`${this.anoVisualizado()}-${mm}`);
    this.seletorMesAberto.set(false);
  }

  irParaMesAtual(): void {
    this.layoutStore.setMesSelecionado(this.mesAtualIso);
    this.anoVisualizado.set(Number(this.mesAtualIso.slice(0, 4)));
    this.seletorMesAberto.set(false);
  }

  isMesSelecionado(indiceMes: number): boolean {
    const mm = String(indiceMes + 1).padStart(2, '0');
    return this.layoutStore.mesSelecionado() === `${this.anoVisualizado()}-${mm}`;
  }

  isMesAtual(indiceMes: number): boolean {
    const mm = String(indiceMes + 1).padStart(2, '0');
    return this.mesAtualIso === `${this.anoVisualizado()}-${mm}`;
  }

  acionar(acao: AcaoRapidaDashboard): void {
    if (acao === 'LANCAR_FATURAMENTO' && !this.temOperacoesAtivas()) return;

    this.seletorMesAberto.set(false);
    this.layoutStore.closeSidebarMobile();
    this.layoutStore.solicitarAcao(acao);

    if (!this.router.url.startsWith('/dashboard')) {
      this.router.navigate(['/dashboard']);
    }
  }

  onDocumentClick(event: MouseEvent): void {
    if (!this.seletorMesAberto()) return;
    const target = event.target as HTMLElement | null;
    if (target?.closest('[data-mes-picker]')) return;
    this.seletorMesAberto.set(false);
  }

  onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Escape' && this.seletorMesAberto()) {
      this.seletorMesAberto.set(false);
      return;
    }

    if (
      (event.ctrlKey || event.metaKey) &&
      event.key.toLowerCase() === 'b' &&
      window.innerWidth >= 1024
    ) {
      event.preventDefault();
      this.seletorMesAberto.set(false);
      this.layoutStore.toggleSidebarCollapse();
    }
  }
}
