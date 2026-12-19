import { Component, DestroyRef, OnInit, computed, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';
import { toApiError } from '../../core/http/api-error';
import { Booking } from '../../core/models/booking';
import { Room } from '../../core/models/room';
import { BookingService } from '../../core/services/booking.service';
import { RoomService } from '../../core/services/room.service';
import { timeOf, todayIso } from '../../shared/date-time';
import { BookingForm } from './booking-form/booking-form';

@Component({
  selector: 'app-room-schedule-page',
  imports: [RouterLink, BookingForm],
  templateUrl: './room-schedule-page.html',
  styleUrl: './room-schedule-page.css',
})
export class RoomSchedulePage implements OnInit {
  private readonly roomService = inject(RoomService);
  private readonly bookingService = inject(BookingService);
  private readonly destroyRef = inject(DestroyRef);
  private bookingsRequest?: Subscription;

  /** The :id route parameter (bound through withComponentInputBinding). */
  readonly id = input.required<string>();
  protected readonly roomId = computed(() => Number(this.id()));

  protected readonly room = signal<Room | null>(null);
  protected readonly roomLoading = signal(true);
  protected readonly roomError = signal<string | null>(null);
  protected readonly roomNotFound = signal(false);

  protected readonly date = signal(todayIso());
  protected readonly bookings = signal<Booking[]>([]);
  protected readonly bookingsLoading = signal(false);
  protected readonly bookingsError = signal<string | null>(null);

  protected readonly cancellingId = signal<number | null>(null);
  protected readonly cancelError = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);

  protected readonly timeOf = timeOf;

  ngOnInit(): void {
    this.loadRoom();
  }

  protected loadRoom(): void {
    this.roomLoading.set(true);
    this.roomError.set(null);
    this.roomNotFound.set(false);

    // The API has no GET /api/rooms/{id}; with a handful of rooms, filtering the list is enough.
    this.roomService
      .getRooms()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (rooms) => {
          const room = rooms.find((r) => r.id === this.roomId()) ?? null;
          this.room.set(room);
          this.roomNotFound.set(!room);
          this.roomLoading.set(false);
          if (room) this.loadBookings();
        },
        error: (error) => {
          this.roomError.set(toApiError(error).message);
          this.roomLoading.set(false);
        },
      });
  }

  protected onDateChange(value: string): void {
    if (!value) return; // the date input is empty while the user is still typing a date
    this.date.set(value);
    this.notice.set(null);
    this.cancelError.set(null);
    this.loadBookings();
  }

  protected loadBookings(): void {
    // Drop the previous request so a slow answer for an old date can't overwrite the current one.
    this.bookingsRequest?.unsubscribe();
    this.bookingsLoading.set(true);
    this.bookingsError.set(null);

    this.bookingsRequest = this.roomService
      .getBookings(this.roomId(), this.date())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (bookings) => {
          this.bookings.set(bookings);
          this.bookingsLoading.set(false);
        },
        error: (error) => {
          this.bookingsError.set(toApiError(error).message);
          this.bookingsLoading.set(false);
        },
      });
  }

  protected cancel(booking: Booking): void {
    const slot = `${timeOf(booking.startTime)}–${timeOf(booking.endTime)}`;
    if (!confirm(`Cancel "${booking.title}" (${slot})? This can't be undone.`)) return;

    this.cancellingId.set(booking.id);
    this.cancelError.set(null);
    this.notice.set(null);

    this.bookingService
      .cancel(booking.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.cancellingId.set(null);
          this.notice.set(`"${booking.title}" (${slot}) was cancelled.`);
          this.loadBookings();
        },
        error: (error) => {
          const apiError = toApiError(error);
          this.cancellingId.set(null);
          this.cancelError.set(apiError.message);
          // 404: someone else already cancelled it, so refresh to show the real schedule.
          if (apiError.status === 404) this.loadBookings();
        },
      });
  }
}
