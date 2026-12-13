import { Component, OnInit, inject, signal, computed } from '@angular/core';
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
  readonly verificando = signal(true);
  readonly erro = signal<string | null>(null);
  readonly copiado = signal(false);
  readonly sucesso = signal(false);

  chave = '';

  /** ✅ Chave em uppercase, sem espaços — sempre */
  readonly chaveNormalizada = computed(() =>
    this.chave.trim().toUpperCase(),
  );

  readonly podeAtivar = computed(() => {
    const c = this.chaveNormalizada();
    return c.length >= 4 && !this.carregando() && !this.verificando();
  });

  ngOnInit(): void {
    this.licencaService.verificarStatus().subscribe({
      next: (res) => {
        this.verificando.set(false);
        if (res.licenciada) {
          this.router.navigate(['/login']);
          return;
        }
        this.codigoMaquina.set(res.codigoMaquina);
      },
      error: () => {
        this.verificando.set(false);
        this.erro.set(
          'Não foi possível verificar a licença. Verifique a conexão e reinicie o sistema.',
        );
      },
    });
  }

  /** ✅ Normaliza a chave enquanto digita (uppercase + remove espaços) */
  aoDigitarChave(valor: string): void {
    this.chave = valor.toUpperCase().replace(/[^A-Z0-9-]/g, '');
    this.erro.set(null);
  }

  async copiarCodigo(): Promise<void> {
    const cod = this.codigoMaquina();
    if (!cod) return;

    try {
      await navigator.clipboard.writeText(cod);
      this.copiado.set(true);
      setTimeout(() => this.copiado.set(false), 2000);
    } catch {
      // Fallback para navegadores/Electron sem clipboard API
      const ta = document.createElement('textarea');
      ta.value = cod;
      ta.style.position = 'fixed';
      ta.style.opacity = '0';
      document.body.appendChild(ta);
      ta.select();
      try {
        document.execCommand('copy');
        this.copiado.set(true);
        setTimeout(() => this.copiado.set(false), 2000);
      } catch {
        this.erro.set('Não foi possível copiar. Selecione e copie manualmente.');
      } finally {
        document.body.removeChild(ta);
      }
    }
  }

  ativar(): void {
    if (!this.podeAtivar()) return;

    this.erro.set(null);
    this.sucesso.set(false);
    this.carregando.set(true);

    this.licencaService.ativar(this.chaveNormalizada()).subscribe({
      next: () => {
        this.carregando.set(false);
        this.sucesso.set(true);
        // Pequeno delay para o usuário ver o feedback
        setTimeout(() => this.router.navigate(['/login']), 800);
      },
      error: (err) => {
        this.carregando.set(false);
        const detalhe =
          err?.error?.detail ??
          err?.error?.message ??
          'Chave inválida para este computador.';
        this.erro.set(detalhe);
      },
    });
  }
}
