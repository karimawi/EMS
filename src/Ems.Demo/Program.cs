using System.Globalization;
using Ems.Application;
using Ems.Application.Abstractions;
using Ems.Demo.Components;
using Ems.Demo.Data;
using Ems.Demo.Services;
using Ems.Infrastructure;
using Ems.Web.Components;
using Ems.Web.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.EntityFrameworkCore;

// The browser demo: the app's own pages and services, running in WebAssembly against SQLite in the browser. Only the
// handful of things a browser can't do (SQL Server, fetching other websites, SkiaSharp, an SSIS folder) are swapped
// for the stand-ins in Data/ and Services/.
var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<Routes>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// The app is written in English with American dates, whatever language the visitor's browser prefers, as the server
// app does with UseRequestLocalization("en-US").
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-US");

builder.Services.AddApplication();
builder.Services.AddSingleton<DemoWrites>();
builder.Services.AddInfrastructureCore((services, database) => database
    .UseSqlite(DemoDatabase.ConnectionString, sqlite => sqlite.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery))
    .AddInterceptors(TextCollation.Instance, services.GetRequiredService<DemoWrites>()));
builder.Services.AddSingleton<ISsisInbox, DemoSsisInbox>();
builder.Services.AddSingleton<IWebsiteIconFinder, DemoIconFinder>();
builder.Services.AddSingleton<IIconImageProcessor, DemoIconProcessor>();
builder.Services.AddEmsUi(builder.Configuration);
builder.Services.AddSingleton(new HostInfo { IsBrowserDemo = true, Banner = typeof(DemoBanner) });
builder.Services.AddSingleton<IIconUrls, DemoIconUrls>();
builder.Services.AddSingleton<DemoDatabase>();
builder.Services.AddSingleton<DemoIconWorker>();

var host = builder.Build();
await host.Services.GetRequiredService<DemoDatabase>().OpenAsync();
_ = host.Services.GetRequiredService<DemoIconWorker>().RunAsync();
await host.RunAsync();
