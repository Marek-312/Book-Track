import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

interface NavLink {
  path: string;
  label: string;
  exact: boolean;
}

@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './shell.html',
  styleUrl: './shell.css',
})
export class ShellComponent {
  protected readonly links: NavLink[] = [
    { path: '/home', label: 'Home', exact: true },
    { path: '/browse', label: 'Browse', exact: false },
    { path: '/shelves', label: 'My shelves', exact: false },
    { path: '/friends', label: 'Friends', exact: false },
    { path: '/profile', label: 'Profile', exact: false },
  ];

  /** Moves focus to the page content without triggering a router navigation on the hash change. */
  protected skipToContent(event: Event): void {
    event.preventDefault();
    document.getElementById('main-content')?.focus();
  }
}
