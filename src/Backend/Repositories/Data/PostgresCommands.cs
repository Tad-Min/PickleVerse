using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using Repositories.Context;

namespace Repositories.Data;

/// <summary>Runs parameterized PostgreSQL commands using the current EF Core connection and transaction.</summary>
public sealed class PostgresCommands(PickleVerseContext context)
{
    /// <summary>Create a named Npgsql parameter and convert a null value to database NULL.</summary>
    public static NpgsqlParameter P(string name, object? value) => new(name, value ?? DBNull.Value);
    /// <summary>Create a parameterized command on the context connection and attach its current transaction when present.</summary>
    NpgsqlCommand Command(string sql, NpgsqlParameter[] parameters)
    {
        var command = new NpgsqlCommand(sql, (NpgsqlConnection)context.Database.GetDbConnection(),
            (NpgsqlTransaction?)context.Database.CurrentTransaction?.GetDbTransaction());
        command.Parameters.AddRange(parameters);
        return command;
    }
    /// <summary>Open the context connection as needed, execute the SQL without a result set, and return the affected row count.</summary>
    public async Task<int> Run(string sql, params NpgsqlParameter[] parameters)
    {
        if (context.Database.GetDbConnection().State != System.Data.ConnectionState.Open)
            await context.Database.OpenConnectionAsync();
        await using var command = Command(sql, parameters);
        return await command.ExecuteNonQueryAsync();
    }
    /// <summary>Execute parameterized SQL and map each returned row into the requested result type.</summary>
    public async Task<List<T>> Query<T>(string sql, Func<DbDataReader, T> map, params NpgsqlParameter[] parameters)
    {
        if (context.Database.GetDbConnection().State != System.Data.ConnectionState.Open)
            await context.Database.OpenConnectionAsync();
        await using var command = Command(sql, parameters);
        await using var reader = await command.ExecuteReaderAsync();
        var values = new List<T>();
        while (await reader.ReadAsync()) values.Add(map(reader));
        return values;
    }
    /// <summary>Execute the query and return its single mapped result or the default value when it has no rows.</summary>
    public async Task<T?> One<T>(string sql, Func<DbDataReader, T> map, params NpgsqlParameter[] parameters) =>
        (await Query(sql, map, parameters)).SingleOrDefault();
}
