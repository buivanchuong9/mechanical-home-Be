using Microsoft.EntityFrameworkCore;
namespace HuanLuong.Infrastructure;
public sealed class Record { public Guid Id {get;set;}=Guid.NewGuid(); public string Module {get;set;}=""; public string Data {get;set;}="{}"; public DateTime UpdatedAt {get;set;}=DateTime.UtcNow; public string? UniqueKey {get;set;} }
public sealed class WorkshopDb(DbContextOptions<WorkshopDb> options):DbContext(options){ public DbSet<Record> Records=>Set<Record>(); protected override void OnModelCreating(ModelBuilder b){b.Entity<Record>().HasIndex(x=>new{x.Module,x.UniqueKey}).IsUnique();b.Entity<Record>().HasIndex(x=>x.Module);b.Entity<Record>().Property(x=>x.Data).HasColumnType("jsonb");} }
