import { HttpInterceptorFn } from '@angular/common/http';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  try {
    const raw = sessionStorage.getItem('workledger.session');
    const token = raw ? JSON.parse(raw).accessToken as string | undefined : undefined;
    return next(token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request);
  } catch {
    return next(request);
  }
};
