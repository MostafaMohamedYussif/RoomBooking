import { Component, DestroyRef, effect, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ApiError, toApiError } from '../../../core/http/api-error';
import { BookingService } from '../../../core/services/booking.service';
import { combineDateAndTime } from '../../../shared/date-time';
import {
  TEXT_MAX_LENGTH,
  WORKDAY_END,
  WORKDAY_START,
  bookingTimesValidator,
  notBlank,
} from './booking-validators';

type FieldName = 'title' | 'bookedBy' | 'startTime' | 'endTime';

const REQUIRED_MESSAGES: Record<FieldName, string> = {
  title: 'Enter a title, e.g. "Sprint planning".',
  bookedBy: 'Enter your name or email address.',
  startTime: 'Choose a start time.',
  endTime: 'Choose an end time.',
};

@Component({
  selector: 'app-booking-form',
  imports: [ReactiveFormsModule],
  templateUrl: './booking-form.html',
  styleUrl: './booking-form.css',
})
export class BookingForm {
  private readonly formBuilder = inject(NonNullableFormBuilder);
  private readonly bookingService = inject(BookingService);
  private readonly destroyRef = inject(DestroyRef);

  readonly roomId = input.required<number>();
  /** The day being booked, yyyy-MM-dd (the date picked on the schedule). */
  readonly date = input.required<string>();
  /** Emitted after a booking is created, and after a conflict, so the schedule shows the latest bookings. */
  readonly scheduleChanged = output<void>();

  protected readonly workdayStart = WORKDAY_START;
  protected readonly workdayEnd = WORKDAY_END;
  protected readonly submitted = signal(false);
  protected readonly submitting = signal(false);
  protected readonly serverError = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);

  protected readonly form = this.formBuilder.group(
    {
      title: ['', [Validators.required, notBlank, Validators.maxLength(TEXT_MAX_LENGTH)]],
      bookedBy: ['', [Validators.required, notBlank, Validators.maxLength(TEXT_MAX_LENGTH)]],
      startTime: ['', Validators.required],
      endTime: ['', Validators.required],
    },
    { validators: bookingTimesValidator(() => this.date()) },
  );

  constructor() {
    // A different day changes what "in the past" means, so check the times again and clear old messages.
    effect(() => {
      this.date();
      this.form.updateValueAndValidity();
      this.serverError.set(null);
      this.successMessage.set(null);
    });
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
    this.successMessage.set(null);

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
          this.successMessage.set(`"${booking.title}" is booked from ${startTime} to ${endTime}.`);
          // Keep "booked by": the same person often books several slots in a row.
          this.form.reset({ title: '', bookedBy, startTime: '', endTime: '' });
          this.scheduleChanged.emit();
        },
        error: (error) => {
          this.submitting.set(false);
          this.showServerError(toApiError(error));
        },
      });
  }

  private showServerError(error: ApiError): void {
    // Field errors (400 validation) go under their fields; anything else is shown above the form.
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
    this.serverError.set(hasFieldErrors ? (unmatched.join(' ') || null) : error.message);

    // 409: the slot was just taken; refresh so the clashing booking appears in the schedule.
    if (error.status === 409) this.scheduleChanged.emit();
  }
}
