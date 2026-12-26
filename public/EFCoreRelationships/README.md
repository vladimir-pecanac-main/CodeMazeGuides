# EF Core: relationships

The source code for [this article](https://code-maze.com/efcore-relationships/), the fourth part of the Entity Framework Core series.

- `Entities`: the entity classes, the `ApplicationContext` class and the configuration classes. A student has details (one-to-one), evaluations (one-to-many) and subjects (many-to-many).
- `EFCoreApp`: the Web API with the migrations. `CreateStudentTable` is the start of this folder; the other migrations are the steps of the article.
- `EFCoreApp.Tests`: the tests. They use SQLite in memory or read the model only, so they need no database server.

The connection string in `appsettings.json` uses SQL Server LocalDB. To create the database, run `dotnet ef database update` in the `EFCoreApp` folder.
