namespace HuanLuong.Modules.Calculation;
public record PriceInput(decimal Width,decimal Height,int Quantity,decimal Rate,decimal Extras);
public record CutInput(int Stock,int Kerf,int[] Cuts);
public static class Calculator {
 public static object Price(PriceInput p){if(p.Width<=0||p.Height<=0||p.Quantity<=0||p.Rate<0||p.Extras<0)throw new ArgumentException("Thông số không hợp lệ");var area=p.Width*p.Height/1_000_000m*p.Quantity;return new{area,total=decimal.Round(area*p.Rate+p.Extras,0,MidpointRounding.AwayFromZero)};}
 public static object Cut(CutInput p){if(p.Stock<=0||p.Kerf<0||p.Cuts is null||p.Cuts.Length>1000||p.Cuts.Any(c=>c<=0||((long)c+p.Kerf)>p.Stock))throw new ArgumentException("Thông số cắt không hợp lệ");var bins=new List<List<int>>();foreach(var c in p.Cuts.OrderDescending()){var bin=bins.FirstOrDefault(b=>b.Sum(x=>(long)x+p.Kerf)+c+p.Kerf<=p.Stock);if(bin is null){bin=new();bins.Add(bin);}bin.Add(c);}return new{method="first-fit-decreasing; conservative kerf per piece",bars=bins.Select(b=>new{pieces=b,remaining=p.Stock-b.Sum(x=>(long)x+p.Kerf)}),count=bins.Count};}
}
