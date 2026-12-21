import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { LicencaService } from './licenca.service';

export const licencaGuard: CanActivateFn = (_route, state) => {
  if (state.url.startsWith('/ativacao')) return true;

  const licencaService = inject(LicencaService);
  const router = inject(Router);

  const atual = licencaService.status();
  if (atual?.licenciada) return true;

  return licencaService.verificarStatus().pipe(
    map((res) => (res.licenciada ? true : router.createUrlTree(['/ativacao']))),
    catchError(() => of(router.createUrlTree(['/ativacao'])))
  );
};
