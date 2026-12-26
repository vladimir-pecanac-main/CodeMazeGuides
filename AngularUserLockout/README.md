Source code for [User Lockout Functionality with Angular and ASP.NET Core Identity](https://code-maze.com/user-lockout-functionality-with-angular-and-asp-net-core-identity/).

## Run it

In the `CompanyEmployees` folder:

```bash
dotnet user-secrets set "JwtSettings:securityKey" "<at least 32 characters>"
dotnet user-secrets set "EmailConfiguration:Password" "<your app password>"
dotnet ef database update
dotnet run
```

The sender's address and the mail server are in the `EmailConfiguration` section of `appsettings.json`.

In the `AngularClient` folder:

```bash
npm install
npx ng serve
```

The API listens on `https://localhost:5001`, the client on `http://localhost:4200`. The connection string points to SQL Server LocalDB.
