import { Booking } from '../core/models/booking';
import {
  WORKDAY_END_MINUTES,
  WORKDAY_START_MINUTES,
  minutesOfDay,
  timeOf,
  toMinutes,
} from './date-time';

export interface RoomStatus {
  kind: 'free' | 'busy' | 'closed';
  label: string;
}

/** Whether a room is free right now, from its bookings for today (ordered by start time). */
export function roomStatus(todaysBookings: Booking[], now: Date): RoomStatus {
  const nowMinutes = minutesOfDay(now);
  if (nowMinutes < WORKDAY_START_MINUTES) return { kind: 'closed', label: 'Opens at 08:00' };
  if (nowMinutes >= WORKDAY_END_MINUTES) return { kind: 'closed', label: 'Closed · opens 08:00' };

  const slots = todaysBookings.map((b) => ({ start: toMinutes(timeOf(b.startTime)), end: toMinutes(timeOf(b.endTime)) }));
  const current = slots.find((s) => s.start <= nowMinutes && nowMinutes < s.end);

  if (current) {
    // Back-to-back bookings keep the room busy, so follow the chain to the real free time.
    let freeAt = current.end;
    for (const slot of slots) if (slot.start === freeAt) freeAt = slot.end;
    return freeAt >= WORKDAY_END_MINUTES
      ? { kind: 'busy', label: 'Booked for the rest of the day' }
      : { kind: 'busy', label: `In use · free at ${format(freeAt)}` };
  }

  const next = slots.find((s) => s.start > nowMinutes);
  return next
    ? { kind: 'free', label: `Free until ${format(next.start)}` }
    : { kind: 'free', label: 'Free for the rest of the day' };
}

/** Position of a booking on a 08:00–20:00 bar, in percent. */
export function barPosition(booking: Booking): { left: number; width: number } {
  const span = WORKDAY_END_MINUTES - WORKDAY_START_MINUTES;
  const start = toMinutes(timeOf(booking.startTime)) - WORKDAY_START_MINUTES;
  const end = toMinutes(timeOf(booking.endTime)) - WORKDAY_START_MINUTES;
  return { left: (start / span) * 100, width: ((end - start) / span) * 100 };
}

function format(minutes: number): string {
  return `${String(Math.floor(minutes / 60)).padStart(2, '0')}:${String(minutes % 60).padStart(2, '0')}`;
}
