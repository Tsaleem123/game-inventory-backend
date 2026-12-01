# Game Inventory Backend

The ASP.NET Core (.NET 10) Web API behind [Game Inventory](https://github.com/Tsaleem123/game-inventory-frontend). It handles user accounts (sign-up with email confirmation, login, password reset), searches games through the [IGDB](https://www.igdb.com/) API, and stores each user's saved games, ratings and play status in SQL Server.

This guide gets it running on your own computer, on **macOS** or **Windows**. The first time takes roughly 30–45 minutes, mostly installing tools and getting API keys.

> **Setting up the whole app?** Do this backend first, then the [frontend](https://github.com/Tsaleem123/game-inventory-frontend#readme), which takes about 5 minutes.

---

## Contents

1. [Checklist](#1-checklist)
2. [Install the tools](#2-install-the-tools)
3. [Start SQL Server](#3-start-sql-server)
4. [Get your keys](#4-get-your-keys)
5. [Clone and configure](#5-clone-and-configure)
6. [Run the API](#6-run-the-api)
7. [Connect the frontend and sign up](#7-connect-the-frontend-and-sign-up)
8. [Troubleshooting](#8-troubleshooting)
9. [Reference](#9-reference)

---

## 1. Checklist

Each step below ends with a ✅ **Check**. Don't move on until it passes: most setup problems come from a step that quietly didn't work and only shows up later.

| You need | macOS | Windows |
|---|---|---|
| .NET 10 SDK | ✔ | ✔ |
| SQL Server | runs in **Docker** | **LocalDB** (or Docker) |
| Git | ✔ | ✔ |
| A free Twitch developer app (gives you the IGDB keys) | ✔ | ✔ |
| *Optional:* an email account that can send over SMTP (Gmail works) | ✔ | ✔ |

> **You can skip email for local development.** New accounts must click a link in a confirmation email before they can log in. If you leave the email settings empty, the API prints that email, link included, in its terminal instead of sending it. Set up real email only when you want emails to actually arrive.

---

## 2. Install the tools

### macOS

1. **.NET 10 SDK.** Download the installer from [dotnet.microsoft.com/download/dotnet/10.0](https://dotnet.microsoft.com/download/dotnet/10.0). Pick **Arm64** on Apple Silicon (M1–M4) or **x64** on Intel (Apple menu → *About This Mac* tells you which). Or, with [Homebrew](https://brew.sh): `brew install --cask dotnet-sdk`
2. **Docker Desktop** from [docker.com/products/docker-desktop](https://www.docker.com/products/docker-desktop/). Open it and wait until it shows **Engine running**.
   - **Apple Silicon only:** Docker Desktop → **Settings → General** → turn on **Use Rosetta for x86_64/amd64 emulation on Apple Silicon**, then **Apply & restart**. SQL Server has no native Arm build and crashes without this.
3. **Git** is built in. Run `git --version`; if macOS offers to install the Command Line Tools, accept.

✅ **Check** (in Terminal):
```bash
dotnet --version
```
```bash
docker --version
```
The first should print `10.x.x`. Having an older .NET (8 or 9) installed as well is fine.

### Windows

Use **PowerShell** for every command in this guide (Start menu → type *PowerShell*).

1. **.NET 10 SDK:** `winget install Microsoft.DotNet.SDK.10`, or the **x64** installer from [dotnet.microsoft.com/download/dotnet/10.0](https://dotnet.microsoft.com/download/dotnet/10.0).
2. **SQL Server Express LocalDB.** If you have **Visual Studio 2022** with the *ASP.NET and web development* workload, you already have it. Otherwise run the [SQL Server Express installer](https://www.microsoft.com/en-us/sql-server/sql-server-downloads), choose **Download Media**, select **LocalDB**, and run the `.msi` it downloads.
3. **Git:** `winget install Git.Git`, or download it from [git-scm.com/download/win](https://git-scm.com/download/win).

**Close and reopen PowerShell** so it picks up the new commands.

✅ **Check:**
```powershell
dotnet --version
```
```powershell
sqllocaldb info
```
The first should print `10.x.x`; the second should list `MSSQLLocalDB`.

---

## 3. Start SQL Server

You only need a running SQL Server. **The API creates the `GameInventory` database and all its tables itself the first time it starts.**

### macOS (Docker)

Copy this exactly, single quotes included:

```bash
docker run -d --name gameinventory-sql \
  -e 'ACCEPT_EULA=Y' \
  -e 'MSSQL_SA_PASSWORD=GameInv_Dev123' \
  -p 1433:1433 \
  mcr.microsoft.com/mssql/server:2022-latest
```

The first run downloads about 1.5 GB. Then give SQL Server about 20 seconds to boot. On Apple Silicon you'll see a warning that the image's platform `linux/amd64` doesn't match the host; that's expected and harmless with Rosetta on.

✅ **Check:** `docker ps` lists `gameinventory-sql` with a status of **Up**. If it isn't there, run `docker logs gameinventory-sql` and see [Troubleshooting](#8-troubleshooting).

- `GameInv_Dev123` is a local-only password. If you pick your own, it needs 8+ characters with upper case, lower case, a digit and a symbol, or SQL Server refuses to start. Avoid `!`, `$` and quote marks: the Mac terminal treats them specially and will mangle the command.
- After restarting your Mac, open Docker Desktop, then run `docker start gameinventory-sql`.

Your connection string (you'll paste it in step 5):
```
Server=localhost,1433;Database=GameInventory;User Id=sa;Password=GameInv_Dev123;TrustServerCertificate=True
```

### Windows (LocalDB)

```powershell
sqllocaldb start MSSQLLocalDB
```

✅ **Check:** it prints `LocalDB instance "MSSQLLocalDB" started.`

Your connection string (you'll paste it in step 5):
```
Server=(localdb)\MSSQLLocalDB;Database=GameInventory;Trusted_Connection=True;TrustServerCertificate=True
```

**Other Windows options.** With a full SQL Server Express install, use `Server=localhost\SQLEXPRESS;Database=GameInventory;Trusted_Connection=True;TrustServerCertificate=True`. To use Docker on Windows instead, install Docker Desktop and run the macOS command above as **one line** (PowerShell doesn't understand the `\` line breaks), then use the macOS connection string.

---

## 4. Get your keys

You'll collect three values here (five with email). Keep them in a scratch note until step 5.

### IGDB (game data), via Twitch

1. Turn on **two-factor authentication** in your Twitch account (*Settings → Security and Privacy*). Twitch won't let you register an app without it.
2. Sign in at [dev.twitch.tv/console](https://dev.twitch.tv/console) → **Register Your Application**:
   - **Name:** anything unique, e.g. `GameInventory-Local-YourName`
   - **OAuth Redirect URLs:** `http://localhost`
   - **Category:** *Application Integration*
   - **Client Type:** *Confidential*
3. Open the app → copy the **Client ID** → click **New Secret** → copy the **Client Secret**. Twitch shows the secret only once.

### Email (optional: Gmail)

**Skip this section** if you're happy to read sign-up and password-reset links from the API's terminal (see step 7). Otherwise, Gmail rejects your normal password from apps, so make an **App Password**:

1. Turn on **2-Step Verification** at [myaccount.google.com/security](https://myaccount.google.com/security).
2. Go to [myaccount.google.com/apppasswords](https://myaccount.google.com/apppasswords), create one named `GameInventory`, and copy the 16 characters **without the spaces**.

Other providers work too: use their SMTP server name. The port is 587 (STARTTLS).

### JWT secret

A random string the API signs login tokens with. It must be **at least 32 characters**, or logging in fails.

macOS:
```bash
openssl rand -base64 48
```

Windows (PowerShell):
```powershell
[Convert]::ToBase64String((1..48 | ForEach-Object { Get-Random -Maximum 256 }))
```

---

## 5. Clone and configure

### Clone

```bash
git clone https://github.com/Tsaleem123/game-inventory-backend.git
```
```bash
cd game-inventory-backend/GameInventory
```

(Same commands on both systems. **GitHub Desktop** works too: *File → Clone Repository*.)

### Create `.env`

All settings and secrets live in a file called `.env`. It is git-ignored, so it never gets committed.

> ⚠️ `.env` goes **inside the `GameInventory` folder**, next to `GameInventory.csproj`, **not** in the repository root.

macOS:
```bash
cp .env.example .env
```

Windows:
```powershell
Copy-Item .env.example .env
```

Open `GameInventory/.env` in any editor (VS Code, Notepad, TextEdit) and fill it in:

| Line | What to put |
|---|---|
| `ConnectionStrings__DefaultConnection` | Your connection string from step 3, **inside single quotes**. The template has the macOS and Windows versions; keep one and delete or comment out the other. |
| `JwtSettings__Secret` | The random string from step 4 |
| `IGDB_Client` / `IGDB_Secret` | Your Twitch Client ID and Client Secret |
| `EmailSettings__SenderEmail` | *Optional.* Your Gmail address; leave empty to print emails in the terminal |
| `EmailSettings__Password` | *Optional.* The 16-character App Password; leave empty to print emails in the terminal |

Leave every other line as it is. The defaults match the frontend (`http://localhost:5173`) and the port the frontend expects (`5202`).

Things that trip people up:
- The **double underscore** (`__`) is intentional: .NET maps `JwtSettings__Secret` onto `JwtSettings:Secret` in `appsettings.json`.
- **Windows:** Notepad may save the file as `.env.txt`. In File Explorer turn on *View → Show → File name extensions* and make sure the name is exactly `.env`.
- **Windows:** keep the single quotes around the connection string, so the `\` in `(localdb)\MSSQLLocalDB` is read literally.

✅ **Check:** `.env` sits next to `.env.example` and `GameInventory.csproj`, and the connection string, JWT secret and both IGDB lines are filled in.

---

## 6. Run the API

From the `GameInventory` folder, the same on macOS and Windows:

```bash
dotnet run
```

The first start takes a little longer because it restores packages and creates the database. It's ready when you see:

```
Now listening on: http://localhost:5202
```

Leave this window open while you use the app. **Ctrl + C** stops it.

✅ **Check:** open [http://localhost:5202/swagger](http://localhost:5202/swagger). You should see the list of endpoints. To check IGDB too, expand **GET /api/Search**, click **Try it out**, enter `zelda` as the query and click **Execute**: you should get a list of games back.

### From an IDE

Open `GameInventory.sln` in **Visual Studio 2022**, **Rider** or **VS Code** (with the C# Dev Kit extension) and press **Run**. The included `GameInventoryAPI` launch profile runs in Development mode, which is what loads `.env`. Nothing else to set.

### Why "Development" matters

The API only reads `.env` when it runs in **Development** mode (`ASPNETCORE_ENVIRONMENT=Development`). `dotnet run` and the IDEs get that from `Properties/launchSettings.json`. In production (Azure) the app runs in Production mode and deliberately ignores `.env`, taking its settings from the App Service configuration instead. If you start the API some other way (e.g. `dotnet GameInventory.dll`, or `dotnet run --no-launch-profile`), set the variable yourself first:

macOS:
```bash
export ASPNETCORE_ENVIRONMENT=Development
```

Windows (lasts until you close that PowerShell window):
```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
```

---

## 7. Connect the frontend and sign up

1. Set up the frontend by following its [README](https://github.com/Tsaleem123/game-inventory-frontend#readme). Its `.env` needs `VITE_ENDPOINT=http://localhost:5202/`.
2. On the app's login page, click **Don't have an account? Sign up**.
3. Find the confirmation link and open it **within 15 minutes**:
   - **No email set up:** look in the terminal running the API for a yellow `warn` block starting with `Email not sent`. It contains a link like `http://localhost:5202/api/Auth/confirm-email?token=…`. Copy it into your browser. (The terminal is busy with debug output, so search it for `Email not sent` if the link has scrolled away.) Any made-up email address works for sign-up in this mode.
   - **Email set up:** open the email and click the link.

   A browser tab opens showing `{"message":"Email confirmed and account created!"}`
4. Back in the app, log in.

Password-reset links (from **Forgot Password?**) work the same way: printed in the terminal when email isn't set up.

> Pending sign-ups are kept in the API's memory until the link is clicked. **If you restart the API before clicking the link, the link stops working**: just sign up again.

---

## 8. Troubleshooting

Read the error in the terminal running the API. The first line after `Application failed to start:` is usually the answer.

| Problem | Fix |
|---|---|
| `DefaultConnection string is missing from configuration` | `.env` wasn't loaded. Check, in order: (1) you ran `dotnet run` from inside `GameInventory/`; (2) the file is named exactly `.env` (not `.env.txt`) and sits in `GameInventory/`, not the repo root; (3) you didn't use `--no-launch-profile` or a custom IDE profile without `ASPNETCORE_ENVIRONMENT=Development` (see step 6). |
| `A network-related or instance-specific error occurred while establishing a connection to SQL Server` | SQL Server isn't running or the connection string is wrong. **macOS:** open Docker Desktop, run `docker ps`, and `docker start gameinventory-sql` if it isn't listed. **Windows:** `sqllocaldb start MSSQLLocalDB`. |
| `Login failed for user 'sa'` (macOS) | The password in `.env` doesn't match the one in your `docker run`. If you aren't sure what you used, remove the container (`docker rm -f gameinventory-sql`) and run step 3 again. |
| SQL Server container stops right after starting (macOS) | Run `docker logs gameinventory-sql`. A password complaint means it was too weak; otherwise on Apple Silicon, Rosetta is off (step 2). Fix it, then `docker rm -f gameinventory-sql` and run step 3 again. |
| `zsh: event not found` when running `docker run` (macOS) | Your password contains `!` inside double quotes. Use the command exactly as in step 3, with single quotes. |
| `port is already allocated` when running `docker run` | Something else already uses port 1433 (often another SQL Server container). Run `docker ps -a` to find and stop it. |
| `JWT Secret/Issuer/Audience is missing` | One of the `JwtSettings__` lines in `.env` is empty or misspelled. |
| `IDX10720` or `key size must be greater than 256 bits` when logging in | The JWT secret is shorter than 32 characters. Generate a new one (step 4). |
| `CORS_ORIGINS is missing or empty` | The `CORS_ORIGINS=` line was deleted from `.env`. Copy it back from `.env.example`. |
| Browser console shows a **CORS** error | The frontend isn't on an address listed in `CORS_ORIGINS`. Run the frontend on `http://localhost:5173`, or add its exact address (no trailing slash) to `CORS_ORIGINS` and restart the API. |
| Sign-up fails with an error, or the terminal shows an `Smtp`/`Authentication` exception | Email settings are wrong. Use a Gmail **App Password** (not your normal password), with no spaces. |
| Sign-up succeeds but no email arrives | If you left the email settings empty, that's expected: the link is in the API's terminal (search for `Email not sent`). Otherwise check your spam folder, and make sure `EmailSettings__SenderEmail` is the same account the App Password belongs to. |
| `Invalid or expired confirmation link` | More than 15 minutes passed, or the API restarted since you signed up. Sign up again. |
| Game search returns 500 / IGDB errors | `IGDB_Client` or `IGDB_Secret` is wrong. Generate a new secret in the Twitch console. |
| `Failed to determine the https port for redirect` warning | Harmless when running locally over HTTP. Ignore it. |
| `address already in use` for port 5202 | Another copy of the API is still running. Close it, or change `ASPNETCORE_URLS` in `.env` and update the frontend's `VITE_ENDPOINT` to match. |
| `'dotnet' is not recognized` (Windows) | Close and reopen PowerShell after installing the SDK. |
| `sqllocaldb` is not recognized (Windows) | LocalDB isn't installed. See step 2. |

---

## 9. Reference

### Configuration

Every setting can come from `.env` (locally) or from environment variables / App Service settings (production), using the same names.

| Setting | Required | Default | Purpose |
|---|---|---|---|
| `ConnectionStrings__DefaultConnection` | Yes | | SQL Server connection string |
| `JwtSettings__Secret` | Yes | | Signs login tokens (32+ characters) |
| `JwtSettings__Issuer` / `JwtSettings__Audience` | Yes | `GameInventoryAPI` / `GameInventoryClient` in `.env.example` | Token issuer and audience |
| `EmailSettings__SenderEmail` / `__Password` / `__SmtpServer` | In production | | SMTP account used for emails. In Development, leaving `SenderEmail` or `Password` empty prints emails to the terminal instead |
| `EmailSettings__SmtpPort` | No | `587` | SMTP port |
| `IGDB_Client` / `IGDB_Secret` | For search | | Twitch app credentials |
| `CORS_ORIGINS` | Yes | | Comma-separated frontend addresses allowed to call the API |
| `ASPNETCORE_URLS` | No | `http://localhost:5202` in `.env.example` | Address the API listens on |
| `FrontendBaseUrl` | No | `http://localhost:5173` | Where password-reset links send people |
| `PasswordResetTokenMinutes` | No | `30` | How long a password-reset link stays valid |

### Tech stack

| Tool | Purpose |
|---|---|
| ASP.NET Core 10 | Web API |
| Entity Framework Core 10 + SQL Server | Database access and migrations |
| ASP.NET Core Identity | User accounts and passwords |
| JWT Bearer authentication | Login tokens |
| MailKit | Sending email |
| DotNetEnv | Loading `.env` in Development |
| Swashbuckle (Swagger) | API docs at `/swagger` (Development only) |
| IGDB API (via Twitch) | Game data |

### Project structure

```
game-inventory-backend/
├── GameInventory.sln
├── .github/workflows/          # build and deploy to Azure on push to main
└── GameInventory/
    ├── Controllers/
    │   ├── AuthController.cs     # register, confirm-email, login, forgot/reset password
    │   ├── ExploreController.cs  # Explore page: popular games, categories, category rows
    │   ├── GamesController.cs    # the logged-in user's saved games, ratings, status
    │   └── SearchController.cs   # IGDB game search (by name and/or genre)
    ├── DTOs/                     # request bodies
    ├── Migrations/               # EF Core migrations (applied automatically on startup)
    ├── Models/                   # database entities
    ├── Services/
    │   ├── EmailService.cs       # SMTP email via MailKit
    │   ├── TokenService.cs       # JWT generation
    │   ├── IgdbRateLimiter.cs    # keeps IGDB calls under its rate limit
    │   └── IgdbRateLimitingHandler.cs
    ├── Properties/launchSettings.json  # local run profile (Development)
    ├── AppDbContext.cs
    ├── ApplicationUser.cs        # extended Identity user
    ├── Program.cs                # startup: config, auth, CORS, Swagger
    ├── appsettings.json          # non-secret defaults (secrets come from .env)
    ├── .env.example              # template for your .env
    └── GameInventory.csproj
```

### API endpoints

Try them all at `/swagger` while running locally.

**Auth: `/api/auth`**

| Method | Endpoint | Description |
|---|---|---|
| POST | `/register` | Start registration (sends a confirmation email) |
| GET | `/confirm-email?token=` | Finish registration (the emailed link) |
| POST | `/login` | Returns a JWT |
| POST | `/forgot-password` | Sends a password-reset email |
| GET | `/reset-password?token=&email=` | Redirects to the frontend's reset page |
| POST | `/reset-password` | Sets the new password |

**Games: `/api/games`** (all need an `Authorization: Bearer <token>` header)

| Method | Endpoint | Description |
|---|---|---|
| POST | `/list` | Add a game to your library |
| GET | `/list` | Get all games in your library |
| DELETE | `/list/{gameId}` | Remove a game from your library |
| PUT | `/usergames/{id}/rating` | Update your rating for a game |
| PUT | `/usergames/{id}/status` | Update your play status for a game |

**Search: `/api/search`** (no login needed)

| Method | Endpoint | Description |
|---|---|---|
| GET | `?query=zelda&genre=Action&page=1&pageSize=10` | Search IGDB by name, genre, or both (at least one is required) |
| GET | `/by-id/{id}` | Get a single game by IGDB ID |

**Explore: `/api/explore`** (no login needed)

| Method | Endpoint | Description |
|---|---|---|
| GET | `/popular?limit=10` | Games trending today |
| GET | `/categories?page=1&pageSize=5` | Paged list of genres and themes |
| GET | `/category?type=genre&id=12&limit=20` | Most popular games in one genre or theme |

### Changing the database schema

Migrations are applied automatically when the API starts. To create a new one after changing a model, run these from `GameInventory/`:

```bash
dotnet tool restore
```
```bash
dotnet ef migrations add YourMigrationName
```

The first installs the `dotnet-ef` version pinned in `.config/dotnet-tools.json`. The next `dotnet run` applies the migration.

### Deploying

Pushing to `main` builds and deploys to Azure App Service (`.github/workflows/main_gameinventoryapp.yml`). In production:

1. App Service runs in **Production** mode by default, so `.env` is ignored.
2. Every setting from the [Configuration](#configuration) table is provided as an **App Service application setting** with the same name, including the `__` double underscores. Never commit secrets.
3. `CORS_ORIGINS` lists the deployed frontend's address(es), and `FrontendBaseUrl` is the deployed frontend's URL.
4. Database migrations run automatically on startup.
