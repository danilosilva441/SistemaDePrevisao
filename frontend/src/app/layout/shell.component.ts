import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AuthStore } from '../core/auth/auth.store';
import { UnidadeStore } from '../core/unidades/unidade.store';
import { AppHeaderComponent } from './app-header.component';
import { AppSidebarComponent } from './app-sidebar.component';
import { LayoutStore } from './layout.store';
import { SistemaService } from '../core/sistema/sistema.service';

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
      this.unidadeStore.listar().subscribe();
    }
  }
}
