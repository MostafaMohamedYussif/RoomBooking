/** Times are office local time without an offset, e.g. "2026-12-21T09:00:00". */
export interface Booking {
  id: number;
  roomId: number;
  title: string;
  bookedBy: string;
  startTime: string;
  endTime: string;
  createdAt: string;
}

export interface CreateBookingRequest {
  roomId: number;
  title: string;
  bookedBy: string;
  startTime: string;
  endTime: string;
}
