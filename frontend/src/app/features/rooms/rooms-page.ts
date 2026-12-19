import { Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { toApiError } from '../../core/http/api-error';
import { Room } from '../../core/models/room';
import { RoomService } from '../../core/services/room.service';

@Component({
  selector: 'app-rooms-page',
  imports: [RouterLink],
  templateUrl: './rooms-page.html',
  styleUrl: './rooms-page.css',
})
export class RoomsPage implements OnInit {
  private readonly roomService = inject(RoomService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly rooms = signal<Room[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.loadRooms();
  }

  protected loadRooms(): void {
    this.loading.set(true);
    this.error.set(null);

    this.roomService
      .getRooms()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (rooms) => {
          this.rooms.set(rooms);
          this.loading.set(false);
        },
        error: (error) => {
          this.error.set(toApiError(error).message);
          this.loading.set(false);
        },
      });
  }
}
