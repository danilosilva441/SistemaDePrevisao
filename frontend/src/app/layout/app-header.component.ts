import {
  Component,
  ElementRef,
  computed,
  inject,
  signal,
  HostListener,
} from '@angular/core';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { filter, map, startWith } from 'rxjs';
import { AuthStore } from '../core/auth/auth.store';
import { LayoutStore } from './layout.store';
import { SistemaService } from '../core/sistema/sistema.service';
import { ThemeStore } from '../core/theme/theme.store';

@Component({
  selector: 'app-header',
  standalone: true,
  imports: [RouterLink],
  host: {
    '(document:click)': 'onDocumentClick($event)',
  },
  templateUrl: './app-header.component.html',
  styleUrls: ['./app-header.component.css'],
})
export class AppHeaderComponent {
  readonly authStore = inject(AuthStore);
  readonly layoutStore = inject(LayoutStore);
  private readonly router = inject(Router);
  private readonly elementRef = inject(ElementRef<HTMLElement>);
  private readonly sistemaService = inject(SistemaService);

  readonly showUserMenu = signal(false);
  readonly baixandoBackup = signal(false);
  readonly themeStore = inject(ThemeStore);

  private readonly currentUrl = toSignal(
    this.router.events.pipe(
      filter((e): e is NavigationEnd => e instanceof NavigationEnd),
      map((e) => e.urlAfterRedirects),
      startWith(this.router.url),
    ),
    { initialValue: this.router.url },
  );

  readonly pageInfo = computed(() => {
    const url = this.currentUrl();
    if (url.includes('/escalas')) {
      return {
        title: 'Gestão de Escalas',
        description: 'Turnos, folgas e planejamento da equipe',
      };
    }
    if (url.startsWith('/unidades/')) {
      return {
        title: 'Detalhes da Operação',
        description: 'Metas mensais, faturamento diário e projeção',
      };
    }
    return {
      title: 'Previsão de Faturamento',
      description: 'Painel geral das operações',
    };
  });

  readonly userName = computed(() => this.authStore.usuario()?.nome || 'Gestor');

  readonly userInitials = computed(() => {
    const parts = this.userName().trim().split(/\s+/);
    return parts.length >= 2
      ? (parts[0][0] + parts[1][0]).toUpperCase()
      : this.userName().substring(0, 2).toUpperCase();
  });

  readonly avatarBgColor = computed(() => {
    const colors = [
      'bg-gradient-to-br from-blue-500 to-blue-600',
      'bg-gradient-to-br from-indigo-500 to-indigo-600',
      'bg-gradient-to-br from-emerald-500 to-emerald-600',
      'bg-gradient-to-br from-violet-500 to-violet-600',
    ];
    return colors[this.userName().length % colors.length];
  });

  /** ✅ CORRIGIDO: só um toggle, sem update duplicado */
  toggleUserMenu(event: Event): void {
    event.stopPropagation();
    this.showUserMenu.set(!this.showUserMenu());
  }

  /** Fecha o menu quando clica FORA do header */
  onDocumentClick(event: Event): void {
    if (
      this.showUserMenu() &&
      !this.elementRef.nativeElement.contains(event.target as Node)
    ) {
      this.showUserMenu.set(false);
    }
  }

  /** ✅ CORRIGIDO: navega explicitamente para /login após limpar sessão */
  sair(): void {
    this.showUserMenu.set(false);
    this.authStore.sair();
    this.router.navigate(['/login'], { replaceUrl: true });
  }

  baixarBackup(): void {
    if (this.baixandoBackup()) return;
    this.baixandoBackup.set(true);

    this.sistemaService.baixarBackup().subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const link = document.createElement('a');
        const data = new Date().toLocaleDateString('en-CA');

        link.href = url;
        link.download = `backup-previsao-${data}.db`;
        link.click();
        URL.revokeObjectURL(url);

        this.baixandoBackup.set(false);
        this.showUserMenu.set(false);
      },
      error: () => {
        this.baixandoBackup.set(false);
        alert('Não foi possível gerar o backup agora.');
      },
    });
  }

  /** ✅ APENAS ESC — o click fora já é tratado no host */
  @HostListener('document:keydown.escape')
  fecharMenuEsc(): void {
    if (this.showUserMenu()) this.showUserMenu.set(false);
  }

  podeVoltar(): boolean {
    return window.history.length > 1;
  }

  voltar(): void {
    window.history.back();
  }
}
