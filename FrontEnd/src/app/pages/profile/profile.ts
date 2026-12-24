import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { AuthStateService } from '../../core/auth-state.service';
import { getErrorMessage } from '../../core/api.utils';

@Component({
  selector: 'app-profile',
  imports: [DatePipe, RouterLink],
  templateUrl: './profile.html',
  styleUrl: './profile.css',
})
export class ProfilePage implements OnInit {
  private readonly auth = inject(AuthService);
  protected readonly state = inject(AuthStateService);

  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly avatarFailed = signal(false);

  protected readonly user = computed(() => this.state.user());
  protected readonly initial = computed(() => {
    const name = this.user()?.username?.trim();
    return name ? name.slice(0, 1).toUpperCase() : '?';
  });
  protected readonly avatarUrl = computed(() => {
    const url = this.user()?.avatarUrl?.trim();
    return url ? url : null;
  });
  protected readonly joinedAt = computed(() => {
    const value = this.user()?.joinedAt;
    if (!value) {
      return null;
    }
    const date = new Date(value);
    return Number.isNaN(date.getTime()) ? null : value;
  });

  ngOnInit(): void {
    this.loadProfile();
  }

  protected loadProfile(): void {
    this.loading.set(true);
    this.error.set(null);
    this.auth.refreshMe().subscribe({
      next: () => {
        this.avatarFailed.set(false);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.error.set(getErrorMessage(error));
        this.loading.set(false);
      },
    });
  }

  protected logout(): void {
    this.auth.logout();
  }
}
