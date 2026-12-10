# Email setup

## Registration verification

When a visitor registers, Give-AID now:

1. Stores the entered details temporarily in the visitor's session — **no account is created yet**.
2. Emails a **6-digit verification code to the address typed in the registration form**. The code
   expires after 10 minutes and only a salted hash of it is stored.
3. Creates the account only after the correct code is entered on the verification page.
4. Emails a **"Registration successful"** message to the same address with links to sign in.

Codes can be resent once every 60 seconds (maximum 3 resends), and up to 5 incorrect attempts are
allowed before registration must be restarted. Working SMTP is required in every environment: the
code is never shown on the website, and registration stops with a clear error if the email cannot
be delivered.

## Contact form

When a visitor submits the **Contact us** form, Give-AID now:

1. Saves the message in the `ContactMessages` table (so it is never lost).
2. Sends an HTML email to the **admin inbox** with the visitor's name, email,
   topic, subject, message and received time. **Reply-To** is the visitor, so
   the admin can answer with one click.
3. Sends a short acknowledgement email back to the visitor.

All SMTP credentials are read from configuration at runtime. No passwords are
stored in `appsettings.json`.

## 1. Get an SMTP account

For Gmail:

- Turn on **2-Step Verification** on the Google account.
- Go to **Google Account → Security → 2-Step Verification → App passwords**
  and create an app password for "Mail" (Windows computer). The 16-character
  password is used in place of the normal Gmail password.

### Gmail quick setup

From the project folder, run:

```powershell
powershell -NoProfile -File .\Configure-Smtp.ps1
```

The script prompts for the sending Gmail address and app password, validates
that the app password has 16 letters, and stores both in .NET user-secrets.
The password is hidden while typing and is never added to `appsettings.json`.

Any other SMTP provider works too; adjust `SmtpHost`, `SmtpPort` and `UseSsl`.

## 2. Store the secrets locally

Run these from the project folder (`GiveAid.csproj` already contains a
`UserSecretsId`):

```powershell
dotnet user-secrets set "EmailSettings:SenderEmail" "your-address@gmail.com"
dotnet user-secrets set "EmailSettings:Username"   "your-address@gmail.com"
dotnet user-secrets set "EmailSettings:Password"   "abcdefghijklmnop"
dotnet user-secrets set "EmailSettings:ContactInbox" "admin-inbox@example.com"
```

`ContactInbox` is where contact messages are delivered — use the email address
the admin actually reads. If it is left blank, `SenderEmail` is used.

Non-secret defaults live in `appsettings.json`:

| Key | Default | Meaning |
| --- | --- | --- |
| `SmtpHost` | `smtp.gmail.com` | SMTP server |
| `SmtpPort` | `587` | `587` = STARTTLS, `465` = implicit SSL |
| `UseSsl` | `true` | Use TLS; set `false` only for a local test server |
| `SenderName` | `Give-AID Contact Form` | Name shown on the email |

For deployed environments (Docker, App Service, etc.) use environment
variables with double underscores instead of secrets:

```
EmailSettings__SenderEmail=your-address@gmail.com
EmailSettings__Username=your-address@gmail.com
EmailSettings__Password=abcdefghijklmnop
EmailSettings__ContactInbox=admin-inbox@example.com
```

## 3. Run and verify

```powershell
dotnet run
```

- If the settings are incomplete, a warning is logged at startup and the
  contact form still saves messages; no email is attempted.
- Submit a message at `/Contact`. Check the admin inbox, then press
  **Reply** — the recipient should be the visitor who filled in the form.
- The visitor should receive the acknowledgement email as well.

MailKit is used for delivery (`MailKit` package in `GiveAid.csproj`). Gmail
requires an app password; a normal account password will be rejected.
