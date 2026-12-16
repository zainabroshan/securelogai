using Microsoft.EntityFrameworkCore;
using SecureLogAI.Data;

var builder = WebApplication.CreateBuilder(
    new WebApplicationOptions
    {
        Args = args,
        ContentRootPath = @"C:\Users\mujee\SecureLogAI"
    });

// Add services to the container.
builder.Services.AddControllersWithViews();

// Register PostgreSQL database connection
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Register HTTP Client (for calling Gemini API later)
builder.Services.AddHttpClient();
builder.Services.AddHttpClient<SecureLogAI.Services.GeminiAIService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();