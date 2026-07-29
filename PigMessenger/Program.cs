//using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using PigMessenger.Middleware;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;


var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddAuthorization();

//автоматическая валидация для каждого встреченного [Authorize]
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true, // указывает, будет ли валидироваться издатель при валидации токена
            ValidIssuer = AuthOptions.ISSUER,// строка, представляющая издателя
            ValidateAudience = true,// будет ли валидироваться потребитель токена
            ValidAudience = AuthOptions.AUDIENCE,// установка потребителя токена
            ValidateLifetime = true,// будет ли валидироваться время существования
            IssuerSigningKey = AuthOptions.GetSymmetricSecurityKey(),// установка ключа безопасности
            ValidateIssuerSigningKey = true,// валидация ключа безопасности
        };
    });


builder.Services.AddControllersWithViews();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();

var app = builder.Build();
app.UseSession();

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

/*
app.Use(async (context, next) =>
{
    if (context.Request.Cookies.TryGetValue("JwtToken", out var token))
    {
        context.Request.Headers.Append("Authorization", $"Bearer {token}");
    }
    await next();
});
*/


app.UseAuthentication();
app.UseAuthorization();
app.UseWebSockets();
app.UseMiddleware<ChatWebSocketMiddleware>();


/*
app.Map("/login/{username}", (string username) =>
{
    var claims = new List<Claim> { new Claim(ClaimTypes.Name, username) };
    var jwt = new JwtSecurityToken(
            issuer: AuthOptions.ISSUER,
            audience: AuthOptions.AUDIENCE,
            claims: claims,
            expires: DateTime.UtcNow.Add(TimeSpan.FromMinutes(2)), // время действия 2 минуты
            signingCredentials: new SigningCredentials(AuthOptions.GetSymmetricSecurityKey(), SecurityAlgorithms.HmacSha256));

    return new JwtSecurityTokenHandler().WriteToken(jwt);
});
*/
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "HomeSpecific",
    pattern: "/", // Пустой URL соответствует корневому адресу
    defaults: new { controller = "Home", action = "Index" });

app.MapControllerRoute(
    name: "LoginSpecific",
    pattern: "login", // URL /login
    defaults: new { controller = "Auth", action = "Login" });

app.MapControllerRoute(
    name: "LoginCreateSpecific",
    pattern: "create", // URL /create
    defaults: new { controller = "Auth", action = "Create" });

app.MapControllerRoute(
    name: "ChatRoom",
    pattern: "chat",
    defaults: new { controller = "Chat", action = "Index" });

app.MapControllerRoute(
    name: "LogoutSpecific",
    pattern: "logout/{user_id}", // URL /logout
    defaults: new { controller = "Auth", action = "Logout", user_id = "" });

app.MapControllerRoute(
    name: "GetContactConversations",
    pattern: "contact/conversations/{contact}",
    defaults: new { controller = "Chat", action = "ConversationWithContact", contact = "" });



app.Run();



public class AuthOptions
{
    public const string ISSUER = "PigServer"; // издатель токена
    public const string AUDIENCE = "PigClient"; // потребитель токена
    const string KEY = "skotorilyeubogenkiegovnourodsiluntegiandkuziobosrannnie!sobakinedodelanieragnarikakaerjano_kozel3!";   // ключ для шифрации
    public static SymmetricSecurityKey GetSymmetricSecurityKey() =>
        new SymmetricSecurityKey(Encoding.UTF8.GetBytes(KEY));
}