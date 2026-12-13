import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthStore } from '../../core/auth/auth.store';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './login.component.html',
  styleUrls: ['./login.component.css'],
})
export class LoginComponent implements OnInit {
  readonly authStore = inject(AuthStore);
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);

  /** Mostrar/ocultar senha */
  readonly senhaVisivel = signal(false);

  /** Submetido ao menos uma vez — para mostrar erros sem desabilitar o botão */
  readonly tentouEnviar = signal(false);

  readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    senha: ['', [Validators.required, Validators.minLength(6)]],
  });

  ngOnInit(): void {
    this.authStore.limparErro();
  }

  toggleSenha(): void {
    this.senhaVisivel.set(!this.senhaVisivel());
  }

  entrar(): void {
    this.tentouEnviar.set(true);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    // Limpa erro antigo antes de tentar de novo
    this.authStore.limparErro();

    this.authStore.login(this.form.getRawValue()).subscribe({
      next: () => this.router.navigate(['/dashboard']),
    });
  }

  /** Helper: mostra erro do campo */
  mostrarErro(campo: 'email' | 'senha'): boolean {
    const c = this.form.controls[campo];
    return c.invalid && (c.touched || this.tentouEnviar());
  }
}
