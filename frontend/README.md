# ClinicBooking Frontend 🏥

Angular **22** (standalone components, signals, lazy-loaded routes) frontend for the
ClinicBooking API. Hand-crafted design system (CSS variables in `src/styles.scss`),
no heavy UI library.

## Pages

| Route | Who | What |
|---|---|---|
| `/` | Everyone | Landing: hero, specializations, featured doctors, how it works |
| `/doctors` | Everyone | Search, filter by specialization, sort, pagination |
| `/doctors/:id` | Everyone / Patient | Doctor profile, pick a date, see free slots, book |
| `/login`, `/register` | Guests | Auth with validation + API error display |
| `/my-appointments` | Logged in | Upcoming/past visits, cancel, reschedule |
| `/profile` | Patient | View/edit profile (DOB, phone, blood type) |
| `/manage` | Doctor/Admin | Confirm / complete / no-show / cancel appointments |
| `/admin` | Admin | Specialization CRUD, add doctor, add working schedule |

## Run in development

```bash
# 1) Start the API first (from repo root)
dotnet run --project src/ClinicBooking.Api        # http://localhost:5097

# 2) Start Angular (from frontend/)
npm install
npm start                                          # http://localhost:4200
```

The dev API URL lives in `src/environments/environment.ts`
(`http://localhost:5097/api`, matching the API's `launchSettings.json`).

Demo logins: `admin@clinic.local / Admin123!`, `dr.sara@clinic.local / Doctor123!`
(patients self-register).

## Build for production

```bash
npm run build
# output: dist/frontend/browser/  (includes web.config for IIS SPA routing)
```

Production config (`src/environments/environment.prod.ts`) uses a **relative**
`apiUrl: '/api'`, which works when the site and API share one domain.
If the API is on a subdomain, change it to e.g. `https://api.yourdomain.com/api`
and rebuild (the API already allows any CORS origin).

## Deploy to MonsterASP.NET (shared Windows hosting / IIS)

Two supported layouts:

### Option A — one domain (recommended, simplest)
1. Publish the API: `dotnet publish src/ClinicBooking.Api -c Release -o publish`
2. Build Angular: `npm run build`
3. Upload the API publish output to the site root (`wwwroot`) via FTP/File Manager.
4. Copy the **contents** of `frontend/dist/frontend/browser/` into the same `wwwroot`
   (keep the API's own `web.config` for ASP.NET Core — see note below).
5. In MonsterASP panel: create a SQL Server database, then set in `appsettings.json`:
   `Database:Provider = SqlServer` and the connection string they give you.
   Also set a real `Jwt:Key` (long random string) — never ship the dev placeholder.
6. Restart the site from the panel and open your domain.

> ⚠️ `web.config` note: the API publish output contains an ASP.NET Core `web.config`
> (runs the .NET app), and Angular ships its own `web.config` (SPA fallback rewrite).
> On a single site you must **merge** them: keep the API's `<aspNetCore>` handler and
> add the Angular `<rewrite>` rule from `frontend/public/web.config` (it already
> excludes `/api/` and real files). Do not overwrite one with the other blindly.

### Option B — two sites/subdomains (cleaner separation)
1. `yourdomain.com` → upload Angular `dist/frontend/browser/` contents only
   (its `web.config` handles SPA routing as-is).
2. `api.yourdomain.com` → upload the API publish output only.
3. Set `apiUrl` in `environment.prod.ts` to `https://api.yourdomain.com/api`, rebuild, re-upload.
4. Configure the SQL Server connection string + `Jwt:Key` on the API site as above.

## Project structure

```
src/app/
├── core/       # models (DTO mirrors), auth service, API service,
│               # JWT + error interceptors, route guards, toast service
├── shared/     # navbar, footer, toasts, doctor card
└── features/   # one lazy-loaded component per page
```

Notes for learning: components are standalone; state uses **signals**;
forms use **Reactive Forms** with validators mirroring the API rules;
every HTTP call goes through interceptors that attach the JWT and
handle expired sessions (401 → logout + redirect to login).
