using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// ดึง Connection String จากไฟล์ appsettings.json
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

// สั่งให้โปรเจกต์รู้จัก LibraryDbContext และกำหนดค่าให้เชื่อมต่อกับ SQL Server
builder.Services.AddDbContext<LibraryManagementSystem.Models.LibraryDbContext>(options => options.UseSqlServer(connectionString));
var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Books}/{action=Index}/{id?}");

app.Run();
