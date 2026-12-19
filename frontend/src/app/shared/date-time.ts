// Helpers for the API's local date/time strings ("2026-12-21T09:00:00").
// They work on local time on purpose: Date.toISOString() is UTC and can return the wrong day near midnight.

const pad = (value: number) => String(value).padStart(2, '0');

/** Today's date as yyyy-MM-dd, in local time. */
export function todayIso(now: Date = new Date()): string {
  return `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}`;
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

/** ("2026-12-21", "09:00") -> "2026-12-21T09:00:00", the format the API expects. */
export function combineDateAndTime(date: string, time: string): string {
  return `${date}T${time}:00`;
}
