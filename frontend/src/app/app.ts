import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Clock } from './core/clock';
import { ToastHost } from './core/toast/toast-host';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, ToastHost, DatePipe],
  templateUrl: './app.html',
  styleUrl: './app.css',
  host: { '(window:scroll)': 'onScroll()' },
})
export class App {
  protected readonly clock = inject(Clock);
  protected readonly year = new Date().getFullYear();
  /** The header gets a shadow once the page is scrolled. */
  protected readonly scrolled = signal(false);

  protected onScroll(): void {
    this.scrolled.set(window.scrollY > 8);
  }
}
