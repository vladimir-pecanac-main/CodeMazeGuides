# EF Core: queries

The source code for [this article](https://code-maze.com/queries-in-entity-framework-core/), the fifth part of the Entity Framework Core series.

- `Entities`: the entity classes, the `ApplicationContext` class and the configuration classes with the rows that the queries read.
- `EFCoreApp`: the Web API. Every query of the article has its own action in `ValuesController`.
- `EFCoreApp.Tests`: the tests. They use SQLite in memory, so they need no database server.
- `MyCustomProcedure.sql`: the stored procedure that `GET /api/values/procedure` calls.

The connection string in `appsettings.json` uses SQL Server LocalDB. To create the database with all the rows, run `dotnet ef database update` in the `EFCoreApp` folder. For the stored procedure, run `MyCustomProcedure.sql` in the `CodeMaze` database.
