using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

// Adiciona suporte ao Swagger para testar a API facilmente
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Ativa o serviço de Logging nativo do .NET
builder.Services.AddHttpLogging(logging =>
{
    logging.LoggingFields = Microsoft.AspNetCore.HttpLogging.HttpLoggingFields.All;
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseHttpLogging(); // [CRITÉRIO: MIDDLEWARE NATIVO]

// --------------------------------------------------------------------------------
// [CRITÉRIO: MIDDLEWARES CUSTOMIZADOS]
// --------------------------------------------------------------------------------
app.Use(async (context, next) =>
{
    Console.WriteLine($"[Custom Log] Requisição recebida para: {context.Request.Path}");
    await next();
    Console.WriteLine($"[Custom Log] Resposta enviada com Status: {context.Response.StatusCode}");
});

app.Use(async (context, next) =>
{
    var stopwatch = System.Diagnostics.Stopwatch.StartNew();
    await next();
    stopwatch.Stop();
    Console.WriteLine($"[Custom Duration] A requisição para {context.Request.Path} levou {stopwatch.ElapsedMilliseconds}ms");
});

// Banco de dados em memória simulado
var users = new List<User>
{
    new User { Id = 1, Name = "Alice Johnson", Email = "alice@techhive.com", Department = "HR" },
    new User { Id = 2, Name = "Bob Smith", Email = "bob@techhive.com", Department = "IT" }
};

// --------------------------------------------------------------------------------
// [CRITÉRIO: ENDPOINTS CRUD]
// --------------------------------------------------------------------------------

// GET: Todos os usuários
app.MapGet("/users", () => Results.Ok(users));

// GET: Usuário por ID
app.MapGet("/users/{id:int}", (int id) =>
{
    var user = users.FirstOrDefault(u => u.Id == id);
    return user is not null ? Results.Ok(user) : Results.NotFound($"User with ID {id} not found.");
});

// POST: Criar usuário com [CRITÉRIO: VALIDAÇÃO DE DADOS]
app.MapPost("/users", ([FromBody] User newUser) =>
{
    var validationContext = new ValidationContext(newUser);
    var validationResults = new List<ValidationResult>();
    
    if (!Validator.TryValidateObject(newUser, validationContext, validationResults, true))
    {
        return Results.BadRequest(validationResults.Select(r => r.ErrorMessage));
    }

    newUser.Id = users.Count > 0 ? users.Max(u => u.Id) + 1 : 1;
    users.Add(newUser);
    return Results.Created($"/users/{newUser.Id}", newUser);
});

// PUT: Atualizar usuário com [CRITÉRIO: VALIDAÇÃO DE DADOS]
app.MapPut("/users/{id:int}", (int id, [FromBody] User updatedUser) =>
{
    var user = users.FirstOrDefault(u => u.Id == id);
    if (user is null) return Results.NotFound($"User with ID {id} not found.");

    var validationContext = new ValidationContext(updatedUser);
    var validationResults = new List<ValidationResult>();
    
    if (!Validator.TryValidateObject(updatedUser, validationContext, validationResults, true))
    {
        return Results.BadRequest(validationResults.Select(r => r.ErrorMessage));
    }

    user.Name = updatedUser.Name;
    user.Email = updatedUser.Email;
    user.Department = updatedUser.Department;

    return Results.Ok(user);
});

// DELETE: Remover usuário
app.MapDelete("/users/{id:int}", (int id) =>
{
    var user = users.FirstOrDefault(u => u.Id == id);
    if (user is null) return Results.NotFound($"User with ID {id} not found.");

    users.Remove(user);
    return Results.NoContent();
});

app.Run();

// --------------------------------------------------------------------------------
// MODELO DE DADOS COM ANOTAÇÕES DE VALIDAÇÃO
// --------------------------------------------------------------------------------
public class User
{
    public int Id { get; set; }

    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "O nome deve ter no mínimo 2 caracteres.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    [EmailAddress(ErrorMessage = "O formato do e-mail é inválido.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "O departamento é obrigatório.")]
    public string Department { get; set; } = string.Empty;
}