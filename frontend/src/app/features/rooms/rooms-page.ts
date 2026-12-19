import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, forkJoin, map, of, switchMap } from 'rxjs';
import { Clock } from '../../core/clock';
import { toApiError } from '../../core/http/api-error';
import { Booking } from '../../core/models/booking';
import { Room } from '../../core/models/room';
import { roomDetails } from '../../core/models/room-details';
import { RoomService } from '../../core/services/room.service';
import { CountUp } from '../../shared/count-up.directive';
import { todayIso } from '../../shared/date-time';
import { Reveal } from '../../shared/reveal.directive';
import { barPosition, roomStatus } from '../../shared/room-status';

const HEADLINE_WORDS = ['stand-ups', 'workshops', 'client calls', 'brainstorms', 'all-hands'];

const SIZE_FILTERS = [
  { label: 'Any size', min: 0 },
  { label: '4+ people', min: 4 },
  { label: '8+ people', min: 8 },
  { label: '12+ people', min: 12 },
];

@Component({
  selector: 'app-rooms-page',
  imports: [RouterLink, CountUp, Reveal],
  templateUrl: './rooms-page.html',
  styleUrl: './rooms-page.css',
})
export class RoomsPage implements OnInit {
  private readonly roomService = inject(RoomService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly clock = inject(Clock);

  protected readonly rooms = signal<Room[]>([]);
  /** Today's bookings per room id; missing when they couldn't be loaded (the card then shows no status). */
  protected readonly todaysBookings = signal<Record<number, Booking[]>>({});
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);

  protected readonly sizeFilters = SIZE_FILTERS;
  protected readonly search = signal('');
  protected readonly minCapacity = signal(0);
  protected readonly floor = signal<number | null>(null);

  protected readonly floors = computed(() => [...new Set(this.rooms().map((r) => r.floor))].sort((a, b) => a - b));

  protected readonly filteredRooms = computed(() => {
    const term = this.search().trim().toLowerCase();
    return this.rooms().filter(
      (room) =>
        room.capacity >= this.minCapacity() &&
        (this.floor() === null || room.floor === this.floor()) &&
        (!term || room.name.toLowerCase().includes(term)),
    );
  });

  protected readonly totalSeats = computed(() => this.rooms().reduce((sum, r) => sum + r.capacity, 0));
  protected readonly officeOpen = computed(() => {
    const hour = this.clock.now().getHours();
    return hour >= 8 && hour < 20;
  });
  protected readonly freeNowCount = computed(
    () => this.rooms().filter((r) => this.statusOf(r.id)?.kind === 'free').length,
  );

  protected readonly details = roomDetails;
  protected readonly barPosition = barPosition;

  /** The word that rotates in the hero headline ("A room for your workshops"). */
  private readonly wordIndex = signal(0);
  protected readonly headlineWord = computed(() => HEADLINE_WORDS[this.wordIndex()]);

  protected readonly steps = [
    { title: 'Pick a room', text: 'Filter by size or floor and see which rooms are free right now.' },
    { title: 'Choose a slot', text: 'Click a free gap on the day timeline, or type the times yourself.' },
    { title: "You're booked", text: 'Your meeting appears on the timeline straight away. Plans changed? Cancel it in one click.' },
  ];

  protected scrollToRooms(section: HTMLElement): void {
    const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    section.scrollIntoView({ behavior: reduceMotion ? 'auto' : 'smooth', block: 'start' });
  }

  ngOnInit(): void {
    this.loadRooms();
    const timer = setInterval(() => this.wordIndex.update((i) => (i + 1) % HEADLINE_WORDS.length), 2600);
    this.destroyRef.onDestroy(() => clearInterval(timer));
  }

  protected loadRooms(): void {
    this.loading.set(true);
    this.error.set(null);
    const today = todayIso();

    this.roomService
      .getRooms()
      .pipe(
        switchMap((rooms) => {
          this.rooms.set(rooms);
          this.loading.set(false);
          // Today's schedule per room, for the live status. A failure here only hides the status.
          const perRoom = rooms.map((room) =>
            this.roomService.getBookings(room.id, today).pipe(
              map((bookings) => [room.id, bookings] as const),
              catchError(() => of(null)),
            ),
          );
          return perRoom.length ? forkJoin(perRoom) : of([]);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (results) => {
          const byRoom: Record<number, Booking[]> = {};
          for (const result of results) if (result) byRoom[result[0]] = result[1];
          this.todaysBookings.set(byRoom);
        },
        error: (error) => {
          this.error.set(toApiError(error).message);
          this.loading.set(false);
        },
      });
  }

  protected statusOf(roomId: number) {
    const bookings = this.todaysBookings()[roomId];
    return bookings ? roomStatus(bookings, this.clock.now()) : null;
  }

  protected clearFilters(): void {
    this.search.set('');
    this.minCapacity.set(0);
    this.floor.set(null);
  }
}
