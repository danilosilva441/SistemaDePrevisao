import { Component, OnInit, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AuthStore } from '../core/auth/auth.store';
import { UnidadeStore } from '../core/unidades/unidade.store';
import { AppHeaderComponent } from './app-header.component';
import { AppSidebarComponent } from './app-sidebar.component';
import { LayoutStore } from './layout.store';

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [RouterOutlet, AppHeaderComponent, AppSidebarComponent],
  templateUrl: './shell.component.html',
  styleUrls: ['./shell.component.css'],
})
export class ShellComponent implements OnInit {
  readonly authStore = inject(AuthStore);
  readonly unidadeStore = inject(UnidadeStore);
  readonly layoutStore = inject(LayoutStore);

  ngOnInit(): void {
    if (!this.authStore.usuario()) {
      this.authStore.carregarPerfil().subscribe();
    }
    if (this.unidadeStore.unidades().length === 0) {
      const [ano, mes] = this.layoutStore.mesSelecionado().split('-').map(Number);
      this.unidadeStore.listar(ano, mes).subscribe();
    }
  }
}
