# Give-AID

A donation platform built with ASP.NET Core 10 MVC, SQL Server and Bootstrap. It includes a public
site (donations, programs, gallery, help centre) and a protected administration panel.

## Getting started

1. Install **SQL Server** and ensure the connection string in `appsettings.json` points to it.
2. Run the application:

   ```bash
   dotnet run
   ```

   The database, default admin account and demo content are created automatically on first run.

## Configuration

The database connection can be overridden without editing files:

```bash
set ConnectionStrings__DefaultConnection="Server=my-server;Database=GiveAidDb;User Id=sa;Password=...;TrustServerCertificate=True"
```

Email delivery is configured in the `EmailSettings` section of `appsettings.json`. Registration
sends a verification code to the address entered in the form and, once verified, a confirmation
email. See [EMAIL_SETUP.md](EMAIL_SETUP.md) for details. These values can also be overridden with
environment variables, for example `EmailSettings__SenderEmail`. Working SMTP is required: the code
is never displayed on the website.

## Demo accounts

| Role  | Email                    | Password    |
| ----- | ------------------------ | ----------- |
| Admin | `giveaid.admin@gmail.com`| `Admin@123` |
| User  | `ayesha.khan@example.com`| `Demo@1234` |

## Partner NGO registration

Visitors can apply from **Register NGO** in the public navigation. Applications are saved with a
`Pending` status and appear in the admin panel under **NGO requests**, where they can be approved
(or declined). Approving an application publishes the organisation on the public Partners page.
The review queue table is created automatically the first time the updated app starts.

## Project structure

- `Areas/User` — public site, member dashboard and NGO registration form
- `Areas/Admin` — administration panel and NGO request review queue
- `Data` — database context, seeders and schema compatibility helper
- `Models`, `ViewModels`, `Services` — domain, view and service layers
- `wwwroot/css` — public and admin design system

## Troubleshooting: the app stops right after it starts

This usually means the app could not bind to its port because another instance is still running,
not that the app shut itself down. Check the **Application** event log for:

```
Failed to bind to address http://127.0.0.1:5166: address already in use
```

To fix it:

1. In Visual Studio, press **Shift+F5** (Stop Debugging) to stop the current session.
2. Make sure no leftover process is holding the port:

   ```powershell
   Get-NetTCPConnection -LocalPort 5166 -State Listen -ErrorAction SilentlyContinue |
       ForEach-Object { Stop-Process -Id $_.OwningProcess -Force }
   ```

3. Start the app again with **F5** and do not launch a second copy while it is running.

Notes:

- Ports come from `Properties/launchSettings.json` (`http` = 5166, `https` = 7114 + 5166).
- Debugging through `dotnet watch` restarts the app whenever a file changes, including files
  written under `wwwroot` (for example uploaded images). Start with `dotnet run` if that is
  unwanted.
- Rebuilding while the app is running can fail to replace `bin\Debug\net10.0\GiveAid.exe`; stop
  the running app first. This is expected during development, not an automatic shutdown.
