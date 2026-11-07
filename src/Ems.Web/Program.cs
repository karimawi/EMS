using Ems.Application;
using Ems.Infrastructure;
using Ems.Infrastructure.Persistence;
using Ems.Web;
using Ems.Web.Components;
using Ems.Web.Endpoints;
using Ems.Web.Services;
using MudBlazor;
using MudBlazor.Services;

// "demo clear" and the like run a command against the database and exit; see DemoCommand.
var demo = DemoCommand.IsDemoCommand(args);
var builder = WebApplication.CreateBuilder(demo ? [] : args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddMudServices(options =>
{
    options.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.BottomRight;
    options.SnackbarConfiguration.PreventDuplicates = true;
    options.SnackbarConfiguration.VisibleStateDuration = 4500;
});

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddWebUi(builder.Configuration);

var app = builder.Build();

if (demo)
{
    return await DemoCommand.RunAsync(app.Services, args);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();

    // Only outside Development: the dev profile is plain HTTP, and there'd be no HTTPS port to send people to.
    app.UseHttpsRedirection();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseRequestLocalization("en-US");
app.UseAntiforgery();

app.MapStaticAssets();
app.MapHealthChecks("/health");
app.MapCompanyIcons();
app.MapCalendarInvites();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

await app.Services.InitializeDatabaseAsync();
await app.RunAsync();
return 0;
