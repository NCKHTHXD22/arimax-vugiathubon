using System.Globalization;
using AutoForecaster.Services;

// Backtest cuốn (rolling-origin) 24h cho MỘT hồ bất kỳ trên engine ARIMAX.
// Protocol: warmup 168h lịch sử liên tục, mỗi 24h phát 1 lượt dự báo 1..24h,
// chỉ chấm trên đoạn quan trắc thật (không nội suy).
//
// Dữ liệu vào: CSV [time, qvao, rain_lake] theo giờ
//   qvao      : lưu lượng về (m3/s) — quan trắc thủy điện (VNDMS)
//   rain_lake : mưa đại diện lưu vực (trung bình trọng số các trạm quanh hồ)
//
// Chạy:  dotnet run -c Release -- <đường_dẫn_csv> [reservoir_id]
//   reservoir_id: id VNDMS để áp ngưỡng flood-boost
//   (A Vương=1, Đắk Mi 4=2, Sông Bung 4=3, Sông Tranh 2=4; mặc định 0 = tắt)

const int HORIZON = 24;
const int WARMUP = 24 * 7;      // 168h
const int STRIDE = 24;
const int MIN_SEG = WARMUP + HORIZON + 24; // 216h

if (args.Length < 1)
{
    Console.WriteLine("Cách dùng: dotnet run -c Release -- <dataset.csv> [reservoir_id]");
    return;
}
string csv = args[0];
int RES_ID = args.Length > 1 ? int.Parse(args[1]) : 0;

var qvao = new List<double?>();
var rain = new List<double>();
var lines = File.ReadAllLines(csv);
for (int i = 1; i < lines.Length; i++)
{
    var parts = lines[i].Split(',');
    double? q = null;
    if (parts.Length > 1 && !string.IsNullOrWhiteSpace(parts[1]))
        q = double.Parse(parts[1], CultureInfo.InvariantCulture);
    double r = 0.0;
    if (parts.Length > 2 && !string.IsNullOrWhiteSpace(parts[2]))
        r = double.Parse(parts[2], CultureInfo.InvariantCulture);
    qvao.Add(q);
    rain.Add(r);
}
Console.WriteLine($"[OK] Loaded {qvao.Count} rows, qvao valid {qvao.Count(x => x.HasValue)}");

// Tách các đoạn quan trắc liên tục
var segments = new List<(int s, int e)>();
int? start = null;
for (int i = 0; i < qvao.Count; i++)
{
    bool v = qvao[i].HasValue;
    if (v && start == null) start = i;
    else if (!v && start != null)
    {
        if (i - start.Value >= MIN_SEG) segments.Add((start.Value, i));
        start = null;
    }
}
if (start != null && qvao.Count - start.Value >= MIN_SEG) segments.Add((start.Value, qvao.Count));
Console.WriteLine($"[OK] {segments.Count} contiguous segments >= {MIN_SEG}h");

var sqByH = new double[HORIZON];
var absByH = new double[HORIZON];
var biasByH = new double[HORIZON];
var nByH = new int[HORIZON];
double actSum = 0, actMax = 0; int nAll = 0;

foreach (var (s, e) in segments)
{
    var flow = new List<double>();
    var rn = new List<double>();
    for (int i = s; i < e; i++) { flow.Add(qvao[i]!.Value); rn.Add(rain[i]); }
    int len = flow.Count;

    for (int t = WARMUP; t + HORIZON <= len; t += STRIDE)
    {
        var flowHist = flow.GetRange(0, t);
        var rainHist = rn.GetRange(0, t);
        var rainFuture = rn.GetRange(t, HORIZON);
        var preds = ArimaService.ForecastARIMAX(flowHist, rainHist, rainFuture, HORIZON, RES_ID);
        for (int h = 0; h < HORIZON; h++)
        {
            double actual = flow[t + h];
            double err = preds[h] - actual;
            sqByH[h] += err * err;
            absByH[h] += Math.Abs(err);
            biasByH[h] += err;
            nByH[h]++;
            actSum += actual; nAll++;
            if (actual > actMax) actMax = actual;
        }
    }
}

double sqAll = 0, absAll = 0, biasAll = 0;
for (int h = 0; h < HORIZON; h++) { sqAll += sqByH[h]; absAll += absByH[h]; biasAll += biasByH[h]; }

Console.WriteLine();
Console.WriteLine("=== Overall ARIMAX (24h-ahead, rolling) ===");
Console.WriteLine($"  n          : {nAll}");
Console.WriteLine($"  RMSE       : {Math.Sqrt(sqAll / nAll):F3}");
Console.WriteLine($"  MAE        : {absAll / nAll:F3}");
Console.WriteLine($"  Bias       : {biasAll / nAll:F3}");
Console.WriteLine($"  actual_mean: {actSum / nAll:F3}");
Console.WriteLine($"  actual_max : {actMax:F3}");
Console.WriteLine();
Console.WriteLine("horizon_h,RMSE,MAE,Bias,n");
for (int h = 0; h < HORIZON; h++)
    Console.WriteLine($"{h + 1},{Math.Sqrt(sqByH[h] / nByH[h]):F3},{absByH[h] / nByH[h]:F3},{biasByH[h] / nByH[h]:F3},{nByH[h]}");
