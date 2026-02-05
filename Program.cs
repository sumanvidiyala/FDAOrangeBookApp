using FDAOrangeBookApp.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

// Register HTTP client only for FDA API service
builder.Services.AddHttpClient<FDAAPIService>();

// Add memory cache
builder.Services.AddMemoryCache();

// Register only the FDA API service
builder.Services.AddScoped<FDAAPIService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapRazorPages();

app.Run();
