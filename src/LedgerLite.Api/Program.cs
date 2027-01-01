using LedgerLite.Core;

var builder = WebApplication.CreateBuilder(args);

var connection = builder.Configuration.GetConnectionString("Ledger")!;
builder.Services.AddSingleton(new PostgresWallet(connection));
builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

app.MapOpenApi();
app.UseSwaggerUI(o => o.SwaggerEndpoint("/openapi/v1.json", "LedgerLite"));
app.MapControllers();


app.MapGet("/", () => Results.Redirect("/swagger/index.html"));
app.Run();