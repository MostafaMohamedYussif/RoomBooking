import { Injectable, signal } from '@angular/core';

const STORAGE_KEY = 'roomBooking.myBookings';

/**
 * Remembers the cancel tokens of bookings made in this browser (booking id -> token).
 * Only these bookings show a Cancel button; the API rejects a cancel without the right token anyway.
 */
@Injectable({ providedIn: 'root' })
export class MyBookingsStore {
  private readonly tokens = signal<Record<number, string>>(this.load());

  isMine(bookingId: number): boolean {
    return bookingId in this.tokens();
  }

  tokenFor(bookingId: number): string | undefined {
    return this.tokens()[bookingId];
  }

  add(bookingId: number, token: string): void {
    this.update({ ...this.tokens(), [bookingId]: token });
  }

  remove(bookingId: number): void {
    const { [bookingId]: _removed, ...rest } = this.tokens();
    this.update(rest);
  }

  private update(tokens: Record<number, string>): void {
    this.tokens.set(tokens);
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(tokens));
    } catch {
      // Storage full or disabled (private mode): the token still works until the page is closed.
    }
  }

  private load(): Record<number, string> {
    try {
      return JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '{}');
    } catch {
      return {};
    }
  }
}
