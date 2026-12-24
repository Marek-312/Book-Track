import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './core/auth.guard';
import { ShellComponent } from './layout/shell';

export const routes: Routes = [
  {
    path: 'login',
    title: 'Log in — BookTrack',
    canActivate: [guestGuard],
    loadComponent: () => import('./pages/login/login').then((m) => m.LoginPage),
  },
  {
    path: 'register',
    title: 'Create account — BookTrack',
    canActivate: [guestGuard],
    loadComponent: () => import('./pages/register/register').then((m) => m.RegisterPage),
  },
  {
    path: '',
    component: ShellComponent,
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'home' },
      {
        path: 'home',
        title: 'Home — BookTrack',
        loadComponent: () => import('./pages/home/home').then((m) => m.HomePage),
      },
      {
        path: 'browse',
        title: 'Browse — BookTrack',
        loadComponent: () => import('./pages/browse/browse').then((m) => m.BrowsePage),
      },
      {
        path: 'books/:id',
        title: 'Book details — BookTrack',
        loadComponent: () =>
          import('./pages/book-detail/book-detail').then((m) => m.BookDetailPage),
      },
      {
        path: 'shelves',
        title: 'My shelves — BookTrack',
        loadComponent: () => import('./pages/shelves/shelves').then((m) => m.ShelvesPage),
      },
      {
        path: 'friends',
        title: 'Friends — BookTrack',
        loadComponent: () => import('./pages/friends/friends').then((m) => m.FriendsPage),
      },
      {
        path: 'profile',
        title: 'Profile — BookTrack',
        loadComponent: () => import('./pages/profile/profile').then((m) => m.ProfilePage),
      },
    ],
  },
  { path: '**', redirectTo: 'home' },
];
