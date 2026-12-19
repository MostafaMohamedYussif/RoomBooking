import { Component, DestroyRef, effect, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ApiError, toApiError } from '../../../core/http/api-error';
import { BookingService } from '../../../core/services/booking.service';
import { ToastService } from '../../../core/toast/toast.service';
import { combineDateAndTime, fromMinutes, toMinutes } from '../../../shared/date-time';
import {
  MAX_DURATION_MINUTES,
  TEXT_MAX_LENGTH,
  WORKDAY_END,
  WORKDAY_START,
  bookingTimesValidator,
  notBlank,
} from './booking-validators';

type FieldName = 'title' | 'bookedBy' | 'startTime' | 'endTime';

const REQUIRED_MESSAGES: Record<FieldName, string> = {
  title: 'Enter a title, e.g. "Sprint planning".',
  bookedBy: 'Enter your name.',
  startTime: 'Choose a start time.',
  endTime: 'Choose an end time.',
};

const NAME_STORAGE_KEY = 'roomBooking.bookedBy';
const CONFETTI_COLOURS = ['#0e71a1', '#19b3d6', '#f5a524', '#12a150', '#7dd3fc', '#fde68a'];

interface ConfettiPiece {
  x: number;
  y: number;
  rotate: number;
  delay: number;
  colour: string;
}

@Component({
  selector: 'app-booking-form',
  imports: [ReactiveFormsModule],
  templateUrl: './booking-form.html',
  styleUrl: './booking-form.css',
})
export class BookingForm {
  private readonly formBuilder = inject(NonNullableFormBuilder);
  private readonly bookingService = inject(BookingService);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  readonly roomId = input.required<number>();
  /** The day being booked, yyyy-MM-dd (the day picked on the schedule). */
  readonly date = input.required<string>();
  /** Emitted after a booking is created, and after a conflict, so the schedule shows the latest bookings. */
  readonly scheduleChanged = output<void>();

  protected readonly workdayStart = WORKDAY_START;
  protected readonly workdayEnd = WORKDAY_END;
  protected readonly durations = [30, 60, 90, 120, 180, 240];
  protected readonly submitted = signal(false);
  protected readonly submitting = signal(false);
  protected readonly serverError = signal<string | null>(null);
  /** A short confetti burst over the button after a successful booking. */
  protected readonly confetti = signal<ConfettiPiece[]>([]);

  protected readonly form = this.formBuilder.group(
    {
      title: ['', [Validators.required, notBlank, Validators.maxLength(TEXT_MAX_LENGTH)]],
      bookedBy: [this.rememberedName(), [Validators.required, notBlank, Validators.maxLength(TEXT_MAX_LENGTH)]],
      startTime: ['', Validators.required],
      endTime: ['', Validators.required],
    },
    { validators: bookingTimesValidator(() => this.date()) },
  );

  private readonly times = toSignal(this.form.valueChanges, { initialValue: this.form.value });

  constructor() {
    // A different day changes what "in the past" means, so check the times again and clear old messages.
    effect(() => {
      this.date();
      this.form.updateValueAndValidity();
      this.serverError.set(null);
    });
  }

  /** Fills in a slot picked on the timeline. */
  prefill(start: string, end: string): void {
    this.serverError.set(null);
    this.form.patchValue({ startTime: start, endTime: end });
    this.form.controls.startTime.markAsTouched();
    this.form.controls.endTime.markAsTouched();
    document.getElementById('title')?.focus({ preventScroll: true });
  }

  /** Sets the end time from the start time and a duration chip. */
  protected setDuration(minutes: number): void {
    const start = this.form.controls.startTime.value;
    if (!start) {
      this.form.controls.startTime.markAsTouched();
      return;
    }
    const end = Math.min(toMinutes(start) + minutes, toMinutes(WORKDAY_END));
    this.form.patchValue({ endTime: fromMinutes(end) });
    this.form.controls.endTime.markAsTouched();
  }

  protected durationAvailable(minutes: number): boolean {
    const start = this.times().startTime;
    return !start || toMinutes(start) + minutes <= toMinutes(WORKDAY_END);
  }

  /** The chosen length in minutes, or null when the times aren't a valid range yet. */
  protected selectedDuration(): number | null {
    const { startTime, endTime } = this.times();
    if (!startTime || !endTime) return null;
    const minutes = toMinutes(endTime) - toMinutes(startTime);
    return minutes > 0 && minutes <= MAX_DURATION_MINUTES ? minutes : null;
  }

  /** The message to show under a field, or null when there is nothing to show yet. */
  protected fieldError(name: FieldName): string | null {
    const control = this.form.controls[name];
    if (!control.errors || !(control.touched || this.submitted())) return null;
    if (control.errors['server']) return control.errors['server'];
    if (control.errors['required']) return REQUIRED_MESSAGES[name];
    if (control.errors['maxlength']) return `Use at most ${TEXT_MAX_LENGTH} characters.`;
    return null;
  }

  /** The broken time rule, shown once both times are filled in. */
  protected timesError(): string | null {
    const { startTime, endTime } = this.form.controls;
    const interacted = this.submitted() || (startTime.touched && endTime.touched);
    return interacted ? (this.form.errors?.['times'] ?? null) : null;
  }

  protected submit(): void {
    this.submitted.set(true);
    this.serverError.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { title, bookedBy, startTime, endTime } = this.form.getRawValue();
    this.submitting.set(true);

    this.bookingService
      .create({
        roomId: this.roomId(),
        title: title.trim(),
        bookedBy: bookedBy.trim(),
        startTime: combineDateAndTime(this.date(), startTime),
        endTime: combineDateAndTime(this.date(), endTime),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (booking) => {
          this.submitting.set(false);
          this.submitted.set(false);
          this.rememberName(booking.bookedBy);
          this.toast.success(`Booked! "${booking.title}" from ${startTime} to ${endTime}.`);
          this.celebrate();
          // Keep the name: the same person often books several slots in a row.
          this.form.reset({ title: '', bookedBy: booking.bookedBy, startTime: '', endTime: '' });
          this.scheduleChanged.emit();
        },
        error: (error) => {
          this.submitting.set(false);
          this.showServerError(toApiError(error));
        },
      });
  }

  private showServerError(error: ApiError): void {
    // Field errors (400 validation) go under their fields; anything else is shown above the button.
    const unmatched: string[] = [];
    for (const [field, messages] of Object.entries(error.fieldErrors)) {
      const control = this.form.get(field);
      if (control) {
        control.setErrors({ server: messages[0] });
        control.markAsTouched();
      } else {
        unmatched.push(...messages);
      }
    }

    const hasFieldErrors = Object.keys(error.fieldErrors).length > 0;
    this.serverError.set(hasFieldErrors ? unmatched.join(' ') || null : error.message);

    // 409: the slot was just taken; refresh so the clashing booking appears in the schedule.
    if (error.status === 409) this.scheduleChanged.emit();
  }

  private celebrate(): void {
    const pieces = Array.from({ length: 28 }, (_, i) => ({
      x: Math.round((Math.random() - 0.5) * 320),
      y: Math.round(-80 - Math.random() * 160),
      rotate: Math.round(Math.random() * 720 - 360),
      delay: Math.round(Math.random() * 120),
      colour: CONFETTI_COLOURS[i % CONFETTI_COLOURS.length],
    }));
    this.confetti.set(pieces);
    setTimeout(() => this.confetti.set([]), 1600);
  }

  private rememberedName(): string {
    try {
      return localStorage.getItem(NAME_STORAGE_KEY) ?? '';
    } catch {
      return '';
    }
  }

  private rememberName(name: string): void {
    try {
      localStorage.setItem(NAME_STORAGE_KEY, name);
    } catch {
      // Not important if storage is unavailable.
    }
  }
}
