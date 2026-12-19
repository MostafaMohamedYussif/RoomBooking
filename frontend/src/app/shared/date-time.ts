// Helpers for the API's local date/time strings ("2026-12-21T09:00:00").
// They work on local time on purpose: Date.toISOString() is UTC and can return the wrong day near midnight.

const pad = (value: number) => String(value).padStart(2, '0');

export const WORKDAY_START_MINUTES = 8 * 60;
export const WORKDAY_END_MINUTES = 20 * 60;

/** A date as yyyy-MM-dd, in local time. */
export function isoDate(date: Date): string {
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

/** Today's date as yyyy-MM-dd, in local time. */
export function todayIso(now: Date = new Date()): string {
  return isoDate(now);
}

/** "2026-12-21" + 2 -> "2026-12-23". */
export function addDays(date: string, days: number): string {
  const [y, m, d] = date.split('-').map(Number);
  return isoDate(new Date(y, m - 1, d + days));
}

/** "2026-12-21" -> a Date at local midnight. */
export function parseIsoDate(date: string): Date {
  const [y, m, d] = date.split('-').map(Number);
  return new Date(y, m - 1, d);
}

/** "2026-12-21T09:00:00" -> "09:00". */
export function timeOf(dateTime: string): string {
  return dateTime.substring(11, 16);
}

/** "09:30" -> 570 (minutes since midnight). */
export function toMinutes(time: string): number {
  const [hours, minutes] = time.split(':').map(Number);
  return hours * 60 + minutes;
}

/** 570 -> "09:30". */
export function fromMinutes(totalMinutes: number): string {
  return `${pad(Math.floor(totalMinutes / 60))}:${pad(totalMinutes % 60)}`;
}

/** Minutes since midnight of a local Date. */
export function minutesOfDay(date: Date): number {
  return date.getHours() * 60 + date.getMinutes();
}

/** ("2026-12-21", "09:00") -> "2026-12-21T09:00:00", the format the API expects. */
export function combineDateAndTime(date: string, time: string): string {
  return `${date}T${time}:00`;
}

/** 90 -> "1 h 30 min". */
export function formatDuration(totalMinutes: number): string {
  const hours = Math.floor(totalMinutes / 60);
  const minutes = totalMinutes % 60;
  if (hours && minutes) return `${hours} h ${minutes} min`;
  return hours ? `${hours} h` : `${minutes} min`;
}

/**
 * How a booker is shown to others: an email is cut to the part before "@",
 * so full addresses are never displayed on a shared schedule.
 */
export function displayName(bookedBy: string): string {
  const name = bookedBy.includes('@') ? bookedBy.split('@')[0] : bookedBy;
  return name.replace(/[._-]+/g, ' ').trim() || 'Someone';
}

/** "Mostafa Mohamed" -> "MM". */
export function initials(name: string): string {
  const parts = displayName(name).split(/\s+/).filter(Boolean);
  return parts
    .slice(0, 2)
    .map((p) => p[0]!.toUpperCase())
    .join('');
}
