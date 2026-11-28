using System.Text.Json;
using HuanLuong.Infrastructure;
namespace HuanLuong.Modules.Records;
public static class RecordRules {
 public static string Text(JsonElement e,string name)=>e.TryGetProperty(name,out var v)?v.ValueKind==JsonValueKind.String?v.GetString()??"":v.ToString():"";
 public static decimal Number(JsonElement e,string name)=>decimal.TryParse(Text(e,name),System.Globalization.NumberStyles.Number,System.Globalization.CultureInfo.InvariantCulture,out var n)?n:throw new ArgumentException($"{name} không hợp lệ");
 public static string? Validate(string module,JsonElement e){if(e.ValueKind!=JsonValueKind.Object)throw new ArgumentException("Cần object JSON");if(module=="attendance"){var worker=Text(e,"worker").Trim();var date=Text(e,"date");var session=Text(e,"session").ToLowerInvariant();if(worker==""||!DateOnly.TryParseExact(date,"yyyy-MM-dd",out _)||session is not ("morning" or "afternoon")||Number(e,"dailyRate")<0)throw new ArgumentException("Cần worker, date yyyy-MM-dd, session morning/afternoon và dailyRate >=0");return $"{worker.ToLowerInvariant()}|{date}|{session}";}if(module=="inquiries"&&(Text(e,"name").Trim()==""||Text(e,"phone").Trim()==""||Text(e,"description").Trim()==""))throw new ArgumentException("Thiếu thông tin liên hệ");return null;}
 public static object View(Record r)=>new{id=r.Id,data=JsonSerializer.Deserialize<JsonElement>(r.Data),updatedAt=r.UpdatedAt};
 public static bool Published(Record r)=>Text(JsonSerializer.Deserialize<JsonElement>(r.Data),"published").Equals("true",StringComparison.OrdinalIgnoreCase);
 public static object PublicView(Record r){var e=JsonSerializer.Deserialize<JsonElement>(r.Data);var fields=new[]{"name","category","brand","price","unit","description","images"};return new{id=r.Id,data=fields.Where(f=>e.TryGetProperty(f,out _)).ToDictionary(f=>f,f=>e.GetProperty(f))};}
}
