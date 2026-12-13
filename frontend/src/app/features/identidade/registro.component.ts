import { Component, OnInit, inject, signal } from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthStore } from '../../core/auth/auth.store';

/** Valida que senha === confirmarSenha */
function senhasIguais(group: AbstractControl): ValidationErrors | null {
  const senha = group.get('senha')?.value;
  const confirmar = group.get('confirmarSenha')?.value;
  if (!senha || !confirmar) return null;
  return senha === confirmar ? null : { senhasDiferentes: true };
}

@Component({
  selector: 'app-registro',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './registro.component.html',
  styleUrls: ['./registro.component.css'],
})
export class RegistroComponent implements OnInit {
  readonly authStore = inject(AuthStore);
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);

  readonly senhaVisivel = signal(false);
  readonly confirmarVisivel = signal(false);
  readonly tentouEnviar = signal(false);

  readonly form = this.fb.nonNullable.group(
    {
      nome: ['', [Validators.required, Validators.minLength(3)]],
      email: ['', [Validators.required, Validators.email]],
      senha: ['', [Validators.required, Validators.minLength(6)]],
      confirmarSenha: ['', [Validators.required]],
    },
    { validators: senhasIguais },
  );

  ngOnInit(): void {
    this.authStore.limparErro();
  }

  toggleSenha(): void {
    this.senhaVisivel.set(!this.senhaVisivel());
  }

  toggleConfirmar(): void {
    this.confirmarVisivel.set(!this.confirmarVisivel());
  }

  registrar(): void {
    this.tentouEnviar.set(true);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.authStore.limparErro();

    const { nome, email, senha } = this.form.getRawValue();

    this.authStore.registrar({ nome, email, senha }).subscribe({
      next: () => this.router.navigate(['/dashboard']),
    });
  }

  mostrarErro(campo: 'nome' | 'email' | 'senha' | 'confirmarSenha'): boolean {
    const c = this.form.controls[campo];
    return c.invalid && (c.touched || this.tentouEnviar());
  }

  get senhasDiferentes(): boolean {
    return (
      !!this.form.errors?.['senhasDiferentes'] &&
      (this.form.controls.confirmarSenha.touched || this.tentouEnviar())
    );
  }
}
