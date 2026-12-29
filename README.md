# Game Inventory Backend

The API behind [Game Inventory](https://github.com/Tsaleem123/game-inventory-frontend), an app for finding video games and tracking the ones you play. It handles accounts, game search and each user's saved games.

Built with ASP.NET Core (.NET 10) and SQL Server. Game data comes from [IGDB](https://www.igdb.com/).

## Run it on your computer

Set up this backend first, then the [frontend](https://github.com/Tsaleem123/game-inventory-frontend#readme).

Type the commands into **Command Prompt** on Windows or **Terminal** on Mac.

### 1. Install the tools

**Windows**
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Git](https://git-scm.com/download/win)
- [SQL Server Express](https://www.microsoft.com/en-us/sql-server/sql-server-downloads): in the installer, choose **Download Media**, then **LocalDB**, and run the file it downloads

**Mac**
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0): choose Arm64 for Apple Silicon (M-series) or x64 for Intel
- [Docker Desktop](https://www.docker.com/products/docker-desktop/): on Apple Silicon, also turn on **Use Rosetta** in Settings → General
- Git: run `git --version`, and accept if your Mac offers to install it

Open a new Command Prompt or Terminal window when you're done.

### 2. Start the database

**Windows**
```bat
sqllocaldb start MSSQLLocalDB
```

**Mac** (with Docker Desktop open)
```bash
docker run -d --name gameinventory-sql -e 'ACCEPT_EULA=Y' -e 'MSSQL_SA_PASSWORD=GameInv_Dev123' -p 1433:1433 mcr.microsoft.com/mssql/server:2022-latest
```

The first run on Mac downloads about 1.5 GB. Give the database about 20 seconds to start afterwards.

### 3. Get your free IGDB keys

IGDB uses Twitch accounts for access.

1. Turn on two-factor authentication in your Twitch security settings. Twitch requires it.
2. Go to [dev.twitch.tv/console](https://dev.twitch.tv/console) and click **Register Your Application**.
3. Enter any unique name, `http://localhost` as the redirect URL, **Application Integration** as the category and **Confidential** as the client type.
4. Open the new app and copy the **Client ID**. Click **New Secret** and copy that too, since it's only shown once.

### 4. Download the code and add your settings

```
git clone https://github.com/Tsaleem123/game-inventory-backend.git
cd game-inventory-backend
cd GameInventory
```

Create your settings file, called `.env`, and open it:

**Windows**
```bat
copy .env.example .env
notepad .env
```

**Mac**
```bash
cp .env.example .env
open -e .env
```

Fill in these three lines and save:

| Setting | Value |
|---|---|
| `JwtSettings__Secret` | Any random letters and numbers, at least 32 of them |
| `IGDB_Client` | Your Twitch Client ID |
| `IGDB_Secret` | Your Twitch secret |

**Windows only:** the file has two `ConnectionStrings__DefaultConnection` lines. Add a `#` to the start of the macOS one and remove the `#` from the Windows one.

### 5. Start the API

```
dotnet run
```

It's ready when you see `Now listening on: http://localhost:5202`. The database tables are created for you.

Open [localhost:5202/swagger](http://localhost:5202/swagger) to see and try every endpoint.

Keep this window open and [set up the frontend](https://github.com/Tsaleem123/game-inventory-frontend#readme) next.

## Creating an account

After you sign up in the app, the confirmation link is **printed in the window running the API**. Look for `Email not sent`, then open the link in your browser within 15 minutes, before restarting the API. Password reset links appear there too.

To send real emails from Gmail instead, create an [App Password](https://myaccount.google.com/apppasswords) (your account needs 2-Step Verification). Put your address in `EmailSettings__SenderEmail` and the App Password in `EmailSettings__Password`, then restart the API.

## Starting it again later

1. Start the database: `sqllocaldb start MSSQLLocalDB` on Windows, or open Docker Desktop and run `docker start gameinventory-sql` on Mac.
2. Run `dotnet run` in the `GameInventory` folder.

Press **Ctrl + C** to stop the API.
