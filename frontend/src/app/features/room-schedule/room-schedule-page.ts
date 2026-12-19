import { DatePipe } from '@angular/common';
import {
  Component,
  DestroyRef,
  ElementRef,
  OnInit,
  computed,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';
import { Clock } from '../../core/clock';
import { toApiError } from '../../core/http/api-error';
import { Booking } from '../../core/models/booking';
import { Room } from '../../core/models/room';
import { roomDetails } from '../../core/models/room-details';
import { BookingService } from '../../core/services/booking.service';
import { MyBookingsStore } from '../../core/services/my-bookings.store';
import { RoomService } from '../../core/services/room.service';
import { ToastService } from '../../core/toast/toast.service';
import {
  WORKDAY_END_MINUTES,
  WORKDAY_START_MINUTES,
  addDays,
  displayName,
  formatDuration,
  fromMinutes,
  initials,
  minutesOfDay,
  parseIsoDate,
  timeOf,
  toMinutes,
  todayIso,
} from '../../shared/date-time';
import { roomStatus } from '../../shared/room-status';
import { BookingForm } from './booking-form/booking-form';

/** Timeline scale: 1 minute = 1.1 px, so the 12-hour day is about 790 px tall. */
const PX_PER_MINUTE = 1.1;
const DAYS_IN_STRIP = 14;

interface FreeSlot {
  start: number;
  end: number;
}

@Component({
  selector: 'app-room-schedule-page',
  imports: [RouterLink, BookingForm, DatePipe],
  templateUrl: './room-schedule-page.html',
  styleUrl: './room-schedule-page.css',
})
export class RoomSchedulePage implements OnInit {
  private readonly roomService = inject(RoomService);
  private readonly bookingService = inject(BookingService);
  private readonly myBookings = inject(MyBookingsStore);
  private readonly toast = inject(ToastService);
  private readonly clock = inject(Clock);
  private readonly destroyRef = inject(DestroyRef);
  private bookingsRequest?: Subscription;

  private readonly bookingForm = viewChild(BookingForm);
  private readonly confirmDialog = viewChild<ElementRef<HTMLDialogElement>>('confirmDialog');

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

  protected readonly pendingCancel = signal<Booking | null>(null);
  protected readonly cancelling = signal(false);

  protected readonly details = computed(() => roomDetails(this.roomId()));
  protected readonly today = computed(() => todayIso(this.clock.now()));
  protected readonly isToday = computed(() => this.date() === this.today());
  protected readonly isPastDay = computed(() => this.date() < this.today());

  /** Today plus the next 13 days, for the quick date strip. */
  protected readonly days = computed(() =>
    Array.from({ length: DAYS_IN_STRIP }, (_, i) => {
      const iso = addDays(this.today(), i);
      return { iso, date: parseIsoDate(iso) };
    }),
  );
  protected readonly dateIsInStrip = computed(() => this.days().some((d) => d.iso === this.date()));

  protected readonly hours = Array.from(
    { length: (WORKDAY_END_MINUTES - WORKDAY_START_MINUTES) / 60 + 1 },
    (_, i) => WORKDAY_START_MINUTES / 60 + i,
  );
  protected readonly hourHeight = 60 * PX_PER_MINUTE;
  protected readonly timelineHeight = (WORKDAY_END_MINUTES - WORKDAY_START_MINUTES) * PX_PER_MINUTE;

  /** Live status for the banner, only shown when looking at today. */
  protected readonly status = computed(() => (this.isToday() ? roomStatus(this.bookings(), this.clock.now()) : null));

  /** The gaps between bookings that can still be booked (from now on, if the day is today). */
  protected readonly freeSlots = computed<FreeSlot[]>(() => {
    if (this.isPastDay()) return [];
    let cursor = WORKDAY_START_MINUTES;
    if (this.isToday()) {
      const nextQuarter = Math.ceil(minutesOfDay(this.clock.now()) / 15) * 15;
      cursor = Math.max(cursor, nextQuarter);
    }

    const slots: FreeSlot[] = [];
    for (const booking of this.bookings()) {
      const start = toMinutes(timeOf(booking.startTime));
      const end = toMinutes(timeOf(booking.endTime));
      if (start > cursor) slots.push({ start: cursor, end: start });
      cursor = Math.max(cursor, end);
    }
    if (cursor < WORKDAY_END_MINUTES) slots.push({ start: cursor, end: WORKDAY_END_MINUTES });
    return slots.filter((slot) => slot.end - slot.start >= 15);
  });

  protected readonly freeMinutes = computed(() => this.freeSlots().reduce((sum, s) => sum + s.end - s.start, 0));

  /** Where the red "now" line sits on the timeline, or null when it isn't today or is outside office hours. */
  protected readonly nowOffset = computed(() => {
    if (!this.isToday()) return null;
    const minutes = minutesOfDay(this.clock.now());
    if (minutes < WORKDAY_START_MINUTES || minutes > WORKDAY_END_MINUTES) return null;
    return (minutes - WORKDAY_START_MINUTES) * PX_PER_MINUTE;
  });

  protected readonly timeOf = timeOf;
  protected readonly fromMinutes = fromMinutes;
  protected readonly formatDuration = formatDuration;
  protected readonly displayName = displayName;
  protected readonly initials = initials;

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

  protected selectDate(value: string): void {
    if (!value || value === this.date()) return; // empty while the user is still typing a date
    this.date.set(value);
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

  // ---- Timeline geometry ----

  protected top(dateTime: string): number {
    return (toMinutes(timeOf(dateTime)) - WORKDAY_START_MINUTES) * PX_PER_MINUTE;
  }

  protected height(booking: Booking): number {
    return (toMinutes(timeOf(booking.endTime)) - toMinutes(timeOf(booking.startTime))) * PX_PER_MINUTE;
  }

  protected slotTop(slot: FreeSlot): number {
    return (slot.start - WORKDAY_START_MINUTES) * PX_PER_MINUTE;
  }

  protected slotHeight(slot: FreeSlot): number {
    return (slot.end - slot.start) * PX_PER_MINUTE;
  }

  protected isMine(booking: Booking): boolean {
    return this.myBookings.isMine(booking.id);
  }

  protected isOver(booking: Booking): boolean {
    return (
      this.isPastDay() ||
      (this.isToday() && toMinutes(timeOf(booking.endTime)) <= minutesOfDay(this.clock.now()))
    );
  }

  /** Clicking a free gap fills the form with its start time and up to one hour. */
  protected pickSlot(slot: FreeSlot): void {
    const end = Math.min(slot.start + 60, slot.end);
    this.bookingForm()?.prefill(fromMinutes(slot.start), fromMinutes(end));
    document.getElementById('booking-panel')?.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }

  // ---- Cancel with confirmation ----

  protected askCancel(booking: Booking): void {
    this.pendingCancel.set(booking);
    this.confirmDialog()?.nativeElement.showModal();
  }

  protected closeDialog(): void {
    this.confirmDialog()?.nativeElement.close();
    this.pendingCancel.set(null);
  }

  protected confirmCancel(): void {
    const booking = this.pendingCancel();
    if (!booking) return;
    this.cancelling.set(true);
    const slot = `${timeOf(booking.startTime)}–${timeOf(booking.endTime)}`;

    this.bookingService
      .cancel(booking.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.cancelling.set(false);
          this.closeDialog();
          this.toast.success(`"${booking.title}" (${slot}) was cancelled.`);
          this.loadBookings();
        },
        error: (error) => {
          const apiError = toApiError(error);
          this.cancelling.set(false);
          this.closeDialog();
          this.toast.error(apiError.message);
          // 404: it was already cancelled, so forget its token and show the real schedule.
          if (apiError.status === 404) {
            this.myBookings.remove(booking.id);
            this.loadBookings();
          }
        },
      });
  }
}
