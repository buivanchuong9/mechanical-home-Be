using System.Text;
using Microsoft.AspNetCore.RateLimiting;
using System.Text.Json;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using HuanLuong.Infrastructure;
using HuanLuong.Modules;
using HuanLuong.Modules.Records;
using HuanLuong.Modules.Calculation;
var b=WebApplication.CreateBuilder(args);
var secret=b.Configuration["Jwt:Key"]??throw new InvalidOperationException("Set Jwt__Key");
var password=b.Configuration["Admin:Password"]??throw new InvalidOperationException("Set Admin__Password");
if(secret.Length<32||password.Length<12)throw new InvalidOperationException("Weak secret/password");
var signing=new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
b.Services.AddDbContext<WorkshopDb>(o=>o.UseNpgsql(b.Configuration.GetConnectionString("Workshop")));
b.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o=>o.TokenValidationParameters=new(){ValidateIssuer=true,ValidIssuer="HuanLuong",ValidateAudience=true,ValidAudience="Workshop",ValidateLifetime=true,ValidateIssuerSigningKey=true,IssuerSigningKey=signing,ClockSkew=TimeSpan.FromSeconds(15)});
b.Services.AddAuthorization();
b.Services.AddCors(o=>o.AddDefaultPolicy(p=>p.WithOrigins((b.Configuration["Cors:Origins"]??"http://localhost:5173").Split(',',StringSplitOptions.RemoveEmptyEntries)).AllowAnyHeader().AllowAnyMethod()));
b.Services.AddRateLimiter(o=>{o.RejectionStatusCode=429;o.AddFixedWindowLimiter("public",x=>{x.PermitLimit=20;x.Window=TimeSpan.FromMinutes(1);});});
var app=b.Build();
var media=Path.GetFullPath(b.Configuration["Media:Path"]??"media");Directory.CreateDirectory(media);
app.Use(async(ctx,next)=>{try{await next();}catch(ArgumentException e){ctx.Response.StatusCode=400;await ctx.Response.WriteAsJsonAsync(new{error=e.Message});}catch(DbUpdateException){ctx.Response.StatusCode=409;await ctx.Response.WriteAsJsonAsync(new{error="Xung đột dữ liệu hoặc lỗi lưu"});}});
app.UseCors();app.UseAuthentication();app.UseAuthorization();app.UseRateLimiter();
app.UseStaticFiles(new StaticFileOptions{FileProvider=new PhysicalFileProvider(media),RequestPath="/media",OnPrepareResponse=c=>c.Context.Response.Headers["X-Content-Type-Options"]="nosniff"});
using(var scope=app.Services.CreateScope()){await scope.ServiceProvider.GetRequiredService<WorkshopDb>().Database.EnsureCreatedAsync();}
app.MapGet("/health",()=>Results.Ok(new{status="ok"}));
app.MapPost("/api/auth/login",(LoginInput input)=>{if(!CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(input.Password??"")),SHA256.HashData(Encoding.UTF8.GetBytes(password))))return Results.Unauthorized();var token=new JwtSecurityToken("HuanLuong","Workshop",new[]{new Claim(ClaimTypes.Name,"owner"),new Claim(ClaimTypes.Role,"Admin")},expires:DateTime.UtcNow.AddHours(2),signingCredentials:new SigningCredentials(signing,SecurityAlgorithms.HmacSha256));return Results.Ok(new{token=new JwtSecurityTokenHandler().WriteToken(token)});}).RequireRateLimiting("public");
var admin=app.MapGroup("/api/admin").RequireAuthorization();
admin.MapGet("/{module}",async(string module,WorkshopDb db)=>{Check(module);return (await db.Records.AsNoTracking().Where(r=>r.Module==module).OrderByDescending(r=>r.UpdatedAt).Take(1000).ToListAsync()).Select(RecordRules.View);});
admin.MapPost("/{module}",async(string module,JsonElement data,WorkshopDb db)=>{Check(module);var key=RecordRules.Validate(module,data);var r=new Record{Module=module,Data=data.GetRawText(),UniqueKey=key};db.Add(r);await db.SaveChangesAsync();return Results.Created($"/api/admin/{module}/{r.Id}",RecordRules.View(r));});
admin.MapPut("/{module}/{id:guid}",async(string module,Guid id,JsonElement data,WorkshopDb db)=>{Check(module);var r=await db.Records.FirstOrDefaultAsync(x=>x.Module==module&&x.Id==id);if(r is null)return Results.NotFound();r.UniqueKey=RecordRules.Validate(module,data);r.Data=data.GetRawText();r.UpdatedAt=DateTime.UtcNow;await db.SaveChangesAsync();return Results.Ok(RecordRules.View(r));});
admin.MapDelete("/{module}/{id:guid}",async(string module,Guid id,WorkshopDb db)=>{Check(module);var r=await db.Records.FirstOrDefaultAsync(x=>x.Module==module&&x.Id==id);if(r is null)return Results.NotFound();db.Remove(r);await db.SaveChangesAsync();return Results.NoContent();});
app.MapGet("/api/public/{module}",async(string module,WorkshopDb db)=>{if(module is not ("products" or "projects-public"))return Results.NotFound();var records=await db.Records.AsNoTracking().Where(r=>r.Module==module).Take(1000).ToListAsync();return Results.Ok(records.Where(RecordRules.Published).Select(RecordRules.PublicView));});
app.MapPost("/api/public/inquiries",async(JsonElement data,WorkshopDb db)=>{RecordRules.Validate("inquiries",data);var safe=new{name=RecordRules.Text(data,"name"),phone=RecordRules.Text(data,"phone"),description=RecordRules.Text(data,"description")};db.Add(new Record{Module="inquiries",Data=JsonSerializer.Serialize(safe)});await db.SaveChangesAsync();return Results.Ok(new{accepted=true});}).RequireRateLimiting("public");
app.MapPost("/api/media",async(HttpRequest req)=>{
    if(!req.HasFormContentType)
        return Results.BadRequest();
var form=await req.ReadFormAsync();
var file=form.Files.GetFile("file");
    if(file is null||file.Length<=0||file.Length>10_000_000)
        return Results.BadRequest(new{error="Ảnh tối đa 10MB"});
await using var stream=file.OpenReadStream();
var head=new byte[12];
    if(await stream.ReadAtLeastAsync(head,12,false)<12)
        return Results.BadRequest();
var ext=head[0]==255&&head[1]==216&&head[2]==255?".jpg":
head.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10})?".png":Encoding.ASCII.GetString(head,0,4)=="RIFF"&&Encoding.ASCII.GetString(head,8,4)=="WEBP"?".webp":null;
    if(ext is null)
        return Results.BadRequest(new{error="Chỉ JPG PNG WebP"});
        stream.Position=0;
var name=Guid.NewGuid()+ext;
await using(var output=File.Create(Path.Combine(media,name))){await stream.CopyToAsync(output);}
var origin=b.Configuration["Media:PublicOrigin"]??"http://localhost:5080";
    return Results.Ok(new{url=origin.TrimEnd('/')+"/media/"+name});
    })
    .RequireAuthorization();
app.MapPost("/api/tools/price",(PriceInput p)=>Calculator.Price(p)).RequireAuthorization();
app.MapPost("/api/tools/cut",(CutInput p)=>Calculator.Cut(p)).RequireAuthorization();
app.MapGet("/api/tools/payroll",async(string worker,DateOnly from,DateOnly to,WorkshopDb db)=>{if(from>to)throw new ArgumentException("Khoảng ngày sai");var records=await db.Records.Where(x=>x.Module=="attendance").ToListAsync();var rows=records.Select(x=>JsonSerializer.Deserialize<JsonElement>(x.Data)).Where(x=>RecordRules.Text(x,"worker").Equals(worker,StringComparison.OrdinalIgnoreCase)&&DateOnly.TryParse(RecordRules.Text(x,"date"),out var day)&&day>=from&&day<=to).ToList();return new{days=rows.Count/2m,gross=rows.Sum(x=>RecordRules.Number(x,"dailyRate")/2m)};}).RequireAuthorization();
app.Run();
static void Check(string module){if(!Registry.Allowed.Contains(module))throw new ArgumentException("Module không tồn tại");}
record LoginInput(string Password);
