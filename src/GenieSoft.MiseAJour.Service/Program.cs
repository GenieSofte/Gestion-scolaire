using GenieSoft.MiseAJour.Service;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(o => o.ServiceName = "GenieSoftMiseAJour");
if (OperatingSystem.IsWindows())
    builder.Services.AddHostedService<ServiceMiseAJour>();
builder.Build().Run();
