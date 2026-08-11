using Fundo.Application;
using Fundo.Domain;
using Fundo.Infrastructure;
using Microsoft.EntityFrameworkCore;

// Composition root: wires the store-backed unit of work, the rule engine
// registry, and the loan application service.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<FundoDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("FundoDb")));

builder.Services.AddScoped<ISsnBlacklist, SsnBlacklist>();
builder.Services.AddScoped<IOutboxWriter, OutboxWriter>();
builder.Services.AddScoped<ILoanApplicationStore, LoanApplicationStore>();
builder.Services.AddScoped<BlacklistSeeder>();

// Outbox dispatch (design D3, REQ-OBX-02/03): the poller reads unprocessed
// rows and delivers them to the external mock over HTTP; ProcessedAt is set
// only on 2xx. Tests disable the hosted loop via "OutboxPoller:Enabled".
var mockBaseUrl = builder.Configuration["ExternalMock:BaseUrl"] ?? "http://localhost:5198";
builder.Services.AddHttpClient<IDispatchOutbox, ExternalServiceClient>(client =>
    client.BaseAddress = new Uri(mockBaseUrl));
builder.Services.Configure<OutboxPollerOptions>(builder.Configuration.GetSection("OutboxPoller"));
builder.Services.AddHostedService<OutboxPollerService>();

// Rule registry: adding a rule is a new class + one registration (REQ-ENG-01).
builder.Services.AddScoped<ILoanRule, DenyIfNewYorkRule>();
builder.Services.AddScoped<ILoanRule, DenyIfBlacklistedSsnRule>();
builder.Services.AddScoped<RuleEngine>();
builder.Services.AddScoped<LoanApplicationService>();

builder.Services.AddControllers();

var app = builder.Build();

// Schema + idempotent blacklist seed (REQ-ENG-04). EnsureCreated: no EF
// migrations by design (documented in README).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FundoDbContext>();
    db.Database.EnsureCreated();
    scope.ServiceProvider.GetRequiredService<BlacklistSeeder>().Seed();
}

app.MapControllers();

app.Run();

public partial class Program;
