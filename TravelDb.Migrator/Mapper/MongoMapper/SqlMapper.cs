using MongoDB.Bson;
using TravelDb.Migrator.Models;
using System.Globalization;

namespace TravelDb.Migrator.Mapper.MongoMapper;

/// <summary>Helper methods that read SQL rows and turn values into MongoDB values.</summary>
//Denne klasse indeholder metoder til at mappe SQL-data til MongoDB-dokumenter. den bruges af de andre mapper-klasser 
internal static class SqlMapping
{
    /// <summary>Gets the rows from one SQL table.</summary>
    /// <param name="snapshot">The copied SQL data.</param>
    /// <param name="table">The table name without the schema, for example Trip.</param>
    /// <returns>The rows in that table.</returns>
    // Henter alle rækker fra en bestemt SQL-tabel.
    public static List<Dictionary<string, object?>> Rows(SqlSnapshot snapshot, string table)
    {
        List<Dictionary<string, object?>> rows = snapshot.GetRows("dbo." + table);

        return rows;
    }

    /// <summary>Reads an id from a SQL row and returns it as text.</summary>
    /// <param name="row">The SQL row.</param>
    /// <param name="column">The column that holds the id. Defaults to Id.</param>
    /// <returns>The id as text.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the column is missing or empty.</exception>
    // Henter et ID fra en SQL-række og laver det om til en string.
    public static string Id(Dictionary<string, object?> row, string column = "Id")
    {
        bool columnIsMissingOrNull = row.TryGetValue(column, out var value) is false || value is null;
        if (columnIsMissingOrNull)
        {
            throw new InvalidOperationException($"Manglende SQL-værdi: {column}");
        }

        string id = Convert.ToString(value, CultureInfo.InvariantCulture)!;

        return id;
    }

    /// <summary>Finds one row in a table by its id.</summary>
    /// <param name="snapshot">The copied SQL data.</param>
    /// <param name="table">The table name without the schema.</param>
    /// <param name="id">The id to find.</param>
    /// <returns>The matching row.</returns>
    /// <exception cref="InvalidOperationException">Thrown when no row has that id.</exception>
    // Finder en bestemt række i en SQL-tabel ud fra dens ID.
    public static Dictionary<string, object?> Find(SqlSnapshot snapshot, string table, string id)
    {
        Dictionary<string, object?> row = Rows(snapshot, table).FirstOrDefault(r => Id(r) == id) ?? throw new InvalidOperationException($"Mangler {table} med Id={id}");

        return row;
    }

    /// <summary>Turns a SQL value into a value MongoDB can store.</summary>
    /// <param name="row">The SQL row.</param>
    /// <param name="column">The column to read.</param>
    /// <returns>The MongoDB value. SQL null becomes MongoDB null.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the column does not exist.</exception>
    // Konverterer en SQL-værdi til en værdi, som MongoDB kan gemme.
    public static BsonValue Value(Dictionary<string, object?> row, string column)
    {
        // Kontrollerer at kolonnen findes i SQL-rækken.
        bool columnExists = row.TryGetValue(column, out var value);
        if (columnExists is false)
        {
            throw new InvalidOperationException($"Kolonnen {column} findes ikke.");
        }

        bool valueIsNull = value is null || value is DBNull;
        if (valueIsNull)
        {
            return BsonNull.Value;
        }

        BsonValue bsonValue;
        switch (value)
        {
            case DateTime date:
                bsonValue = new BsonDateTime(DateTime.SpecifyKind(date, DateTimeKind.Utc));
                break;

            case DateTimeOffset date:
                bsonValue = new BsonDateTime(date.UtcDateTime);
                break;

            case decimal number:
                bsonValue = new BsonDecimal128(number);
                break;

            case Guid guid:
                bsonValue = new BsonString(guid.ToString());
                break;

            case byte[] bytes:
                bsonValue = new BsonBinaryData(bytes);
                break;

            default:
                bsonValue = BsonValue.Create(value);
                break;
        }

        return bsonValue;
    }

    /// <summary>Reads a column, or returns null when the column is missing.</summary>
    /// <param name="row">The SQL row.</param>
    /// <param name="column">The column to read.</param>
    /// <returns>The MongoDB value, or null when the column is missing.</returns>
    // Henter en valgfri kolonne eller returnerer null, hvis den mangler.
    public static BsonValue Optional(Dictionary<string, object?> row, string column)
    {
        bool columnExists = row.ContainsKey(column);
        BsonValue bsonValue = columnExists ? Value(row, column) : BsonNull.Value;

        return bsonValue;
    }

    /// <summary>Puts MongoDB documents into one array.</summary>
    /// <param name="documents">The documents to include.</param>
    /// <returns>The documents as a MongoDB array.</returns>
    // Omdanner en samling MongoDB-dokumenter til et BSON-array.
    public static BsonArray Array(IEnumerable<BsonDocument> documents)
    {
        BsonArray documentsArray = new BsonArray(documents);

        return documentsArray;
    }
}