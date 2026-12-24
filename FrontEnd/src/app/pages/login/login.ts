import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { AuthStateService } from '../../core/auth-state.service';
import { getErrorMessage } from '../../core/api.utils';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './login.html',
  styleUrl: './login.css',
})
export class LoginPage {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  protected readonly state = inject(AuthStateService);

  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly registered = signal(this.route.snapshot.queryParamMap.has('registered'));

  protected readonly form = this.fb.nonNullable.group({
    usernameOrEmail: ['', [Validators.required]],
    password: ['', [Validators.required]],
  });

  protected onSubmit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    if (this.loading()) {
      return;
    }
    this.loading.set(true);
    this.error.set(null);
    const { usernameOrEmail, password } = this.form.getRawValue();
    this.auth.login(usernameOrEmail.trim(), password).subscribe({
      next: () => {
        this.loading.set(false);
        this.state.clearSessionMessage();
        void this.router.navigateByUrl('/home');
      },
      error: (err: unknown) => {
        this.loading.set(false);
        this.error.set(getErrorMessage(err));
      },
    });
  }
}
