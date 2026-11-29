using Aimock;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateSlimBuilder(args);

builder.Services.AddAimock();

var app = builder.Build();
app.MapAimock();

var options = app.Services.GetRequiredService<IOptions<AimockOptions>>().Value;
app.Logger.LogInformation("aimock running in {Mode} mode; recordings in {Path}",
    options.Mode, Path.GetFullPath(options.RecordingsPath));

app.Run();

/// <summary>Exposed for WebApplicationFactory in tests.</summary>
public partial class Program { }
