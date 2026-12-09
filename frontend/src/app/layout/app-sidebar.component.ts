import { Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { AuthStore } from '../core/auth/auth.store';
import { UnidadeStore } from '../core/unidades/unidade.store';
import { LayoutStore } from './layout.store';

@Component({
  selector: 'app-sidebar',
  standalone: true,
  imports: [RouterLink, RouterLinkActive],
  host: {
    '(window:keydown)': 'onKeydown($event)',
  },
  templateUrl: './app-sidebar.component.html',
  styleUrl: './app-sidebar.component.css',
  })
export class AppSidebarComponent {
  readonly authStore = inject(AuthStore);
  readonly unidadeStore = inject(UnidadeStore);
  readonly layoutStore = inject(LayoutStore);

  readonly unidadesAtivas = computed(() =>
    this.unidadeStore.unidades().filter((u) => u.isAtivo)
  );

  readonly userName = computed(() => this.authStore.usuario()?.nome || 'Gestor');

  readonly userInitials = computed(() => {
    const parts = this.userName().trim().split(/\s+/);
    return parts.length >= 2
      ? (parts[0][0] + parts[1][0]).toUpperCase()
      : this.userName().substring(0, 2).toUpperCase();
  });

  onKeydown(event: KeyboardEvent): void {
    if (event.ctrlKey && event.key.toLowerCase() === 'b' && window.innerWidth >= 1024) {
      event.preventDefault();
      this.layoutStore.toggleSidebarCollapse();
    }
  }
}
