# EF Core: entity class, context class and registration

The source code for [this article](https://code-maze.com/entity-framework-core-getting-started/), the first part of the Entity Framework Core series.

- `EFCoreApp`: an ASP.NET Core Web API with the `Student` entity, the `ApplicationContext` class and its registration. `GET /api/values` reads the EF Core model and returns the table name, the schema, the primary key and the columns.
- `EFCoreApp.Tests`: the tests. They read the model only, so they need no database.

The connection string in `appsettings.json` uses SQL Server LocalDB. This part creates no database: the migrations start in the third part.
