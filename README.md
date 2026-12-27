# MediBook

A platform for booking medical appointments. Patients find doctors, book and pay for appointments from a mobile app, while doctors and administrators manage schedules, appointments and medical records from a desktop app.

Seminar project for the course **Razvoj softvera II** (Software Development II), FIT, academic year 2025/2026.

> **Status: in development.** The database, authentication, reference data, doctor management and doctor schedules are implemented in the API. Appointment booking, payments, messaging, the recommender and both Flutter apps are not implemented yet. See [Project status](#project-status) and [Known issues](#known-issues).

## Contents

- [Architecture](#architecture)
- [Project status](#project-status)
- [Known issues](#known-issues)
- [Getting started](#getting-started)
- [Test accounts](#test-accounts)
- [API overview](#api-overview)
- [Database](#database)
- [Development](#development)

## Architecture

| Project | Responsibility |
| --- | --- |
| `MediBook.API` | REST API: controllers, middleware, JWT, Swagger |
| `MediBook.Services` | Business logic, EF Core `DbContext`, entities, migrations, seed data |
| `MediBook.Model` | Requests, responses, search objects, enums and exceptions |
| `MediBook.Contracts` | Shared by the API and Worker: `.env` configuration and RabbitMQ queue names |
| `MediBook.Worker` | Separate service for sending emails from RabbitMQ messages |
| `MediBook.Tests` | xUnit tests |
| `UI/` | Location for the Flutter desktop and mobile apps |

**In use:** .NET 8, ASP.NET Core Identity, Entity Framework Core 8, SQL Server 2022, JWT, Mapster, Swagger, xUnit, Docker Compose.

**Planned:** Flutter (Windows and Android), RabbitMQ 3.12 messaging, Stripe sandbox, SignalR, SMTP email. RabbitMQ already runs in Docker Compose, but no messages are sent yet.

## Project status

Compared with the functionality in the project proposal:

| Area | Status | Details |
| --- | --- | --- |
| Database | Done | Schema for all planned features, initial migration, automatic seed data |
| Authentication | Done (API) | Patient registration, login, logout with token revocation, password change, role-based access |
| Reference data | Done (API) | CRUD for countries, cities, specializations, blood types and document types; appointment statuses can be viewed and edited |
| Doctors | Done (API) | CRUD, search, filters, sorting, paging, image upload; deletion is blocked while the doctor has upcoming active appointments |
| Doctor schedules | Done (API) | Working hours CRUD with overlap checks, calculation of available slots |
| Error handling and logging | Done | Uniform error format, structured request logs |
| Email Worker | Skeleton | Starts and reads its configuration; no RabbitMQ consumer or email sending |
| Appointments | Database only | Booking, approval, rejection, cancellation and status history |
| Medical records, prescriptions, documents | Database only | |
| Reviews | Database only | |
| Payments and refunds | Database only | Stripe keys are read from `.env`, but Stripe is not integrated |
| Notifications | Database only | SignalR is not integrated |
| Patient profile and insurance | Database only | Personal data is saved only at registration |
| Recommender | Database only | Search history table and specialization keywords exist; searches are not recorded yet |
| PDF reports and dashboard | Not started | |
| Desktop app (Flutter, Windows) | Not started | |
| Mobile app (Flutter, Android) | Not started | |

"Database only" means that the tables and seed data exist, but there are no API endpoints.

### Planned recommender

Doctor recommendations will combine two approaches, each with an explanation shown to the patient:

- **Content-based:** cosine similarity over TF-IDF vectors of specialization keywords, based on the patient's past appointments and searches.
- **Rating and availability:** `0.6 * normalized rating + 0.4 * availability in the next 7 days`, used for new patients and as a supplement.

## Known issues

**The API does not currently start.** Two changes are needed in `MediBook.API/Program.cs`:

1. These registrations are placed after `builder.Build()`, so startup fails with `Unable to resolve service for type 'ICurrentUser'`. Move them above `var app = builder.Build();`:

   ```csharp
   builder.Services.AddMediBookAuthorization();
   builder.Services.AddHttpContextAccessor();
   builder.Services.AddScoped<ICurrentUser, CurrentUser>();
   ```

2. `app.UseAuthorization()` is missing. Without it, authorization runs before authentication, and requests with a valid token return `401`. Add it after the request logging middleware:

   ```csharp
   app.UseAuthentication();
   app.UseMiddleware<RequestLoggingMiddleware>();
   app.UseAuthorization();
   ```

The instructions below assume that both changes have been made.

## Getting started

### Prerequisites

- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0), only for running the API outside Docker, running tests or adding migrations

### Configuration

Configuration is read from `.env` in the repository root. If the file is missing, copy `.env.example` to `.env` and fill in every value.

| Variables | Purpose |
| --- | --- |
| `DB_SERVER`, `DB_NAME`, `DB_USER`, `SA_PASSWORD` | SQL Server connection; `DB_NAME` is the student index number without the `IB` prefix |
| `JWT_KEY`, `JWT_ISSUER`, `JWT_AUDIENCE`, `JWT_EXPIRES_MINUTES` | Access tokens; the key must have at least 32 characters |
| `RABBITMQ_HOST`, `RABBITMQ_PORT`, `RABBITMQ_USER`, `RABBITMQ_PASSWORD` | RabbitMQ connection |
| `STRIPE_SECRET_KEY`, `STRIPE_PUBLISHABLE_KEY`, `STRIPE_WEBHOOK_SECRET` | Stripe sandbox |
| `SMTP_HOST`, `SMTP_PORT`, `SMTP_USER`, `SMTP_PASSWORD`, `SMTP_FROM` | Outgoing email (Worker) |

The API and Worker each check the variables they need at startup, and exit with a list of any that are missing. Stripe variables must therefore be set even though payments are not implemented.

### Run with Docker

```bash
docker compose up --build
```

| Service | Address |
| --- | --- |
| Swagger | http://localhost:5000/swagger |
| API base URL | http://localhost:5000/api |
| RabbitMQ management | http://localhost:15672 (credentials from `.env`) |
| SQL Server | `localhost,1433` (user `sa`, password from `.env`) |

On startup, the API creates the database, applies migrations and, if there are no users, adds the seed data.

If port 1433 is already used by a local SQL Server, stop that service or change the port mapping in `docker-compose.yml`. If you change it, also update `DB_SERVER` in `.env` for running the API locally.

To delete the database and start again:

```bash
docker compose down -v
```

### Run the API locally

```bash
docker compose up -d sqlserver rabbitmq
dotnet run --project MediBook.API
```

`DB_SERVER` in `.env` should be `localhost,1433`. Docker Compose overrides it for the containers.

## Test accounts

The password for all seeded accounts is `test`.

| Username | Role | `clientApp` |
| --- | --- | --- |
| `desktop` | Admin | `Desktop` |
| `doktor` | Doctor | `Desktop` |
| `mobile` | Patient | `Mobile` |

The seed data includes 12 doctors and 10 patients with appointments, payments, medical records and reviews. New passwords need at least 8 characters, including an uppercase letter, a lowercase letter and a digit.

To sign in through Swagger:

1. Send `POST /api/auth/login`:

   ```json
   {
     "userName": "desktop",
     "password": "test",
     "clientApp": "Desktop"
   }
   ```

2. Copy `accessToken` from the response.
3. Click **Authorize** and paste the token without the word `Bearer`.

Administrators and doctors can sign in only with `Desktop`, and patients only with `Mobile`.

## API overview

| Endpoint | Methods | Access |
| --- | --- | --- |
| `/api/auth/register`, `/api/auth/login` | POST | Public |
| `/api/auth/logout`, `/api/auth/change-password` | POST | Signed-in users |
| `/api/countries`, `/api/cities`, `/api/specializations`, `/api/bloodtypes`, `/api/documenttypes` | GET, POST, PUT, DELETE | Read: public; write: Admin |
| `/api/appointmentstatuses` | GET, PUT | Read: signed-in users; write: Admin |
| `/api/doctors` | GET, POST, PUT, DELETE | Read: signed-in users; write: Admin |
| `/api/doctors/{id}/image` | GET, PUT, DELETE | Read: public; write: Admin |
| `/api/doctors/{doctorId}/schedules` | GET, POST, PUT, DELETE | Read: signed-in users; write: Admin, or the doctor for their own schedule |
| `/api/doctors/{doctorId}/available-slots?date=YYYY-MM-DD` | GET | Signed-in users |

- **Paging:** reference data and doctor lists accept `page`, `pageSize` (default 20, maximum 100) and `retrieveAll`.
- **Search:** use `fts` for text search. Doctors can also be filtered by `specializationId`, `cityId`, `minRating`, `minPrice` and `maxPrice`, and sorted with `sortBy` (`Name`, `RatingDesc`, `PriceAsc`, `PriceDesc`).
- **Images:** JPEG or PNG up to 2 MB, checked by file content.
- **Errors:** all errors contain `message`, `errors` (by field, for validation) and `traceId`, which can be used to find the request in the logs. Messages are in Bosnian.

## Database

The schema is created with EF Core Code First and configured with the Fluent API.

| Group | Tables |
| --- | --- |
| Users | `Users`, `Roles`, `UserRoles` and other Identity tables, `RevokedTokens` |
| Profiles | `Patients`, `PatientInsurances`, `Doctors`, `DoctorSchedules` |
| Appointments | `Appointments`, `AppointmentStatusHistory`, `Payments`, `Reviews` |
| Medical data | `MedicalRecords`, `Prescriptions`, `PrescriptionItems`, `Documents`, `DocumentContents` |
| Activity | `Notifications`, `SearchHistory` |
| Reference data | `Countries`, `Cities`, `Specializations`, `AppointmentStatuses`, `BloodTypes`, `DocumentTypes` |

## Development

### Tests

```bash
dotnet test
```

The tests currently cover the calculation of available slots.

### Migrations

```bash
dotnet tool install --global dotnet-ef --version 8.0.11
dotnet ef migrations add <Name> --project MediBook.Services --startup-project MediBook.API
```

New migrations are applied the next time the API starts.

### Flutter apps

The commands for creating the apps and the API addresses they will use are in [UI/README.md](UI/README.md) (in Bosnian).
