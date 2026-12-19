using Microsoft.EntityFrameworkCore;
using RoomBooking.Api.Data;
using RoomBooking.Api.Http;
using RoomBooking.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers(options => options.ModelBinderProviders.Insert(0, new TimestampModelBinderProvider()))
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new TimestampJsonConverter()));

builder.Services.AddProblemDetails();

builder.Services.AddDbContext<BookingDbContext>((services, options) =>
    options.UseSqlite(services.GetRequiredService<IConfiguration>().GetConnectionString("Default")));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<RoomService>();
builder.Services.AddScoped<ReservationService>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapControllers();

// Creates the schema and the sample rooms on first run. See README: production would use migrations.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<BookingDbContext>().Database.EnsureCreated();
}

app.Run();
