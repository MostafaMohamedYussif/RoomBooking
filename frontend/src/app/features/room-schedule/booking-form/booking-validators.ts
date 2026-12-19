import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { todayIso, toMinutes } from '../../../shared/date-time';

// Mirrors the API's booking rules so most mistakes are caught before a request is sent.
// The API still checks everything; its messages are shown if it disagrees (e.g. a slot taken a moment ago).
export const WORKDAY_START = '08:00';
export const WORKDAY_END = '20:00';
export const MAX_DURATION_MINUTES = 4 * 60;
export const TEXT_MAX_LENGTH = 100;

/** Like Validators.required, but also rejects text that is only spaces. */
export function notBlank(control: AbstractControl): ValidationErrors | null {
  return typeof control.value === 'string' && control.value.trim().length === 0 ? { required: true } : null;
}

/**
 * Checks the start/end times of the booking form against the booking rules.
 * Puts a "times" error on the form group holding the first broken rule's message.
 * @param getDate The day being booked (yyyy-MM-dd). The form books one day, so "same day" always holds.
 * @param now The current time; injectable so the rule is easy to reason about.
 */
export function bookingTimesValidator(getDate: () => string, now: () => Date = () => new Date()): ValidatorFn {
  return (group: AbstractControl): ValidationErrors | null => {
    const start: string = group.get('startTime')?.value ?? '';
    const end: string = group.get('endTime')?.value ?? '';
    if (!start || !end) return null; // "required" is reported on the fields themselves

    const startMinutes = toMinutes(start);
    const endMinutes = toMinutes(end);
    const date = getDate();
    const current = now();
    const today = todayIso(current);
    const nowMinutes = current.getHours() * 60 + current.getMinutes();

    if (endMinutes <= startMinutes) {
      return { times: `The end time (${end}) must be after the start time (${start}). Choose a later end time.` };
    }
    if (date < today || (date === today && startMinutes < nowMinutes)) {
      return { times: `${date} ${start} is in the past. Choose a start time in the future.` };
    }
    if (startMinutes < toMinutes(WORKDAY_START)) {
      return {
        times: `The booking starts at ${start}, before working hours. Bookings must be between ${WORKDAY_START} and ${WORKDAY_END}; choose a start time of ${WORKDAY_START} or later.`,
      };
    }
    if (endMinutes > toMinutes(WORKDAY_END)) {
      return {
        times: `The booking ends at ${end}, after working hours. Bookings must be between ${WORKDAY_START} and ${WORKDAY_END}; choose an end time of ${WORKDAY_END} or earlier.`,
      };
    }
    if (endMinutes - startMinutes > MAX_DURATION_MINUTES) {
      return {
        times: `The booking is ${formatDuration(endMinutes - startMinutes)} long, but the maximum is 4 hours. Choose an end time no later than ${fromMinutes(startMinutes + MAX_DURATION_MINUTES)}.`,
      };
    }
    return null;
  };
}

function fromMinutes(totalMinutes: number): string {
  return `${String(Math.floor(totalMinutes / 60)).padStart(2, '0')}:${String(totalMinutes % 60).padStart(2, '0')}`;
}

function formatDuration(totalMinutes: number): string {
  const hours = Math.floor(totalMinutes / 60);
  const minutes = totalMinutes % 60;
  const parts: string[] = [];
  if (hours > 0) parts.push(hours === 1 ? '1 hour' : `${hours} hours`);
  if (minutes > 0) parts.push(minutes === 1 ? '1 minute' : `${minutes} minutes`);
  return parts.join(' ');
}
