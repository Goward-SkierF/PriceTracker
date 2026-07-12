using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using PriceTracker.Data;
using PriceTracker.Endpoints;
using PriceTracker.Services.BackgroundServices;
using PriceTracker.Services.Email;
using PriceTracker.Services.Parsing;
using PriceTracker.Services.Parsing.Strategies;
using PriceTracker.Services.Queue;


var builder = WebApplication.CreateBuilder(args);


builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddSingleton<PriceQueue>();
builder.Services.AddHttpClient<IPriceParsingStrategy, PrinzipParsingStrategy>();
builder.Services.AddTransient<IPriceParsingStrategy, DefaultParsingStrategy>();
builder.Services.AddTransient<PriceParserContext>();
builder.Services.AddTransient<IEmailSender, MailKitEmailSender>();


builder.Services.AddHostedService<EmailNotificationWorker>();
builder.Services.AddHostedService<PriceParserWorker>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("v1/swagger.json", "PriceTracker API v1");
    });
}



app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

app.MapSubscriptionEndpoints();
app.MapApartmentEndpoints();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

await app.RunAsync();
