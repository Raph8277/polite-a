using Microsoft.EntityFrameworkCore;
using MudBlazor.Services;
using Politeia.Web.Components;
using Politeia.Web.Services;
using Politeia.Web.Services.News;
using Politeia.Web.Services.Watch;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddMudServices();
builder.Services.AddDbContextFactory<PoliteiaDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Politeia") ?? "Data Source=politeia.db"));
builder.Services.AddScoped<ICandidateRepository, CandidateRepository>();
builder.Services.AddSingleton<IIssueCatalog>(sp =>
{
    using var json = File.OpenRead(Path.Combine(sp.GetRequiredService<IWebHostEnvironment>().ContentRootPath, "Data", "issues.json"));
    return new IssueCatalog(IssueCatalog.Load(json));
});

// Fil d'actualité : base dédiée (persistante) + mise à jour périodique en arrière-plan.
builder.Services.Configure<NewsOptions>(builder.Configuration.GetSection("News"));
builder.Services.AddDbContextFactory<NewsDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("News") ?? "Data Source=news.db"));
builder.Services.AddSingleton<INewsStore, NewsStore>();
builder.Services.AddSingleton<NewsStatus>();
builder.Services.AddSingleton<FeedValidatorCache>();
builder.Services.AddHttpClient<FeedReader>(c =>
{
    c.Timeout = TimeSpan.FromSeconds(20);
    c.DefaultRequestHeaders.UserAgent.ParseAdd("PoliteiaBot/1.0 (+news aggregator; respects ETag)");
});
builder.Services.AddScoped<NewsUpdater>();
builder.Services.AddHostedService<NewsBackgroundService>();

// Veille : détections (sondages, candidats, programmes) soumises à validation, et point du jour par IA.
builder.Services.Configure<WatchOptions>(builder.Configuration.GetSection("Watch"));
builder.Services.Configure<AnthropicOptions>(builder.Configuration.GetSection("Anthropic"));
builder.Services.PostConfigure<AnthropicOptions>(o =>
{
    if (string.IsNullOrWhiteSpace(o.ApiKey)) o.ApiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY") ?? "";
});
builder.Services.AddHttpClient("watch", c =>
{
    c.Timeout = TimeSpan.FromSeconds(30);
    c.DefaultRequestHeaders.UserAgent.ParseAdd("PoliteiaBot/1.0 (+news aggregator; respects ETag)");
});
builder.Services.AddHttpClient<ClaudeClient>(c => c.Timeout = TimeSpan.FromSeconds(120));
builder.Services.AddSingleton<IReviewStore, ReviewStore>();
builder.Services.AddSingleton<WatchStatus>();
builder.Services.AddScoped<ReferencePublisher>();
builder.Services.AddScoped<DailyBriefService>();
builder.Services.AddScoped<IWatchJob, RadarJob>();
builder.Services.AddScoped<IWatchJob, PollWatchJob>();
builder.Services.AddScoped<IWatchJob, CandidacyWatchJob>();
builder.Services.AddScoped<IWatchJob, CardCheckJob>();
builder.Services.AddScoped<ProposalIntake>();
builder.Services.AddScoped<IWatchJob, ProgramWatchJob>();
builder.Services.AddScoped<IWatchJob, IssueFillJob>();
builder.Services.AddScoped<IWatchJob, BriefJob>();
builder.Services.AddHostedService<WatchScheduler>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var newsFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<NewsDbContext>>();
    await using var newsDb = await newsFactory.CreateDbContextAsync();
    await newsDb.EnsureSchemaAsync();
}

await using (var scope = app.Services.CreateAsyncScope())
{
    var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<PoliteiaDbContext>>();
    await using var db = await factory.CreateDbContextAsync();
    // La base n'est qu'un cache reconstruit depuis Data/*.json : on la recrée pour suivre l'évolution du schéma.
    await db.Database.EnsureDeletedAsync();
    await using var json = File.OpenRead(Path.Combine(app.Environment.ContentRootPath, "Data", "candidates.json"));
    await using var pollsJson = File.OpenRead(Path.Combine(app.Environment.ContentRootPath, "Data", "polls.json"));
    await using var runoffsJson = File.OpenRead(Path.Combine(app.Environment.ContentRootPath, "Data", "runoffs.json"));
    await CandidateSeeder.SeedAsync(db, CandidateSeeder.Parse(json), CandidateSeeder.ParsePolls(pollsJson), CandidateSeeder.ParseRunoffs(runoffsJson));
    // Puis les candidats, sondages et propositions validés dans /veille (absents des JSON).
    await ReferencePublisher.ApplyAcceptedAsync(db, scope.ServiceProvider.GetRequiredService<IDbContextFactory<NewsDbContext>>());
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

