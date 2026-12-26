# EF Core: configuration of nonrelational properties

The source code for [this article](https://code-maze.com/configuring-nonrelational-properties/), the second part of the Entity Framework Core series.

- `EFCoreApp`: the Web API from the first part. The `Student` class now has data annotations, and `ApplicationContext` configures the same class with the Fluent API.
- `EFCoreApp.Tests`: the tests for the columns, the keys, the indexes and the default value. They use SQLite in memory or read the model only, so they need no database server.

The connection string in `appsettings.json` uses SQL Server LocalDB. This part creates no database: the migrations start in the third part.
