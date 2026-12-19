import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CreatedBooking, CreateBookingRequest } from '../models/booking';
import { MyBookingsStore } from './my-bookings.store';

@Injectable({ providedIn: 'root' })
export class BookingService {
  private readonly http = inject(HttpClient);
  private readonly myBookings = inject(MyBookingsStore);
  private readonly baseUrl = `${environment.apiUrl}/api/bookings`;

  /** Creates a booking and keeps its cancel token, so only this browser can cancel it. */
  create(request: CreateBookingRequest): Observable<CreatedBooking> {
    return this.http
      .post<CreatedBooking>(this.baseUrl, request)
      .pipe(tap((booking) => this.myBookings.add(booking.id, booking.cancelToken)));
  }

  /** Cancels a booking made in this browser, sending its cancel token. */
  cancel(bookingId: number): Observable<void> {
    const headers = new HttpHeaders({ 'X-Cancel-Token': this.myBookings.tokenFor(bookingId) ?? '' });
    return this.http
      .delete<void>(`${this.baseUrl}/${bookingId}`, { headers })
      .pipe(tap(() => this.myBookings.remove(bookingId)));
  }
}
