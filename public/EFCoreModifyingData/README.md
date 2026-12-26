# EF Core: modifying data

The source code for [this article](https://code-maze.com/efcore-modifying-data/), the sixth part of the Entity Framework Core series.

- `Entities`: the entity classes, the `ApplicationContext` class and the configuration classes. `Student` has the `Deleted` property and a query filter for the soft delete.
- `EFCoreApp`: the Web API. `ValuesController` holds the queries of the fifth part and the actions that insert, update and delete students.
- `EFCoreApp.Tests`: the tests. They use SQLite in memory, so they need no database server.
- `MyCustomProcedure.sql`: the stored procedure that `GET /api/values/procedure` calls.

The connection string in `appsettings.json` uses SQL Server LocalDB. To create the database with all the rows, run `dotnet ef database update` in the `EFCoreApp` folder. For the stored procedure, run `MyCustomProcedure.sql` in the `CodeMaze` database.
