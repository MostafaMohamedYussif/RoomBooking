# Room Booking

A small meeting-room booking app: pick a room, see its day, book a free slot, cancel your own booking.

- **Backend:** ASP.NET Core 8 Web API, EF Core 8 with SQLite, Swagger
- **Frontend:** Angular 22 (standalone components, signals, reactive forms)
- **Extras:** Docker Compose, 47 unit tests, a Postman collection that checks every endpoint and rule

---

## Run it

### Option 1: Docker (one command)

Needs Docker Desktop.

```bash
docker compose up --build
```

| What | URL |
|---|---|
| App | http://localhost:8080 |
| API (Swagger) | http://localhost:5000/swagger |
| Health check | http://localhost:5000/health |

Two images start together: `api` (.NET) and `web` (nginx serving the Angular build). nginx also forwards `/api` to the API container, so the browser talks to one origin and needs no CORS. The web container waits until the API's health check passes.

The SQLite database lives in a named volume, so bookings survive a restart.

```bash
docker compose down      # stop; bookings are kept
docker compose down -v   # stop and delete the database
```

The office time zone defaults to `Africa/Cairo`. To use another one, set `TZ` first, e.g. in PowerShell `$env:TZ = "Europe/London"`, then `docker compose up`.

### Option 2: Run locally

Needs the .NET 8 SDK and a current Node.js LTS (the Docker build uses Node 24).

**API** (http://localhost:5000, opens Swagger):

```bash
cd backend
dotnet run --project src/RoomBooking.Api
```

The database file is created and migrated on startup, and five rooms are seeded. Nothing to set up.

**Frontend** (http://localhost:4200):

```bash
cd frontend
npm install
npm start
```

In development the frontend calls the API at `http://localhost:5000`. The API allows that origin through CORS (`Cors:AllowedOrigins` in `appsettings.json`).

### Tests

```bash
cd backend
dotnet test
```

47 unit tests cover the time rules, the overlap check (including back-to-back bookings) and `BookingService`: create, conflicts, cancel tokens and conflict messages. Time is faked with `FakeTimeProvider`, so tests never depend on today's date.

### Postman

Import `postman/RoomBooking.postman_collection.json` and click **Run collection** with the API running. It has 40 requests with assertions: the happy paths, every 400/404/409/403 case, and cleanup of what it booked. Dates are computed at run time, so it works on any day. To run it against Docker through nginx, change the `baseUrl` variable to `http://localhost:8080`.

---

## API

| Method | Route | Does | Responses |
|---|---|---|---|
| GET | `/api/rooms` | Lists the rooms | 200 |
| GET | `/api/rooms/{id}/bookings?date=yyyy-MM-dd` | A room's bookings for one day, by start time | 200, 400, 404 |
| POST | `/api/bookings` | Books a room | 201, 400, 404, 409 |
| DELETE | `/api/bookings/{id}` | Cancels a booking (needs `X-Cancel-Token`) | 204, 403, 404 |
| GET | `/api/bookings/{id}` | One booking (the `Location` of a 201) | 200, 404 |

Create a booking:

```json
POST /api/bookings
{
  "roomId": 1,
  "title": "Sprint planning",
  "bookedBy": "Mostafa",
  "startTime": "2026-12-21T09:00:00",
  "endTime": "2026-12-21T10:00:00"
}
```

The 201 response includes a `cancelToken`, returned this one time only. Send it back to cancel:

```
DELETE /api/bookings/12
X-Cancel-Token: 3f9c...
```

### Booking rules

| Rule | If broken |
|---|---|
| All fields present and well formed (title and bookedBy up to 100 characters) | 400 |
| End is after start | 400 |
| Start is not in the past | 400 |
| Starts and ends on the same day, between 08:00 and 20:00 | 400 |
| At most 4 hours long | 400 |
| The room exists | 404 |
| Doesn't overlap another booking in the room. Back-to-back is fine: 09:00–10:00 then 10:00–11:00 | 409 |

### Errors

Every error is `application/problem+json` (RFC 7807) with a `traceId` that matches the server logs. Messages say what is wrong **and** what to do, so the frontend shows them as they are:

```json
{
  "status": 409,
  "title": "Conflict",
  "detail": "The room is already booked from 09:00 to 11:00. Check the room's schedule to see the booked and available times, then choose a free slot.",
  "traceId": "00-4bf9..."
}
```

Validation errors list every field at once, under the JSON names the client sent (`startTime`, not `StartTime`). Unexpected errors are logged and return a generic 500 with no internal details.

---

## How it's built

### Backend: Clean Architecture

```
backend/
  src/
    RoomBooking.Domain          Entities (Room, Booking), BookingPolicy: the rules. No dependencies.
    RoomBooking.Application     Services, DTOs, repository and unit-of-work interfaces, exceptions
    RoomBooking.Infrastructure  EF Core DbContext, configurations, migrations, seed, repositories
    RoomBooking.Api             Controllers, error handling, Program.cs (DI, CORS, Swagger)
  tests/
    RoomBooking.Tests           xUnit: domain rules and BookingService with in-memory fakes
```

References point inward only: Api → Application and Infrastructure; Infrastructure → Application; Application → Domain. Application owns the interfaces (`IBookingRepository`, `IUnitOfWork`) and Infrastructure implements them, so the booking logic never touches EF Core and is tested without a database.

> **A deliberate trade-off.** Four projects is more structure than a two-endpoint app strictly needs; a single project with folders would work. I chose it because it's how I'd start a service that's expected to grow, and it makes the rules easy to test in isolation. I kept the rest light: no MediatR, AutoMapper or FluentValidation. Controllers are one line each; mapping is a static `FromEntity` on each DTO; input checks are DataAnnotations, and the business rules live in `BookingPolicy` and `BookingService`.

### Decisions worth explaining

**Two people booking the same slot at the same moment.** The overlap check and the insert run inside one serializable transaction (`IUnitOfWork.ExecuteInTransactionAsync`). On SQLite that takes the write lock up front, so the second request waits, then sees the first booking and gets a 409. Exactly one wins. On SQL Server or PostgreSQL I'd keep the transaction and add a database-level guard (e.g. a PostgreSQL exclusion constraint).

**Overlap uses half-open intervals.** `start < other.End && end > other.Start`. That's what lets back-to-back bookings through.

**Who may cancel.** There are no user accounts in the task, but letting anyone cancel anyone's meeting would be a bad experience. So creating a booking returns a random 128-bit cancel token. Only its SHA-256 hash is stored, and it's compared in constant time. The frontend keeps the token in `localStorage` and shows a Cancel button only on your own bookings. Without the right token the API returns 403.

**Conflict messages stay private.** A 409 says *when* the room is busy, not *what* the meeting is. Touching bookings are merged into one busy block, so 09:00–10:00 plus 10:00–11:00 reads "from 09:00 to 11:00" and never suggests 10:00 is free.

**Time.** The app uses `TimeProvider`, so "now" can be faked in tests. Reads use a date-range query (index-friendly, on `RoomId, StartTime`) rather than `.Date`.

### Frontend

```
frontend/src/app/
  core/       HTTP services (rooms, bookings), models, error parsing, toast service, clock, "my bookings" store
  features/
    rooms/            Rooms page: cards with capacity, floor and what's free now
    room-schedule/    One room's day: date picker, timeline, booking form, cancel with confirmation
  shared/     Small directives (scroll reveal, count-up)
```

- All HTTP calls are in services; components only call them.
- Every page has loading and error states (with *Try again*).
- The booking form checks the same rules as the API before sending (required fields, end after start, not in the past, working hours, 4 hours max), and still shows any error the API returns, such as a 409.
- Clicking a free gap in the timeline fills the form.
- Cancel asks for confirmation in a dialog.
- Animations respect *prefers-reduced-motion*.

---

## Assumptions

- **One office, one time zone.** Times are office local time and are stored as sent (`2026-12-21T09:00:00`). A time sent in UTC (ending in `Z`) is converted to office time first.
- **"No past bookings"** means the start time can't be earlier than now.
- **Rooms are seeded, not managed.** There are no endpoints to add or edit rooms. Five rooms are seeded: Orbit, Nova, Atlas, Zenith and Galaxy Boardroom.
- **No authentication.** The task has none, so `bookedBy` is free text. Cancel tokens stand in for ownership (see above). A token lives in the browser that made the booking; another browser can see the booking but can't cancel it.
- **Past bookings** are shown but can't be cancelled from the UI, and past days can't be booked.
- **Room photos, taglines and amenities** are frontend-only presentation. The API's room has just the fields the task needs (id, name, capacity, floor).
- **`GET /api/bookings/{id}`** was added so the 201 response has a real `Location`.

## With more time

- **Real users.** Sign-in (e.g. Entra ID / OIDC) instead of cancel tokens, so people can cancel from any device and see "my bookings".
- **Integration tests.** `WebApplicationFactory` tests over HTTP, including two parallel bookings for the same slot to prove one gets 409.
- **A server database.** SQL Server or PostgreSQL with a database-level no-overlap guard.
- **Edit a booking** (change its time) instead of cancel and rebook.
- **Recurring bookings** and a week view.
- **Frontend tests** for the form validators and services.
- **CI.** GitHub Actions to build, run tests and the Postman collection (with Newman), and build the Docker images on every push.
- **Rate limiting** on `POST /api/bookings`.

## Credits

Room and hero photos from [Unsplash](https://unsplash.com), used under the Unsplash License.
