import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Booking } from '../models/booking';
import { Room } from '../models/room';

@Injectable({ providedIn: 'root' })
export class RoomService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/rooms`;

  getRooms(): Observable<Room[]> {
    return this.http.get<Room[]>(this.baseUrl);
  }

  /** @param date The day to show, as yyyy-MM-dd. */
  getBookings(roomId: number, date: string): Observable<Booking[]> {
    return this.http.get<Booking[]>(`${this.baseUrl}/${roomId}/bookings`, { params: { date } });
  }
}
