using Microsoft.Data.Sqlite;

var builder = WebApplication.CreateBuilder(args);

var dbPath = Environment.GetEnvironmentVariable("DB_PATH") ?? "/app/data/people.db";
var connectionString = $"Data Source={dbPath}";

Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);

using (var connection = new SqliteConnection(connectionString))
{
    connection.Open();

    using var create = connection.CreateCommand();
    create.CommandText = """
        CREATE TABLE IF NOT EXISTS People (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            Nome TEXT NOT NULL,
            Sobrenome TEXT NOT NULL,
            DataNascimento TEXT NOT NULL,
            Email TEXT NOT NULL
        );
        """;
    create.ExecuteNonQuery();

    using var count = connection.CreateCommand();
    count.CommandText = "SELECT COUNT(*) FROM People;";
    var total = (long)count.ExecuteScalar()!;

    if (total == 0)
    {
        var seed = new (string Nome, string Sobrenome, string DataNascimento, string Email)[]
        {
            ("Maria", "Silva", "1990-05-12", "maria.silva@example.com"),
            ("João", "Santos", "1985-09-03", "joao.santos@example.com"),
            ("Ana", "Oliveira", "2001-01-27", "ana.oliveira@example.com"),
            ("Pedro", "Costa", "1978-11-19", "pedro.costa@example.com")
        };

        using var insert = connection.CreateCommand();
        insert.CommandText = "INSERT INTO People (Nome, Sobrenome, DataNascimento, Email) VALUES ($nome, $sobrenome, $dataNascimento, $email);";
        var pNome = insert.Parameters.Add("$nome", SqliteType.Text);
        var pSobrenome = insert.Parameters.Add("$sobrenome", SqliteType.Text);
        var pData = insert.Parameters.Add("$dataNascimento", SqliteType.Text);
        var pEmail = insert.Parameters.Add("$email", SqliteType.Text);

        foreach (var person in seed)
        {
            pNome.Value = person.Nome;
            pSobrenome.Value = person.Sobrenome;
            pData.Value = person.DataNascimento;
            pEmail.Value = person.Email;
            insert.ExecuteNonQuery();
        }
    }
}

var app = builder.Build();

app.MapGet("/pessoas", () =>
{
    var people = new List<Person>();

    using var connection = new SqliteConnection(connectionString);
    connection.Open();

    using var command = connection.CreateCommand();
    command.CommandText = "SELECT Id, Nome, Sobrenome, DataNascimento, Email FROM People ORDER BY Id;";

    using var reader = command.ExecuteReader();
    while (reader.Read())
    {
        people.Add(new Person(
            reader.GetInt64(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetString(4)));
    }

    return Results.Ok(people);
});

app.MapGet("/pessoas/{id:long}", (long id) =>
{
    using var connection = new SqliteConnection(connectionString);
    connection.Open();

    using var command = connection.CreateCommand();
    command.CommandText = "SELECT Id, Nome, Sobrenome, DataNascimento, Email FROM People WHERE Id = $id;";
    command.Parameters.AddWithValue("$id", id);

    using var reader = command.ExecuteReader();
    if (!reader.Read())
    {
        return Results.NotFound();
    }

    var person = new Person(
        reader.GetInt64(0),
        reader.GetString(1),
        reader.GetString(2),
        reader.GetString(3),
        reader.GetString(4));

    return Results.Ok(person);
});

app.MapPost("/pessoas", (PersonInput input) =>
{
    if (Validate(input) is { } error)
    {
        return Results.BadRequest(new { error });
    }

    using var connection = new SqliteConnection(connectionString);
    connection.Open();

    using var command = connection.CreateCommand();
    command.CommandText = """
        INSERT INTO People (Nome, Sobrenome, DataNascimento, Email)
        VALUES ($nome, $sobrenome, $dataNascimento, $email);
        SELECT last_insert_rowid();
        """;
    command.Parameters.AddWithValue("$nome", input.Nome);
    command.Parameters.AddWithValue("$sobrenome", input.Sobrenome);
    command.Parameters.AddWithValue("$dataNascimento", input.DataNascimento);
    command.Parameters.AddWithValue("$email", input.Email);
    var id = (long)command.ExecuteScalar()!;

    var person = new Person(id, input.Nome, input.Sobrenome, input.DataNascimento, input.Email);
    return Results.Created($"/pessoas/{id}", person);
});

app.MapPut("/pessoas/{id:long}", (long id, PersonInput input) =>
{
    if (Validate(input) is { } error)
    {
        return Results.BadRequest(new { error });
    }

    using var connection = new SqliteConnection(connectionString);
    connection.Open();

    using var command = connection.CreateCommand();
    command.CommandText = """
        UPDATE People
        SET Nome = $nome, Sobrenome = $sobrenome, DataNascimento = $dataNascimento, Email = $email
        WHERE Id = $id;
        """;
    command.Parameters.AddWithValue("$id", id);
    command.Parameters.AddWithValue("$nome", input.Nome);
    command.Parameters.AddWithValue("$sobrenome", input.Sobrenome);
    command.Parameters.AddWithValue("$dataNascimento", input.DataNascimento);
    command.Parameters.AddWithValue("$email", input.Email);
    var rows = command.ExecuteNonQuery();

    if (rows == 0)
    {
        return Results.NotFound();
    }

    var person = new Person(id, input.Nome, input.Sobrenome, input.DataNascimento, input.Email);
    return Results.Ok(person);
});

app.Run();

static string? Validate(PersonInput? input)
{
    if (input is null)
    {
        return "Dados inválidos.";
    }
    if (string.IsNullOrWhiteSpace(input.Nome))
    {
        return "Nome é obrigatório.";
    }
    if (string.IsNullOrWhiteSpace(input.Sobrenome))
    {
        return "Sobrenome é obrigatório.";
    }
    if (!DateOnly.TryParseExact(input.DataNascimento, "yyyy-MM-dd", out _))
    {
        return "DataNascimento deve estar no formato yyyy-MM-dd.";
    }
    if (string.IsNullOrWhiteSpace(input.Email) || !input.Email.Contains('@'))
    {
        return "Email inválido.";
    }
    return null;
}

public record Person(long Id, string Nome, string Sobrenome, string DataNascimento, string Email);
public record PersonInput(string Nome, string Sobrenome, string DataNascimento, string Email);
