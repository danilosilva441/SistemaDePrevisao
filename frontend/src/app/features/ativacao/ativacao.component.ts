import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { LicencaService } from '../../core/licenca/licenca.service';

@Component({
  selector: 'app-ativacao',
  standalone: true,
  imports: [FormsModule],
  templateUrl: './ativacao.component.html',
  styleUrls: ['./ativacao.component.css'],
})
export class AtivacaoComponent implements OnInit {
  private readonly licencaService = inject(LicencaService);
  private readonly router = inject(Router);

  readonly codigoMaquina = signal('');
  readonly carregando = signal(false);
  readonly erro = signal<string | null>(null);
  readonly copiado = signal(false);
  chave = '';

  ngOnInit(): void {
    this.licencaService.verificarStatus().subscribe({
      next: (res) => {
        if (res.licenciada) {
          this.router.navigate(['/login']);
          return;
        }
        this.codigoMaquina.set(res.codigoMaquina);
      },
    });
  }

  copiarCodigo(): void {
    const cod = this.codigoMaquina();
    if (!cod) return;
    navigator.clipboard.writeText(cod);
    this.copiado.set(true);
    setTimeout(() => this.copiado.set(false), 2000);
  }

  ativar(): void {
    this.erro.set(null);
    this.carregando.set(true);

    this.licencaService.ativar(this.chave).subscribe({
      next: () => {
        this.carregando.set(false);
        this.router.navigate(['/login']);
      },
      error: (err) => {
        this.carregando.set(false);
        this.erro.set(err?.error?.detail || 'Chave inválida para este computador.');
      },
    });
  }
}
