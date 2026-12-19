import { DestroyRef, Injectable, inject, signal } from '@angular/core';

/** The current time as a signal, refreshed every 30 seconds, so "free now" badges and the "now" line stay live. */
@Injectable({ providedIn: 'root' })
export class Clock {
  readonly now = signal(new Date());

  constructor() {
    const timer = setInterval(() => this.now.set(new Date()), 30_000);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }
}
