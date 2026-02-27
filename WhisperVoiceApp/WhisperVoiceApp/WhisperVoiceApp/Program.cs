var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// ? Add this line (or make sure it's present)
builder.Services.AddHttpClient();   // This registers IHttpClientFactory

// HTTPS configuration with your IP + certificate files
builder.WebHost.UseKestrel(options =>
{
    options.ListenAnyIP(5001, listenOptions =>
    {
        // Use the .pfx file + password (or empty if no password)
        listenOptions.UseHttps(@"E:\Net\WhisperVoiceApp\certs\myapp.pfx", "temp123");
    });

    // Optional: HTTP fallback
    options.ListenAnyIP(5000);
});

// ... other services ...

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
