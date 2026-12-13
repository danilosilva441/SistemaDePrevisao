import { Component, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Location } from '@angular/common';

@Component({
  selector: 'app-nao-encontrado',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './nao-encontrado.component.html',
  styleUrls: ['./nao-encontrado.component.css'],
})
export class NaoEncontradoComponent {
  private readonly router = inject(Router);
  private readonly location = inject(Location);

  /** Volta para a página anterior (se houver histórico) ou para o dashboard */
  voltar(): void {
    if (window.history.length > 1) {
      this.location.back();
    } else {
      this.router.navigate(['/dashboard']);
    }
  }
}
