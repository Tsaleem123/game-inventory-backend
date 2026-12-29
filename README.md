# Game Inventory Backend

The API behind [Game Inventory](https://github.com/Tsaleem123/game-inventory-frontend), an app for finding video games and tracking the ones you play. It handles accounts, game search and each user's saved games.

Built with ASP.NET Core (.NET 10) and SQL Server. Game data comes from [IGDB](https://www.igdb.com/).

**Jump to:** [Windows setup](#windows-setup) | [Mac setup](#mac-setup) | [Creating an account](#creating-an-account)

Set up this backend first, then the [frontend](https://github.com/Tsaleem123/game-inventory-frontend#readme).

## Windows setup

Type the commands into **Command Prompt**.

### 1. Install the tools

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Git](https://git-scm.com/download/win)
- [SQL Server Express](https://www.microsoft.com/en-us/sql-server/sql-server-downloads): in the installer, choose **Download Media**, then **LocalDB**, and run the file it downloads

Open a new Command Prompt window when you're done.

### 2. Start the database

```bat
sqllocaldb start MSSQLLocalDB
```

### 3. Get your free IGDB keys

IGDB uses Twitch accounts for access.

1. Turn on two-factor authentication in your Twitch security settings. Twitch requires it.
2. Go to [dev.twitch.tv/console](https://dev.twitch.tv/console) and click **Register Your Application**.
3. Enter any unique name, `http://localhost` as the redirect URL, **Application Integration** as the category and **Confidential** as the client type.
4. Open the new app and copy the **Client ID**. Click **New Secret** and copy that too, since it's only shown once.

### 4. Download the code and add your settings

```bat
git clone https://github.com/Tsaleem123/game-inventory-backend.git
cd game-inventory-backend
cd GameInventory
copy .env.example .env
notepad .env
```

The last line opens your settings file, `.env`. Fill in these three lines:

| Setting | Value |
|---|---|
| `JwtSettings__Secret` | Any random letters and numbers, at least 32 of them |
| `IGDB_Client` | Your Twitch Client ID |
| `IGDB_Secret` | Your Twitch secret |

The file also has two database lines that start with `ConnectionStrings__DefaultConnection`, and the Mac one is switched on. Add a `#` in front of the Mac line and remove the `#` from the Windows line, so they look like this:

```
# macOS (Docker):
# ConnectionStrings__DefaultConnection='Server=localhost,1433;Database=GameInventory;User Id=sa;Password=GameInv_Dev123;TrustServerCertificate=True'
# Windows (LocalDB):
ConnectionStrings__DefaultConnection='Server=(localdb)\MSSQLLocalDB;Database=GameInventory;Trusted_Connection=True;TrustServerCertificate=True'
```

Then save the file.

### 5. Start the API

```
dotnet run
```

It's ready when you see `Now listening on: http://localhost:5202`. The database tables are created for you. Press **Ctrl + C** to stop it.

If it stops with an error, check that the database is running and your `.env` values are filled in.

Keep this window open and [set up the frontend](https://github.com/Tsaleem123/game-inventory-frontend#readme) next.

**Next time:** run `sqllocaldb start MSSQLLocalDB`, then `dotnet run` in the `GameInventory` folder.

## Mac setup

Type the commands into **Terminal**.

### 1. Install the tools

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0): choose Arm64 for Apple Silicon (M-series) or x64 for Intel
- [Docker Desktop](https://www.docker.com/products/docker-desktop/): on Apple Silicon, also turn on **Use Rosetta** under **Settings > General**
- Git: run `git --version`, and accept if your Mac offers to install it

Open a new Terminal window when you're done.

### 2. Start the database

With Docker Desktop open, run:

```bash
docker run -d --name gameinventory-sql -e 'ACCEPT_EULA=Y' -e 'MSSQL_SA_PASSWORD=GameInv_Dev123' -p 1433:1433 mcr.microsoft.com/mssql/server:2022-latest
```

The first run downloads about 1.5 GB. Give the database about 20 seconds to start afterwards.

### 3. Get your free IGDB keys

IGDB uses Twitch accounts for access.

1. Turn on two-factor authentication in your Twitch security settings. Twitch requires it.
2. Go to [dev.twitch.tv/console](https://dev.twitch.tv/console) and click **Register Your Application**.
3. Enter any unique name, `http://localhost` as the redirect URL, **Application Integration** as the category and **Confidential** as the client type.
4. Open the new app and copy the **Client ID**. Click **New Secret** and copy that too, since it's only shown once.

### 4. Download the code and add your settings

```bash
git clone https://github.com/Tsaleem123/game-inventory-backend.git
cd game-inventory-backend
cd GameInventory
cp .env.example .env
open -e .env
```

The last line opens your settings file, `.env`. Fill in these three lines:

| Setting | Value |
|---|---|
| `JwtSettings__Secret` | Any random letters and numbers, at least 32 of them |
| `IGDB_Client` | Your Twitch Client ID |
| `IGDB_Secret` | Your Twitch secret |

Then save the file.

### 5. Start the API

```
dotnet run
```

It's ready when you see `Now listening on: http://localhost:5202`. The database tables are created for you. Press **Ctrl + C** to stop it.

If it stops with an error, check that the database is running and your `.env` values are filled in.

Keep this window open and [set up the frontend](https://github.com/Tsaleem123/game-inventory-frontend#readme) next.

**Next time:** open Docker Desktop, run `docker start gameinventory-sql`, then `dotnet run` in the `GameInventory` folder.

## Creating an account

After you sign up in the app, the confirmation link is **printed in the window running the API**. Look for `Email not sent`, then open the link in your browser within 15 minutes, before restarting the API. Password reset links appear there too.

To send real emails from Gmail instead, create an [App Password](https://myaccount.google.com/apppasswords) (your account needs 2-Step Verification). Put your address in `EmailSettings__SenderEmail` and the App Password in `EmailSettings__Password`, then restart the API.

## API endpoints

With the API running, open [localhost:5202/swagger](http://localhost:5202/swagger) to see and try every endpoint.
