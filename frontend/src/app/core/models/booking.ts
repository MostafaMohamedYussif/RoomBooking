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

/** Returned only when a booking is created: the token is needed to cancel it and is never sent again. */
export interface CreatedBooking extends Booking {
  cancelToken: string;
}

export interface CreateBookingRequest {
  roomId: number;
  title: string;
  bookedBy: string;
  startTime: string;
  endTime: string;
}
