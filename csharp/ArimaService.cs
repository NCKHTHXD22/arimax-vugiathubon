using System;
using System.Collections.Generic;
using System.Linq;

namespace VuGiaThuBonDSS.Services
{
    public class ArimaxTrainResult
    {
        public double[] Coefficients { get; set; }
        public int BestLag { get; set; }
        public int BestP { get; set; }

        public double TrainRMSE { get; set; }
        public double TrainMAE { get; set; }
        public double TrainNSE { get; set; }

        public double ValRMSE { get; set; }
        public double ValMAE { get; set; }
        public double ValNSE { get; set; }

        public double TestRMSE { get; set; }
        public double TestMAE { get; set; }
        public double TestNSE { get; set; }

        public int TotalSamples { get; set; }
        public int TrainSamples { get; set; }
        public int ValSamples { get; set; }
        public int TestSamples { get; set; }
        public DateTime TrainedAt { get; set; }
        public int ReservoirId { get; set; }
        public string RainSourceName { get; set; } // "OpenMeteo (vệ tinh)" hoặc "Trạm đo VNDMS (N trạm)"
        public DateTime DataStartDate { get; set; }
        public DateTime DataEndDate { get; set; }

        private static string L(string key) => LanguageService.Instance.Get(key);
        private static string Lf(string key, params object[] args) => string.Format(LanguageService.Instance.Get(key), args);

        public string Summary()
        {
            string dataRange = DataStartDate != default && DataEndDate != default
                ? Lf("BT_DataRange", DataStartDate.ToString("dd/MM/yyyy"), DataEndDate.ToString("dd/MM/yyyy"))
                : Lf("BT_DataSamples", TotalSamples);
            string rainInfo = !string.IsNullOrEmpty(RainSourceName) ? Lf("BT_RainSource", RainSourceName) : "";

            return L("BT_ArimaxResultHeader") + "\n" +
                   Lf("BT_Params", BestP, BestLag) + "\n" +
                   Lf("BT_DataSplit", TotalSamples, TrainSamples, ValSamples, TestSamples) + " (" + dataRange + ")\n" +
                   (rainInfo != "" ? $"{rainInfo}\n" : "") +
                   "\n" + L("BT_TrainSet") + "\n" +
                   $"  RMSE: {TrainRMSE:F4}  |  MAE: {TrainMAE:F4}  |  NSE: {TrainNSE:F4}\n" +
                   "\n" + L("BT_ValSet") + "\n" +
                   $"  RMSE: {ValRMSE:F4}  |  MAE: {ValMAE:F4}  |  NSE: {ValNSE:F4}\n" +
                   "\n" + L("BT_TestSet") + "\n" +
                   $"  RMSE: {TestRMSE:F4}  |  MAE: {TestMAE:F4}  |  NSE: {TestNSE:F4}\n" +
                   "\n" + Lf("BT_TrainedAt", TrainedAt.ToString("dd/MM/yyyy HH:mm:ss"));
        }
    }

    public class BacktestRow
    {
        public DateTime Time { get; set; }
        public double Actual { get; set; }
        public double? Forecast1h { get; set; }
        public double? Forecast3h { get; set; }
        public double? Forecast6h { get; set; }
        
        // LSTM Quantiles
        public double? LstmP10_1h { get; set; }
        public double? LstmP50_1h { get; set; }
        public double? LstmP90_1h { get; set; }
        
        public double? Error1h => Forecast1h.HasValue ? Math.Abs(Actual - Forecast1h.Value) : (double?)null;
        public double? Error3h => Forecast3h.HasValue ? Math.Abs(Actual - Forecast3h.Value) : (double?)null;
        public double? Error6h => Forecast6h.HasValue ? Math.Abs(Actual - Forecast6h.Value) : (double?)null;
    }

    public class BacktestResult
    {
        public double RMSE_1h { get; set; }
        public double MAE_1h { get; set; }
        public double NSE_1h { get; set; }

        public double RMSE_3h { get; set; }
        public double MAE_3h { get; set; }
        public double NSE_3h { get; set; }

        public double RMSE_6h { get; set; }
        public double MAE_6h { get; set; }
        public double NSE_6h { get; set; }

        public double PeakActual { get; set; }
        public DateTime PeakActualTime { get; set; }
        public double PeakForecast1h { get; set; }
        public DateTime PeakForecastTime1h { get; set; }
        public double PeakError { get; set; }
        public double PeakTimingErrorHours { get; set; }

        public List<BacktestRow> Rows { get; set; } = new List<BacktestRow>();
        public int TotalSteps { get; set; }
        // Quỹ đạo dự báo đầy đủ: key = index thời điểm trong chuỗi flood, value = 6 giá trị dự báo (1..6h).
        public Dictionary<int, double[]> ForecastsAtIndex { get; set; }

        private static string L(string key) => LanguageService.Instance.Get(key);
        private static string Lf(string key, params object[] args) => string.Format(LanguageService.Instance.Get(key), args);

        public string Summary()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine(L("BT_BacktestHeader"));
            sb.AppendLine(Lf("BT_TotalSteps", TotalSteps));
            sb.AppendLine("\n" + L("BT_Forecast1h"));
            sb.AppendLine($"  RMSE: {RMSE_1h:F2}  |  MAE: {MAE_1h:F2}  |  NSE: {NSE_1h:F4}");
            sb.AppendLine("\n" + L("BT_Forecast3h"));
            sb.AppendLine($"  RMSE: {RMSE_3h:F2}  |  MAE: {MAE_3h:F2}  |  NSE: {NSE_3h:F4}");
            sb.AppendLine("\n" + L("BT_Forecast6h"));
            sb.AppendLine($"  RMSE: {RMSE_6h:F2}  |  MAE: {MAE_6h:F2}  |  NSE: {NSE_6h:F4}");
            sb.AppendLine("\n" + L("BT_PeakAnalysis"));
            sb.AppendLine("  " + Lf("BT_PeakActual", PeakActual.ToString("F2"), PeakActualTime.ToString("dd/MM/yyyy HH:00")));
            sb.AppendLine("  " + Lf("BT_PeakForecast", PeakForecast1h.ToString("F2"), PeakForecastTime1h.ToString("dd/MM/yyyy HH:00")));
            sb.AppendLine("  " + Lf("BT_PeakError", PeakError.ToString("F2"), (PeakActual > 0 ? PeakError / PeakActual * 100 : 0).ToString("F1")));
            sb.AppendLine("  " + Lf("BT_TimeError", PeakTimingErrorHours.ToString("F0")));

            // Bảng dự báo theo góc nhìn operator: tại mỗi giờ, model dự báo gì?
            if (Rows != null && Rows.Count > 0)
            {
                int peakIdx = -1;
                for (int i = 0; i < Rows.Count; i++)
                    if (Rows[i].Actual == PeakActual) { peakIdx = i; break; }

                if (peakIdx >= 6)
                {
                    sb.AppendLine("\n" + L("BT_OperatorView"));
                    sb.AppendLine($"  {L("BT_ColTime"),16} {L("BT_ColActual"),10} {L("BT_ColFc1h"),10} {L("BT_ColFc3h"),10} {L("BT_ColFc6h"),10} {L("BT_ColNote")}");

                    // Hiển thị 8 giờ trước đỉnh đến đỉnh
                    int startIdx = Math.Max(0, peakIdx - 8);
                    for (int i = startIdx; i <= peakIdx; i++)
                    {
                        string timeStr = Rows[i].Time.ToString("dd/MM HH:00");
                        double actual = Rows[i].Actual;

                        // Tại thời điểm i, model dự báo cho i+1, i+3, i+6
                        // Forecast1h tại row[i+1] = dự báo từ i cho i+1
                        string fc1 = (i + 1 < Rows.Count && Rows[i + 1].Forecast1h.HasValue)
                            ? Rows[i + 1].Forecast1h.Value.ToString("F0") : "-";
                        string fc3 = (i + 3 < Rows.Count && Rows[i + 3].Forecast3h.HasValue)
                            ? Rows[i + 3].Forecast3h.Value.ToString("F0") : "-";
                        string fc6 = (i + 6 < Rows.Count && Rows[i + 6].Forecast6h.HasValue)
                            ? Rows[i + 6].Forecast6h.Value.ToString("F0") : "-";

                        // Nhận xét tự động
                        string note = "";
                        if (i == peakIdx) note = L("BT_NotePeak");
                        else
                        {
                            // Kiểm tra DB có tăng so với Q hiện tại không
                            double maxFc = 0;
                            if (i + 1 < Rows.Count && Rows[i + 1].Forecast1h.HasValue)
                                maxFc = Math.Max(maxFc, Rows[i + 1].Forecast1h.Value);
                            if (i + 3 < Rows.Count && Rows[i + 3].Forecast3h.HasValue)
                                maxFc = Math.Max(maxFc, Rows[i + 3].Forecast3h.Value);
                            if (i + 6 < Rows.Count && Rows[i + 6].Forecast6h.HasValue)
                                maxFc = Math.Max(maxFc, Rows[i + 6].Forecast6h.Value);

                            if (maxFc > actual * 1.5) note = L("BT_NoteRisingStrong");
                            else if (maxFc > actual * 1.2) note = L("BT_NoteRising");
                        }

                        sb.AppendLine($"  {timeStr,16} {actual,10:F0} {fc1,10} {fc3,10} {fc6,10} {note}");
                    }

                    sb.AppendLine("\n  " + Lf("BT_NaiveNote", Rows[peakIdx - 6].Actual.ToString("F0")));
                    sb.AppendLine("  " + L("BT_ArimaxTrendNote"));
                }
            }

            return sb.ToString();
        }
    }

    /// <summary>
    /// Direct Forecasting model: chứa N model ARIMAX riêng biệt, mỗi model dự báo trực tiếp 1 horizon cụ thể.
    /// Tránh error accumulation của recursive multi-step ARIMA.
    /// </summary>
    public class DirectForecastModel
    {
        public int NumHorizons { get; set; } = 6;
        public ArimaxTrainResult[] Models { get; set; } // [0]=1h, [1]=2h, ..., [5]=6h
        public int ReservoirId { get; set; }
        public string RainSourceName { get; set; }
        public DateTime TrainedAt { get; set; }
        public DateTime DataStartDate { get; set; }
        public DateTime DataEndDate { get; set; }
        public int TotalSamples { get; set; }

        private static string L(string key) => LanguageService.Instance.Get(key);
        private static string Lf(string key, params object[] args) => string.Format(LanguageService.Instance.Get(key), args);

        public string Summary()
        {
            string dataRange = DataStartDate != default && DataEndDate != default
                ? Lf("BT_DataRange", DataStartDate.ToString("dd/MM/yyyy"), DataEndDate.ToString("dd/MM/yyyy"))
                : Lf("BT_DataSamples", TotalSamples);
            string rainInfo = !string.IsNullOrEmpty(RainSourceName) ? Lf("BT_RainSource", RainSourceName) : "";

            var sb = new System.Text.StringBuilder();
            sb.AppendLine(Lf("BT_DirectHeader", NumHorizons));
            sb.AppendLine(dataRange);
            if (!string.IsNullOrEmpty(rainInfo)) sb.AppendLine(rainInfo);
            sb.AppendLine(Lf("BT_TrainedAt", TrainedAt.ToString("dd/MM/yyyy HH:mm:ss")));
            sb.AppendLine();
            sb.AppendLine($"{L("BT_ColHorizon"),-10} {L("BT_ColP"),3} {L("BT_ColL"),3} {L("BT_ColTrainNse"),12} {L("BT_ColValNse"),12} {L("BT_ColTestNse"),12}");
            for (int i = 0; i < Models.Length; i++)
            {
                var m = Models[i];
                if (m == null) { sb.AppendLine($"{(i + 1) + "h",-10} " + L("BT_NotTrained")); continue; }
                sb.AppendLine($"{(i + 1) + "h",-10} {m.BestP,3} {m.BestLag,3} {m.TrainNSE,12:F4} {m.ValNSE,12:F4} {m.TestNSE,12:F4}");
            }
            return sb.ToString();
        }
    }

    /// <summary>
    /// Kết quả dự báo điểm ARIMAX (point forecast, không kèm dải tin cậy).
    /// </summary>
    public class ForecastInterval
    {
        public List<double> PointForecast { get; set; } = new List<double>(); // raw model output
    }

    public static class ArimaService
    {
        /// <summary>
        /// Backtest: Mô phỏng dự báo trên trận lũ đã xảy ra.
        /// Đi từng giờ, tại mỗi thời điểm dùng model đã train để dự báo 6h tới,
        /// rồi so sánh với thực tế.
        /// </summary>
        public static BacktestResult BacktestFlood(ArimaxTrainResult model,
            List<double> fullFlow, List<double> fullRain, int forecastSteps = 6,
            Action<int, int> onProgress = null, int reservoirId = 0,
            DateTime? startTime = null)
        {
            var result = new BacktestResult();
            int n = fullFlow.Count;
            int warmup = Math.Max(72, model.BestP + model.BestLag + 24);

            if (n < warmup + forecastSteps + 1)
                throw new Exception($"Dữ liệu quá ngắn ({n}h). Cần ít nhất {warmup + forecastSteps + 1}h.");

            // Mảng lưu dự báo tại từng lead time
            // forecasts[t][leadTime] = giá trị dự báo tại thời điểm t với lead time (1-6h)
            var forecastsAt = new Dictionary<int, double[]>(); // key = thời điểm gốc, value = 6 giá trị dự báo

            int totalSteps = n - warmup - forecastSteps;
            int step = 0;

            for (int t = warmup; t < n - forecastSteps; t++)
            {
                // Cắt dữ liệu từ đầu đến thời điểm t
                var flowSlice = fullFlow.Take(t + 1).ToList();
                var rainSlice = fullRain.Take(t + 1).ToList();
                var rainFuture = fullRain.Skip(t + 1).Take(forecastSteps).ToList();
                while (rainFuture.Count < forecastSteps) rainFuture.Add(0);

                // Dự báo
                var fc = ForecastWithTrainedModel(model, flowSlice, rainSlice, rainFuture, forecastSteps, reservoirId);

                if (fc != null && fc.Count == forecastSteps)
                {
                    forecastsAt[t] = fc.ToArray();
                }

                step++;
                if (step % 100 == 0) onProgress?.Invoke(step, totalSteps);
            }

            // Thu thập cặp (actual, forecast) theo lead time
            var pairs1h = new List<(double obs, double sim)>();
            var pairs3h = new List<(double obs, double sim)>();
            var pairs6h = new List<(double obs, double sim)>();

            // Xây dựng rows cho bảng
            var rows = new List<BacktestRow>();
            for (int t = warmup; t < n; t++)
            {
                var row = new BacktestRow
                {
                    Actual = fullFlow[t],
                    Time = startTime.HasValue ? startTime.Value.AddHours(t) : default
                };

                // Dự báo 1h trước: tại thời điểm t-1, dự báo bước 1
                if (forecastsAt.ContainsKey(t - 1))
                {
                    row.Forecast1h = forecastsAt[t - 1][0];
                    pairs1h.Add((fullFlow[t], forecastsAt[t - 1][0]));
                }

                // Dự báo 3h trước: tại thời điểm t-3, dự báo bước 3
                if (forecastsAt.ContainsKey(t - 3) && forecastsAt[t - 3].Length >= 3)
                {
                    row.Forecast3h = forecastsAt[t - 3][2];
                    pairs3h.Add((fullFlow[t], forecastsAt[t - 3][2]));
                }

                // Dự báo 6h trước: tại thời điểm t-6, dự báo bước 6
                if (forecastsAt.ContainsKey(t - 6) && forecastsAt[t - 6].Length >= 6)
                {
                    row.Forecast6h = forecastsAt[t - 6][5];
                    pairs6h.Add((fullFlow[t], forecastsAt[t - 6][5]));
                }

                rows.Add(row);
            }

            result.Rows = rows;
            result.TotalSteps = forecastsAt.Count;

            // Tính metrics
            (result.RMSE_1h, result.MAE_1h, result.NSE_1h) = CalcMetrics(pairs1h);
            (result.RMSE_3h, result.MAE_3h, result.NSE_3h) = CalcMetrics(pairs3h);
            (result.RMSE_6h, result.MAE_6h, result.NSE_6h) = CalcMetrics(pairs6h);

            // Phân tích đỉnh lũ — tìm peak trong rows (post-warmup) thay vì fullFlow
            var peakRow = rows.OrderByDescending(r => r.Actual).FirstOrDefault();
            if (peakRow != null)
            {
                result.PeakActual = peakRow.Actual;
                result.PeakActualTime = peakRow.Time;
            }

            // Tìm đỉnh dự báo 1h
            var peakFcRow = rows.Where(r => r.Forecast1h.HasValue)
                                .OrderByDescending(r => r.Forecast1h.Value).FirstOrDefault();
            if (peakFcRow != null)
            {
                result.PeakForecast1h = peakFcRow.Forecast1h.Value;
                result.PeakForecastTime1h = peakFcRow.Time;
            }
            result.PeakError = Math.Abs(result.PeakActual - result.PeakForecast1h);
            result.PeakTimingErrorHours = startTime.HasValue
                ? Math.Abs((result.PeakActualTime - result.PeakForecastTime1h).TotalHours)
                : 0;

            return result;
        }

        /// <summary>
        /// Train ARIMA thuần (không có mưa). OLS chỉ có [ΔQ(t-1)..ΔQ(t-p), intercept].
        /// </summary>
        public static ArimaxTrainResult TrainARIMA_NoRain(List<double> flowHistory,
            double trainRatio = 0.6, double valRatio = 0.2, double testRatio = 0.2)
        {
            var result = new ArimaxTrainResult { TrainedAt = DateTime.Now };
            var cleanFlow = flowHistory.Select(x => x < 0 ? 0 : x).ToList();
            int n = cleanFlow.Count;
            result.TotalSamples = n;
            if (n < 100) throw new Exception($"Dữ liệu quá ít ({n} mẫu).");

            var diffFlow = new List<double>();
            for (int i = 1; i < cleanFlow.Count; i++)
                diffFlow.Add(cleanFlow[i] - cleanFlow[i - 1]);

            int trainEnd = (int)(n * trainRatio);
            int valEnd = (int)(n * (trainRatio + valRatio));

            var trainFlow = cleanFlow.Take(trainEnd).ToList();
            var valFlow = cleanFlow.Skip(trainEnd).Take(valEnd - trainEnd).ToList();
            var testFlow = cleanFlow.Skip(valEnd).ToList();
            var trainDiff = diffFlow.Take(trainEnd - 1).ToList();
            var valDiff = diffFlow.Skip(trainEnd - 1).Take(valEnd - trainEnd).ToList();

            result.TrainSamples = trainFlow.Count;
            result.ValSamples = valFlow.Count;
            result.TestSamples = testFlow.Count;
            result.BestLag = 0; // Không có mưa → lag = 0

            // Grid Search Best P trên Validation
            int bestP = 6;
            double bestValRMSE = double.MaxValue;

            for (int p = 3; p <= 12; p++)
            {
                try
                {
                    var coeffs = TrainOLS_NoRain(trainDiff, p);
                    if (coeffs == null) continue;

                    var valMetrics = EvaluateModel_NoRain(coeffs, p, trainFlow, trainDiff, valFlow);
                    if (valMetrics.rmse < bestValRMSE)
                    {
                        bestValRMSE = valMetrics.rmse;
                        bestP = p;
                    }
                }
                catch { continue; }
            }

            result.BestP = bestP;
            var finalCoeffs = TrainOLS_NoRain(trainDiff, bestP);
            result.Coefficients = finalCoeffs;

            // Metrics
            var trainMetrics = EvaluateModelInSample_NoRain(finalCoeffs, bestP, trainFlow, trainDiff);
            result.TrainRMSE = trainMetrics.rmse; result.TrainMAE = trainMetrics.mae; result.TrainNSE = trainMetrics.nse;

            var valMetricsFinal = EvaluateModel_NoRain(finalCoeffs, bestP, trainFlow, trainDiff, valFlow);
            result.ValRMSE = valMetricsFinal.rmse; result.ValMAE = valMetricsFinal.mae; result.ValNSE = valMetricsFinal.nse;

            var trainValFlow = cleanFlow.Take(valEnd).ToList();
            var trainValDiff = diffFlow.Take(valEnd - 1).ToList();
            var testMetrics = EvaluateModel_NoRain(finalCoeffs, bestP, trainValFlow, trainValDiff, testFlow);
            result.TestRMSE = testMetrics.rmse; result.TestMAE = testMetrics.mae; result.TestNSE = testMetrics.nse;

            return result;
        }

        /// <summary>
        /// ARIMA baseline: p cố định (mặc định 3), không mưa, không tối ưu.
        /// Dùng làm baseline so sánh với ARIMAX auto-optimize.
        /// </summary>
        public static ArimaxTrainResult TrainARIMA_Baseline(List<double> flowHistory,
            int fixedP = 3, double trainRatio = 0.6, double valRatio = 0.2, double testRatio = 0.2)
        {
            var result = new ArimaxTrainResult { TrainedAt = DateTime.Now };
            var cleanFlow = flowHistory.Select(x => x < 0 ? 0 : x).ToList();
            int n = cleanFlow.Count;
            result.TotalSamples = n;
            if (n < 100) throw new Exception($"Dữ liệu quá ít ({n} mẫu).");

            var diffFlow = new List<double>();
            for (int i = 1; i < cleanFlow.Count; i++)
                diffFlow.Add(cleanFlow[i] - cleanFlow[i - 1]);

            int trainEnd = (int)(n * trainRatio);
            int valEnd = (int)(n * (trainRatio + valRatio));

            var trainFlow = cleanFlow.Take(trainEnd).ToList();
            var valFlow = cleanFlow.Skip(trainEnd).Take(valEnd - trainEnd).ToList();
            var testFlow = cleanFlow.Skip(valEnd).ToList();
            var trainDiff = diffFlow.Take(trainEnd - 1).ToList();

            result.TrainSamples = trainFlow.Count;
            result.ValSamples = valFlow.Count;
            result.TestSamples = testFlow.Count;
            result.BestLag = 0;
            result.BestP = fixedP;

            var finalCoeffs = TrainOLS_NoRain(trainDiff, fixedP);
            result.Coefficients = finalCoeffs;

            var trainMetrics = EvaluateModelInSample_NoRain(finalCoeffs, fixedP, trainFlow, trainDiff);
            result.TrainRMSE = trainMetrics.rmse; result.TrainMAE = trainMetrics.mae; result.TrainNSE = trainMetrics.nse;

            var valMetricsFinal = EvaluateModel_NoRain(finalCoeffs, fixedP, trainFlow, trainDiff, valFlow);
            result.ValRMSE = valMetricsFinal.rmse; result.ValMAE = valMetricsFinal.mae; result.ValNSE = valMetricsFinal.nse;

            var trainValFlow = cleanFlow.Take(valEnd).ToList();
            var trainValDiff = diffFlow.Take(valEnd - 1).ToList();
            var testMetrics = EvaluateModel_NoRain(finalCoeffs, fixedP, trainValFlow, trainValDiff, testFlow);
            result.TestRMSE = testMetrics.rmse; result.TestMAE = testMetrics.mae; result.TestNSE = testMetrics.nse;

            return result;
        }

        // =====================================================================
        // ===== DIRECT MULTI-HORIZON FORECASTING =====
        // Train N model riêng, mỗi model dự báo trực tiếp 1 horizon (tránh error accumulation)
        // =====================================================================

        /// <summary>
        /// Huấn luyện N model ARIMAX direct (mỗi model 1 horizon 1..N).
        /// Target: Y_h[t] = Q(t+h) - Q(t). Rain dùng tại thời điểm (t+h-L) để phản ánh nhân quả vật lý.
        /// </summary>
        public static DirectForecastModel TrainDirectARIMAX(List<double> flowHistory, List<double> rainHistory,
            int numHorizons = 6, double trainRatio = 0.6, double valRatio = 0.2, double testRatio = 0.2)
        {
            var result = new DirectForecastModel
            {
                NumHorizons = numHorizons,
                TrainedAt = DateTime.Now,
                Models = new ArimaxTrainResult[numHorizons]
            };

            var cleanFlow = flowHistory.Select(x => x < 0 ? 0 : x).ToList();
            int n = cleanFlow.Count;
            result.TotalSamples = n;

            if (n < 200) throw new Exception($"Dữ liệu quá ít ({n} mẫu). Cần ít nhất 200 mẫu cho Direct Forecasting.");

            int trainEnd = (int)(n * trainRatio);
            int valEnd = (int)(n * (trainRatio + valRatio));

            var trainFlow = cleanFlow.Take(trainEnd).ToList();
            var trainRain = rainHistory.Take(trainEnd).ToList();

            // Train 1 model per horizon
            for (int h = 1; h <= numHorizons; h++)
            {
                var model = new ArimaxTrainResult
                {
                    TrainedAt = DateTime.Now,
                    TotalSamples = n,
                    TrainSamples = trainEnd,
                    ValSamples = valEnd - trainEnd,
                    TestSamples = n - valEnd
                };

                // 1. Find best lag specifically for this horizon
                int bestLag = FindBestLagForHorizon(trainFlow, trainRain, maxLag: 6, horizon: h);

                // 2. Find best P via AICc on validation
                int bestP = FindBestPForHorizon(cleanFlow, rainHistory, bestLag, h, trainEnd, valEnd, minP: 3, maxP: 4);

                model.BestLag = bestLag;
                model.BestP = bestP;

                // 3. Train Ridge OLS
                var coeffs = TrainOLSForHorizon(trainFlow, trainRain, bestP, bestLag, h);
                if (coeffs == null) throw new Exception($"Train thất bại cho horizon {h}h.");
                model.Coefficients = coeffs;

                // 4. Evaluate metrics on train / val / test
                var trainMetrics = EvaluateDirect(model, cleanFlow, rainHistory, 0, trainEnd, h);
                model.TrainRMSE = trainMetrics.rmse; model.TrainMAE = trainMetrics.mae; model.TrainNSE = trainMetrics.nse;

                var valMetrics = EvaluateDirect(model, cleanFlow, rainHistory, trainEnd, valEnd, h);
                model.ValRMSE = valMetrics.rmse; model.ValMAE = valMetrics.mae; model.ValNSE = valMetrics.nse;

                var testMetrics = EvaluateDirect(model, cleanFlow, rainHistory, valEnd, n, h);
                model.TestRMSE = testMetrics.rmse; model.TestMAE = testMetrics.mae; model.TestNSE = testMetrics.nse;

                result.Models[h - 1] = model;
            }

            return result;
        }

        /// <summary>
        /// Tìm lag tốt nhất cho horizon h bằng Pearson correlation giữa rain_cum_6h[t+h-L] và (flow[t+h]-flow[t]).
        /// </summary>
        private static int FindBestLagForHorizon(List<double> flow, List<double> rain, int maxLag, int horizon)
        {
            int n = flow.Count;
            if (n < 48 || horizon < 1) return 3;

            var diffH = new List<double>();
            var shiftedRain = new List<double>();
            for (int i = 0; i < n - horizon; i++)
            {
                diffH.Add(flow[i + horizon] - flow[i]);
                shiftedRain.Add((i + horizon < rain.Count) ? rain[i + horizon] : 0);
            }
            return FindBestLag(diffH, shiftedRain, maxLag);
        }

        /// <summary>
        /// AICc search for best P cho direct model ở horizon h.
        /// </summary>
        private static int FindBestPForHorizon(List<double> flow, List<double> rain,
            int bestLag, int horizon, int trainEnd, int valEnd, int minP, int maxP)
        {
            int bestP = minP;
            double bestAICc = double.MaxValue;

            var trainSlice = flow.Take(trainEnd).ToList();
            var trainRainSlice = rain.Take(trainEnd).ToList();

            for (int p = minP; p <= maxP; p++)
            {
                try
                {
                    var coeffs = TrainOLSForHorizon(trainSlice, trainRainSlice, p, bestLag, horizon);
                    if (coeffs == null) continue;

                    var tmpModel = new ArimaxTrainResult { Coefficients = coeffs, BestP = p, BestLag = bestLag };
                    var metrics = EvaluateDirect(tmpModel, flow, rain, trainEnd, valEnd, horizon);
                    if (double.IsNaN(metrics.rmse) || metrics.rmse <= 0) continue;

                    double mse = metrics.rmse * metrics.rmse;
                    int k = p + RAIN_COLS + 1;
                    int nVal = valEnd - trainEnd - horizon;
                    if (nVal <= k + 1) continue;

                    double aic = nVal * Math.Log(mse) + 2 * k;
                    double aicc = aic + 2.0 * k * (k + 1) / Math.Max(nVal - k - 1, 1);

                    if (aicc < bestAICc) { bestAICc = aicc; bestP = p; }
                }
                catch { }
            }
            return bestP;
        }

        /// <summary>
        /// Train Ridge OLS cho 1 horizon cụ thể. Target Y_h[t] = flow[t+h] - flow[t].
        /// Rain features tại time (t+h-L) — mô tả mưa "gây ra" Q thay đổi từ t đến t+h.
        /// </summary>
        private static double[] TrainOLSForHorizon(List<double> flow, List<double> rain,
            int p, int bestLag, int horizon, double lambda = -1)
        {
            int n = flow.Count;

            var diffFlow = new List<double>();
            for (int i = 1; i < n; i++) diffFlow.Add(flow[i] - flow[i - 1]);

            int minIdx = Math.Max(p, 1);                // cần ΔQ(t-1..t-p)
            int maxIdx = n - horizon - 1;               // cần flow[t+horizon]
            if (maxIdx - minIdx + 1 <= 10) return null;

            int cols = p + RAIN_COLS + 1;

            // Gap-aware: chỉ thêm hàng nếu mọi flow/ΔQ trong cửa sổ là số thật (không NaN).
            // Cửa sổ vắt qua lỗ hổng dữ liệu bị bỏ qua → không học từ giá trị bịa.
            var rows = new List<double[]>();
            var ys = new List<double>();

            for (int t = minIdx; t <= maxIdx; t++)
            {
                if (double.IsNaN(flow[t]) || double.IsNaN(flow[t + horizon])) continue;

                bool ok = true;
                var xr = new double[cols];
                for (int k = 0; k < p; k++)
                {
                    int idx = t - 1 - k;
                    double d = (idx >= 0 && idx < diffFlow.Count) ? diffFlow[idx] : 0;
                    if (double.IsNaN(d)) { ok = false; break; }
                    xr[k] = d;
                }
                if (!ok) continue;

                int rainIdx = t + horizon - bestLag;
                FillRainColumns(xr, p, rain, rainIdx);
                xr[p + RAIN_COLS] = 1.0; // intercept

                rows.Add(xr);
                ys.Add(flow[t + horizon] - flow[t]);
            }

            if (rows.Count <= 10) return null;

            int m = rows.Count;
            double[,] X = new double[m, cols];
            double[] Y = new double[m];
            for (int r = 0; r < m; r++)
            {
                for (int c = 0; c < cols; c++) X[r, c] = rows[r][c];
                Y[r] = ys[r];
            }

            if (lambda < 0) lambda = AutoTuneLambda(X, Y);
            return SolveOLS(X, Y, lambda);
        }

        /// <summary>
        /// Đánh giá direct model trên range [startIdx, endIdx) cho horizon h.
        /// KHÔNG có teacher forcing — mỗi điểm dự báo độc lập từ actual data.
        /// </summary>
        private static (double rmse, double mae, double nse) EvaluateDirect(
            ArimaxTrainResult model, List<double> flow, List<double> rain, int startIdx, int endIdx, int horizon)
        {
            int p = model.BestP;
            int bestLag = model.BestLag;
            var coeffs = model.Coefficients;
            if (coeffs == null) return (double.NaN, double.NaN, double.NaN);

            var diffFlow = new List<double>();
            for (int i = 1; i < flow.Count; i++) diffFlow.Add(flow[i] - flow[i - 1]);

            var obsList = new List<double>();
            var predList = new List<double>();

            int effStart = Math.Max(startIdx, p + 1);
            int effEnd = Math.Min(endIdx, flow.Count) - horizon;

            for (int t = effStart; t < effEnd; t++)
            {
                // Gap-aware: bỏ qua điểm có flow gốc/đích hoặc ΔQ trong cửa sổ là NaN.
                if (double.IsNaN(flow[t]) || double.IsNaN(flow[t + horizon])) continue;

                double arContrib = 0;
                bool ok = true;
                for (int k = 0; k < p; k++)
                {
                    int idx = t - 1 - k;
                    if (idx >= 0 && idx < diffFlow.Count)
                    {
                        if (double.IsNaN(diffFlow[idx])) { ok = false; break; }
                        arContrib += coeffs[k] * diffFlow[idx];
                    }
                }
                if (!ok) continue;

                int rainIdx = t + horizon - bestLag;
                double rainInput = (rainIdx >= 0 && rainIdx < rain.Count) ? rain[rainIdx] : 0;
                double rainContrib = CalcRainContribution(coeffs, p, rainInput, rain, rainIdx);
                double intercept = coeffs[p + RAIN_COLS];

                double yH = arContrib + rainContrib + intercept;
                double predicted = flow[t] + yH;
                if (predicted < 0) predicted = 0;

                obsList.Add(flow[t + horizon]);
                predList.Add(predicted);
            }

            if (obsList.Count == 0) return (double.NaN, double.NaN, double.NaN);

            double meanObs = obsList.Average();
            double sumSqError = 0, sumAbsError = 0, sumSqObs = 0;
            for (int i = 0; i < obsList.Count; i++)
            {
                double e = obsList[i] - predList[i];
                sumSqError += e * e;
                sumAbsError += Math.Abs(e);
                sumSqObs += (obsList[i] - meanObs) * (obsList[i] - meanObs);
            }

            double rmse = Math.Sqrt(sumSqError / obsList.Count);
            double mae = sumAbsError / obsList.Count;
            double nse = sumSqObs > 0 ? 1.0 - sumSqError / sumSqObs : double.NaN;
            return (rmse, mae, nse);
        }

        /// <summary>
        /// Dự báo multi-horizon bằng direct model. Mỗi bước dùng model riêng — KHÔNG error accumulation.
        /// </summary>
        public static List<double> ForecastWithDirectModel(DirectForecastModel directModel,
            List<double> recentFlow, List<double> recentRain, List<double> rainForecast, int steps,
            int reservoirId = 0)
        {
            if (directModel?.Models == null || directModel.Models.Length == 0
                || recentFlow == null || recentFlow.Count < 10)
                return ExponentialDecayForecast(recentFlow ?? new List<double>(), steps);

            steps = Math.Min(steps, directModel.NumHorizons);

            var cleanFlow = recentFlow.Select(x => x < 0 ? 0 : x).ToList();

            var diffFlow = new List<double>();
            for (int i = 1; i < cleanFlow.Count; i++)
                diffFlow.Add(cleanFlow[i] - cleanFlow[i - 1]);

            var fullRain = new List<double>(recentRain ?? new List<double>());
            fullRain.AddRange(rainForecast ?? new List<double>());
            int rainHistLen = recentRain?.Count ?? 0;

            // Gap-aware: dùng giá trị flow thật gần nhất (bỏ qua NaN ở đuôi chuỗi).
            double currentQ = double.NaN;
            for (int i = cleanFlow.Count - 1; i >= 0; i--)
                if (!double.IsNaN(cleanFlow[i])) { currentQ = cleanFlow[i]; break; }
            if (double.IsNaN(currentQ))
                return ExponentialDecayForecast(recentFlow, steps);

            var forecasts = new List<double>();

            for (int i = 0; i < steps; i++)
            {
                int h = i + 1;
                var model = directModel.Models[i];
                if (model?.Coefficients == null) { forecasts.Add(currentQ); continue; }

                int p = model.BestP;
                int bestLag = model.BestLag;
                var coeffs = model.Coefficients;

                // AR contribution từ actual data (KHÔNG dùng forecast trước đó); bỏ qua ΔQ là NaN (gap).
                double arContrib = 0;
                for (int k = 0; k < p; k++)
                {
                    int idx = diffFlow.Count - 1 - k;
                    if (idx >= 0 && !double.IsNaN(diffFlow[idx])) arContrib += coeffs[k] * diffFlow[idx];
                }

                // Rain: tại thời điểm T + h - bestLag (T = rainHistLen - 1)
                int rainIdx = rainHistLen - 1 + h - bestLag;
                double rainInput = (rainIdx >= 0 && rainIdx < fullRain.Count) ? fullRain[rainIdx] : 0;
                double rainContrib = CalcRainContribution(coeffs, p, rainInput, fullRain, rainIdx);
                double intercept = coeffs[p + RAIN_COLS];

                double yH = arContrib + rainContrib + intercept;
                double predQ = currentQ + yH;
                if (predQ < 0) predQ = 0;
                forecasts.Add(predQ);
            }

            // Smoothing 3-point moving average để tránh giật giữa các horizon
            forecasts = SmoothForecast(forecasts);

            // Flood Peak Boost rule-based
            forecasts = ApplyFloodPeakBoost(forecasts, fullRain, rainHistLen, reservoirId);

            // Analog blending (tắt khi lũ lớn)
            var analogShape = FindAnalogShape(cleanFlow, queryLen: 12, forecastLen: steps, topK: 3);
            forecasts = BlendForecast(forecasts, analogShape, fullRain, rainHistLen, reservoirId);

            return forecasts;
        }

        /// <summary>
        /// 3-point moving average smoothing để làm mượt forecast giữa các horizon riêng biệt.
        /// </summary>
        private static List<double> SmoothForecast(List<double> forecasts)
        {
            if (forecasts == null || forecasts.Count < 3) return forecasts;
            var smoothed = new List<double>(forecasts);
            for (int i = 1; i < forecasts.Count - 1; i++)
                smoothed[i] = (forecasts[i - 1] + forecasts[i] + forecasts[i + 1]) / 3.0;
            return smoothed;
        }

        /// <summary>
        /// Backtest Direct model — rolling forecast, dùng 6 model direct tại mỗi thời điểm.
        /// </summary>
        public static BacktestResult BacktestFloodDirect(DirectForecastModel directModel,
            List<double> fullFlow, List<double> fullRain, int forecastSteps = 6,
            Action<int, int> onProgress = null, int reservoirId = 0,
            DateTime? startTime = null)
        {
            var result = new BacktestResult();
            int n = fullFlow.Count;

            int maxLag = 0, maxP = 0;
            foreach (var m in directModel.Models)
            {
                if (m == null) continue;
                if (m.BestLag > maxLag) maxLag = m.BestLag;
                if (m.BestP > maxP) maxP = m.BestP;
            }
            int warmup = Math.Max(72, maxP + maxLag + 24);

            if (n < warmup + forecastSteps + 1)
                throw new Exception($"Dữ liệu quá ngắn ({n}h). Cần ít nhất {warmup + forecastSteps + 1}h.");

            var forecastsAt = new Dictionary<int, double[]>();
            int totalSteps = n - warmup - forecastSteps;
            int step = 0;

            for (int t = warmup; t < n - forecastSteps; t++)
            {
                var flowSlice = fullFlow.Take(t + 1).ToList();
                var rainSlice = fullRain.Take(t + 1).ToList();
                var rainFuture = fullRain.Skip(t + 1).Take(forecastSteps).ToList();
                while (rainFuture.Count < forecastSteps) rainFuture.Add(0);

                var fc = ForecastWithDirectModel(directModel, flowSlice, rainSlice, rainFuture, forecastSteps, reservoirId);

                if (fc != null && fc.Count == forecastSteps)
                    forecastsAt[t] = fc.ToArray();

                step++;
                if (step % 100 == 0) onProgress?.Invoke(step, totalSteps);
            }

            var pairs1h = new List<(double obs, double sim)>();
            var pairs3h = new List<(double obs, double sim)>();
            var pairs6h = new List<(double obs, double sim)>();

            var rows = new List<BacktestRow>();
            for (int t = warmup; t < n; t++)
            {
                var row = new BacktestRow
                {
                    Actual = fullFlow[t],
                    Time = startTime.HasValue ? startTime.Value.AddHours(t) : default
                };

                if (forecastsAt.ContainsKey(t - 1))
                {
                    row.Forecast1h = forecastsAt[t - 1][0];
                    pairs1h.Add((fullFlow[t], forecastsAt[t - 1][0]));
                }
                if (forecastsAt.ContainsKey(t - 3) && forecastsAt[t - 3].Length >= 3)
                {
                    row.Forecast3h = forecastsAt[t - 3][2];
                    pairs3h.Add((fullFlow[t], forecastsAt[t - 3][2]));
                }
                if (forecastsAt.ContainsKey(t - 6) && forecastsAt[t - 6].Length >= 6)
                {
                    row.Forecast6h = forecastsAt[t - 6][5];
                    pairs6h.Add((fullFlow[t], forecastsAt[t - 6][5]));
                }

                rows.Add(row);
            }

            result.Rows = rows;
            result.TotalSteps = forecastsAt.Count;
            result.ForecastsAtIndex = forecastsAt;
            (result.RMSE_1h, result.MAE_1h, result.NSE_1h) = CalcMetrics(pairs1h);
            (result.RMSE_3h, result.MAE_3h, result.NSE_3h) = CalcMetrics(pairs3h);
            (result.RMSE_6h, result.MAE_6h, result.NSE_6h) = CalcMetrics(pairs6h);

            var peakRow = rows.OrderByDescending(r => r.Actual).FirstOrDefault();
            if (peakRow != null) { result.PeakActual = peakRow.Actual; result.PeakActualTime = peakRow.Time; }

            var peakFcRow = rows.Where(r => r.Forecast1h.HasValue)
                                .OrderByDescending(r => r.Forecast1h.Value).FirstOrDefault();
            if (peakFcRow != null)
            {
                result.PeakForecast1h = peakFcRow.Forecast1h.Value;
                result.PeakForecastTime1h = peakFcRow.Time;
            }
            result.PeakError = Math.Abs(result.PeakActual - result.PeakForecast1h);
            result.PeakTimingErrorHours = startTime.HasValue
                ? Math.Abs((result.PeakActualTime - result.PeakForecastTime1h).TotalHours)
                : 0;

            return result;
        }

        // ===== END DIRECT FORECASTING =====

        private static double[] TrainOLS_NoRain(List<double> diffFlow, int p)
        {
            int n = diffFlow.Count;
            int trainLen = n - p;
            if (trainLen <= 10) return null;

            // Matrix: [ΔQ(t-1), ..., ΔQ(t-p), 1]  — KHÔNG có cột mưa
            double[,] X = new double[trainLen, p + 1];
            double[] Y = new double[trainLen];

            for (int i = 0; i < trainLen; i++)
            {
                int currentIdx = i + p;
                for (int k = 0; k < p; k++)
                    X[i, k] = diffFlow[currentIdx - 1 - k];
                X[i, p] = 1.0; // intercept
                Y[i] = diffFlow[currentIdx];
            }
            return SolveOLS(X, Y);
        }

        private static (double rmse, double mae, double nse) EvaluateModel_NoRain(
            double[] coeffs, int p, List<double> prevFlow, List<double> prevDiff, List<double> evalFlow)
        {
            var lastDiffs = new List<double>();
            for (int k = 0; k < p; k++)
            {
                if (prevDiff.Count - 1 - k >= 0) lastDiffs.Add(prevDiff[prevDiff.Count - 1 - k]);
                else lastDiffs.Add(0);
            }

            double currentVal = prevFlow.Last();
            double sumSqError = 0, sumAbsError = 0;
            double meanObs = evalFlow.Average();
            double sumSqObs = 0;
            int count = 0;

            for (int i = 0; i < evalFlow.Count - 1; i++)
            {
                double nextDiff = 0;
                for (int k = 0; k < p; k++)
                    nextDiff += coeffs[k] * lastDiffs[k];
                nextDiff += coeffs[p]; // intercept (không có rain term)

                currentVal += nextDiff;
                if (currentVal < 0) currentVal = 0;

                double actual = evalFlow[i + 1];
                double error = actual - currentVal;
                sumSqError += error * error;
                sumAbsError += Math.Abs(error);
                sumSqObs += (actual - meanObs) * (actual - meanObs);
                count++;

                double actualDiff = evalFlow[i + 1] - evalFlow[i];
                lastDiffs.Insert(0, actualDiff);
                lastDiffs.RemoveAt(lastDiffs.Count - 1);
                currentVal = evalFlow[i + 1];
            }

            if (count == 0) return (double.NaN, double.NaN, double.NaN);
            return (Math.Sqrt(sumSqError / count), sumAbsError / count,
                    sumSqObs > 0 ? 1.0 - sumSqError / sumSqObs : double.NaN);
        }

        private static (double rmse, double mae, double nse) EvaluateModelInSample_NoRain(
            double[] coeffs, int p, List<double> flow, List<double> diffFlow)
        {
            int n = diffFlow.Count;
            int startIdx = p;
            if (startIdx >= n) return (double.NaN, double.NaN, double.NaN);

            double sumSqError = 0, sumAbsError = 0;
            double meanObs = flow.Average();
            double sumSqObs = 0;
            int count = 0;

            for (int i = startIdx; i < n; i++)
            {
                double nextDiff = 0;
                for (int k = 0; k < p; k++)
                    nextDiff += coeffs[k] * diffFlow[i - 1 - k];
                nextDiff += coeffs[p];

                double predicted = flow[i] + nextDiff;
                if (predicted < 0) predicted = 0;
                double actual = flow[i + 1 < flow.Count ? i + 1 : i];
                double error = actual - predicted;
                sumSqError += error * error;
                sumAbsError += Math.Abs(error);
                sumSqObs += (actual - meanObs) * (actual - meanObs);
                count++;
            }

            if (count == 0) return (double.NaN, double.NaN, double.NaN);
            return (Math.Sqrt(sumSqError / count), sumAbsError / count,
                    sumSqObs > 0 ? 1.0 - sumSqError / sumSqObs : double.NaN);
        }

        /// <summary>
        /// Dự báo ARIMA (không mưa) với model đã train.
        /// Coefficients: [a1..ap, intercept] — KHÔNG có hệ số mưa.
        /// </summary>
        public static List<double> ForecastWithTrainedModel_NoRain(ArimaxTrainResult model,
            List<double> recentFlow, int steps)
        {
            int p = model.BestP;
            var coeffs = model.Coefficients;
            if (coeffs == null || recentFlow.Count < p + 2) return null;

            var cleanFlow = recentFlow.Select(x => x < 0 ? 0 : x).ToList();
            var diffFlow = new List<double>();
            for (int i = 1; i < cleanFlow.Count; i++)
                diffFlow.Add(cleanFlow[i] - cleanFlow[i - 1]);

            var lastDiffs = new List<double>();
            for (int k = 0; k < p; k++)
            {
                if (diffFlow.Count - 1 - k >= 0) lastDiffs.Add(diffFlow[diffFlow.Count - 1 - k]);
                else lastDiffs.Add(0);
            }

            double currentVal = cleanFlow.Last();
            var forecasts = new List<double>();

            for (int i = 0; i < steps; i++)
            {
                double nextDiff = 0;
                for (int k = 0; k < p; k++)
                    nextDiff += coeffs[k] * lastDiffs[k];
                nextDiff += coeffs[p]; // intercept only

                currentVal += nextDiff;
                if (currentVal < 0) currentVal = 0;
                forecasts.Add(currentVal);

                lastDiffs.Insert(0, nextDiff);
                lastDiffs.RemoveAt(lastDiffs.Count - 1);
            }
            return forecasts;
        }

        /// <summary>
        /// Backtest ARIMA (không mưa) — train model riêng KHÔNG có mưa, rồi backtest.
        /// </summary>
        public static BacktestResult BacktestARIMA_NoRain(ArimaxTrainResult arimaModel,
            List<double> fullFlow, int forecastSteps = 6, Action<int, int> onProgress = null)
        {
            var result = new BacktestResult();
            int n = fullFlow.Count;
            int warmup = Math.Max(72, arimaModel.BestP + 24);

            if (n < warmup + forecastSteps + 1)
                throw new Exception($"Dữ liệu quá ngắn ({n}h).");

            var forecastsAt = new Dictionary<int, double[]>();
            int totalSteps = n - warmup - forecastSteps;
            int step = 0;

            for (int t = warmup; t < n - forecastSteps; t++)
            {
                var flowSlice = fullFlow.Take(t + 1).ToList();
                var fc = ForecastWithTrainedModel_NoRain(arimaModel, flowSlice, forecastSteps);
                if (fc != null && fc.Count == forecastSteps)
                    forecastsAt[t] = fc.ToArray();

                step++;
                if (step % 100 == 0) onProgress?.Invoke(step, totalSteps);
            }

            var pairs1h = new List<(double obs, double sim)>();
            var pairs3h = new List<(double obs, double sim)>();
            var pairs6h = new List<(double obs, double sim)>();
            var rows = new List<BacktestRow>();

            for (int t = warmup; t < n; t++)
            {
                var row = new BacktestRow { Actual = fullFlow[t] };
                if (forecastsAt.ContainsKey(t - 1)) { row.Forecast1h = forecastsAt[t - 1][0]; pairs1h.Add((fullFlow[t], forecastsAt[t - 1][0])); }
                if (forecastsAt.ContainsKey(t - 3) && forecastsAt[t - 3].Length >= 3) { row.Forecast3h = forecastsAt[t - 3][2]; pairs3h.Add((fullFlow[t], forecastsAt[t - 3][2])); }
                if (forecastsAt.ContainsKey(t - 6) && forecastsAt[t - 6].Length >= 6) { row.Forecast6h = forecastsAt[t - 6][5]; pairs6h.Add((fullFlow[t], forecastsAt[t - 6][5])); }
                rows.Add(row);
            }

            result.Rows = rows;
            result.TotalSteps = forecastsAt.Count;
            (result.RMSE_1h, result.MAE_1h, result.NSE_1h) = CalcMetrics(pairs1h);
            (result.RMSE_3h, result.MAE_3h, result.NSE_3h) = CalcMetrics(pairs3h);
            (result.RMSE_6h, result.MAE_6h, result.NSE_6h) = CalcMetrics(pairs6h);
            return result;
        }

        /// <summary>
        /// Backtest Naive (persistence) — dự báo = giá trị hiện tại.
        /// Benchmark đơn giản nhất để so sánh.
        /// </summary>
        public static BacktestResult BacktestNaive(List<double> fullFlow, int forecastSteps = 6)
        {
            var result = new BacktestResult();
            int n = fullFlow.Count;
            int warmup = 72;

            var pairs1h = new List<(double obs, double sim)>();
            var pairs3h = new List<(double obs, double sim)>();
            var pairs6h = new List<(double obs, double sim)>();
            var rows = new List<BacktestRow>();

            for (int t = warmup; t < n; t++)
            {
                var row = new BacktestRow { Actual = fullFlow[t] };

                // Naive 1h: Q̂(t) = Q(t-1)
                if (t >= 1) { row.Forecast1h = fullFlow[t - 1]; pairs1h.Add((fullFlow[t], fullFlow[t - 1])); }
                // Naive 3h: Q̂(t) = Q(t-3)
                if (t >= 3) { row.Forecast3h = fullFlow[t - 3]; pairs3h.Add((fullFlow[t], fullFlow[t - 3])); }
                // Naive 6h: Q̂(t) = Q(t-6)
                if (t >= 6) { row.Forecast6h = fullFlow[t - 6]; pairs6h.Add((fullFlow[t], fullFlow[t - 6])); }

                rows.Add(row);
            }

            result.Rows = rows;
            result.TotalSteps = rows.Count;
            (result.RMSE_1h, result.MAE_1h, result.NSE_1h) = CalcMetrics(pairs1h);
            (result.RMSE_3h, result.MAE_3h, result.NSE_3h) = CalcMetrics(pairs3h);
            (result.RMSE_6h, result.MAE_6h, result.NSE_6h) = CalcMetrics(pairs6h);
            return result;
        }

        public static (double rmse, double mae, double nse) CalcMetrics(List<(double obs, double sim)> pairs)
        {
            // Gap-aware: chỉ tính trên cặp có cả obs & sim là số thật (bỏ giờ khuyết).
            var valid = pairs.Where(p => !double.IsNaN(p.obs) && !double.IsNaN(p.sim)).ToList();
            if (valid.Count < 2) return (double.NaN, double.NaN, double.NaN);
            double meanObs = valid.Average(p => p.obs);
            double sumSqError = valid.Sum(p => (p.obs - p.sim) * (p.obs - p.sim));
            double sumAbsError = valid.Sum(p => Math.Abs(p.obs - p.sim));
            double sumSqObs = valid.Sum(p => (p.obs - meanObs) * (p.obs - meanObs));

            double rmse = Math.Sqrt(sumSqError / valid.Count);
            double mae = sumAbsError / valid.Count;
            double nse = sumSqObs > 0 ? 1.0 - sumSqError / sumSqObs : double.NaN;
            return (rmse, mae, nse);
        }

        /// <summary>
        /// Diebold-Mariano test: kiểm tra model1 có tốt hơn model2 có ý nghĩa thống kê không.
        /// horizon: 1, 3, hoặc 6.
        /// Returns (DM statistic, p-value). p &lt; 0.05 → model1 tốt hơn có ý nghĩa.
        /// </summary>
        public static (double dmStat, double pValue) DieboldMarianoTest(
            BacktestResult model1, BacktestResult model2, int horizon)
        {
            var rows1 = model1.Rows;
            var rows2 = model2.Rows;
            int count = Math.Min(rows1.Count, rows2.Count);

            var dList = new List<double>();
            for (int i = 0; i < count; i++)
            {
                double? fc1 = null, fc2 = null;
                double obs = rows1[i].Actual;

                if (horizon == 1) { fc1 = rows1[i].Forecast1h; fc2 = rows2[i].Forecast1h; }
                else if (horizon == 3) { fc1 = rows1[i].Forecast3h; fc2 = rows2[i].Forecast3h; }
                else if (horizon == 6) { fc1 = rows1[i].Forecast6h; fc2 = rows2[i].Forecast6h; }

                if (!fc1.HasValue || !fc2.HasValue) continue;

                double e1 = obs - fc1.Value;
                double e2 = obs - fc2.Value;
                dList.Add(e2 * e2 - e1 * e1); // positive = model1 better
            }

            if (dList.Count < 30) return (double.NaN, double.NaN);

            double dMean = dList.Average();
            double dVar = dList.Sum(d => (d - dMean) * (d - dMean)) / (dList.Count - 1);
            if (dVar <= 0) return (double.NaN, double.NaN);

            double dmStat = dMean / Math.Sqrt(dVar / dList.Count);
            double pValue = 1.0 - NormalCDF(dmStat); // one-tailed: model1 better
            return (dmStat, pValue);
        }

        /// <summary>
        /// Approximation of standard normal CDF using Abramowitz & Stegun formula.
        /// </summary>
        private static double NormalCDF(double x)
        {
            if (x < -8) return 0;
            if (x > 8) return 1;
            double t = 1.0 / (1.0 + 0.2316419 * Math.Abs(x));
            double d = 0.3989422804014327; // 1/sqrt(2*pi)
            double p = d * Math.Exp(-0.5 * x * x) *
                (t * (0.319381530 + t * (-0.356563782 + t * (1.781477937 + t * (-1.821255978 + t * 1.330274429)))));
            return x >= 0 ? 1.0 - p : p;
        }

        /// <summary>
        /// Huấn luyện ARIMAX với chia dữ liệu 60% Train / 20% Validation / 20% Test.
        /// </summary>
        public static ArimaxTrainResult TrainARIMAX(List<double> flowHistory, List<double> rainHistory,
            double trainRatio = 0.6, double valRatio = 0.2, double testRatio = 0.2)
        {
            var result = new ArimaxTrainResult { TrainedAt = DateTime.Now };

            var cleanFlow = flowHistory.Select(x => x < 0 ? 0 : x).ToList();
            int n = cleanFlow.Count;
            result.TotalSamples = n;

            if (n < 100) throw new Exception($"Dữ liệu quá ít ({n} mẫu). Cần ít nhất 100 mẫu.");

            // Sai phân
            var diffFlow = new List<double>();
            for (int i = 1; i < cleanFlow.Count; i++)
                diffFlow.Add(cleanFlow[i] - cleanFlow[i - 1]);

            // Chia dữ liệu 60/20/20 theo thứ tự thời gian
            int trainEnd = (int)(n * trainRatio);
            int valEnd = (int)(n * (trainRatio + valRatio));

            var trainFlow = cleanFlow.Take(trainEnd).ToList();
            var valFlow = cleanFlow.Skip(trainEnd).Take(valEnd - trainEnd).ToList();
            var testFlow = cleanFlow.Skip(valEnd).ToList();

            var trainDiff = diffFlow.Take(trainEnd - 1).ToList();
            var valDiff = diffFlow.Skip(trainEnd - 1).Take(valEnd - trainEnd).ToList();
            var testDiff = diffFlow.Skip(valEnd - 1).ToList();

            var trainRain = rainHistory.Take(trainEnd).ToList();
            var valRain = rainHistory.Skip(trainEnd).Take(valEnd - trainEnd).ToList();
            var testRain = rainHistory.Skip(valEnd).ToList();

            result.TrainSamples = trainFlow.Count;
            result.ValSamples = valFlow.Count;
            result.TestSamples = testFlow.Count;

            // Tìm Best Lag trên tập Train
            // Giới hạn maxLag = 6 để đảm bảo mưa forecast có tác dụng trong horizon 6h
            int bestLag = FindBestLag(trainDiff, trainRain, maxLag: 6);

            // Grid Search Best P trên tập Validation (max p=4 khi có mưa để chống overfit)
            int bestP = 3;
            double bestValRMSE = double.MaxValue;

            for (int p = 3; p <= 4; p++)
            {
                try
                {
                    var coeffs = TrainOLS(trainDiff, trainRain, p, bestLag);
                    if (coeffs == null) continue;

                    var valMetrics = EvaluateModel(coeffs, p, bestLag,
                        trainFlow, trainDiff, valFlow, valRain, trainRain);

                    if (valMetrics.rmse < bestValRMSE)
                    {
                        bestValRMSE = valMetrics.rmse;
                        bestP = p;
                    }
                }
                catch { continue; }
            }

            result.BestLag = bestLag;
            result.BestP = bestP;

            // Train mô hình cuối cùng
            var finalCoeffs = TrainOLS(trainDiff, trainRain, bestP, bestLag);
            result.Coefficients = finalCoeffs;

            // Đánh giá trên cả 3 tập
            var trainMetrics = EvaluateModelInSample(finalCoeffs, bestP, bestLag, trainFlow, trainDiff, trainRain);
            result.TrainRMSE = trainMetrics.rmse;
            result.TrainMAE = trainMetrics.mae;
            result.TrainNSE = trainMetrics.nse;

            var valMetricsFinal = EvaluateModel(finalCoeffs, bestP, bestLag,
                trainFlow, trainDiff, valFlow, valRain, trainRain);
            result.ValRMSE = valMetricsFinal.rmse;
            result.ValMAE = valMetricsFinal.mae;
            result.ValNSE = valMetricsFinal.nse;

            var trainValFlow = cleanFlow.Take(valEnd).ToList();
            var trainValDiff = diffFlow.Take(valEnd - 1).ToList();
            var trainValRain = rainHistory.Take(valEnd).ToList();
            var testMetrics = EvaluateModel(finalCoeffs, bestP, bestLag,
                trainValFlow, trainValDiff, testFlow, testRain, trainValRain);
            result.TestRMSE = testMetrics.rmse;
            result.TestMAE = testMetrics.mae;
            result.TestNSE = testMetrics.nse;

            return result;
        }

        /// <summary>
        /// Dự báo sử dụng mô hình đã huấn luyện (pre-trained coefficients).
        /// </summary>
        public static List<double> ForecastWithTrainedModel(ArimaxTrainResult model,
            List<double> recentFlow, List<double> recentRain, List<double> rainForecast, int steps,
            int reservoirId = 0)
        {
            if (model?.Coefficients == null || recentFlow == null || recentFlow.Count < model.BestP + model.BestLag + 2)
                return ForecastARIMAX(recentFlow, recentRain, rainForecast, steps, reservoirId);

            int p = model.BestP;
            int bestLag = model.BestLag;
            var coeffs = model.Coefficients;

            // Backward compat: nếu model cũ chỉ có p+2 coeffs → dùng logic cũ
            bool hasAccumRain = coeffs.Length >= p + RAIN_COLS + 1;

            var cleanFlow = recentFlow.Select(x => x < 0 ? 0 : x).ToList();
            var diffFlow = new List<double>();
            for (int i = 1; i < cleanFlow.Count; i++)
                diffFlow.Add(cleanFlow[i] - cleanFlow[i - 1]);

            int nd = diffFlow.Count;
            var lastDiffs = new List<double>();
            for (int k = 0; k < p; k++)
            {
                if (nd - 1 - k >= 0) lastDiffs.Add(diffFlow[nd - 1 - k]);
                else lastDiffs.Add(0);
            }

            // Nối mưa lịch sử + dự báo thành 1 chuỗi liên tục
            var fullRain = new List<double>(recentRain ?? new List<double>());
            fullRain.AddRange(rainForecast ?? new List<double>());
            int rainHistLen = recentRain?.Count ?? 0;

            double currentVal = cleanFlow.Last();
            var forecasts = new List<double>();

            for (int i = 0; i < steps; i++)
            {
                // Vị trí mưa trong fullRain: rainHistLen + i - bestLag
                // (tại thời điểm forecast i+1, cần mưa ở thời điểm đó - bestLag)
                int rainIdx = rainHistLen - bestLag + i;
                double rainfallInput = (rainIdx >= 0 && rainIdx < fullRain.Count) ? fullRain[rainIdx] : 0;

                double nextDiff = 0;
                for (int k = 0; k < p; k++)
                    nextDiff += coeffs[k] * lastDiffs[k];

                if (hasAccumRain)
                {
                    nextDiff += CalcRainContribution(coeffs, p, rainfallInput, fullRain, rainIdx);
                    nextDiff += coeffs[p + RAIN_COLS]; // intercept
                }
                else
                {
                    // Model cũ: chỉ 1 rain + intercept
                    nextDiff += coeffs[p] * rainfallInput;
                    nextDiff += coeffs[p + 1];
                }

                currentVal += nextDiff;
                if (currentVal < 0) currentVal = 0;
                forecasts.Add(currentVal);

                lastDiffs.Insert(0, nextDiff);
                lastDiffs.RemoveAt(lastDiffs.Count - 1);
            }

            // Điều chỉnh đỉnh lũ (rule-based)
            forecasts = ApplyFloodPeakBoost(forecasts, fullRain, rainHistLen, reservoirId);

            // Analog shape matching: blend với pattern lịch sử khi không phải lũ
            var analogShape = FindAnalogShape(cleanFlow, queryLen: 12, forecastLen: steps, topK: 3);
            forecasts = BlendForecast(forecasts, analogShape, fullRain, rainHistLen, reservoirId);

            return forecasts;
        }

        // --- FLOOD PEAK BOOST (Rule-based) ---
        // Ngưỡng mưa 24h cho từng hồ (mm) — dựa trên phân tích dữ liệu 2022-2025
        private static readonly Dictionary<int, double> FloodRainThreshold = new Dictionary<int, double>
        {
            { 1, 150 },   // A Vương (basin 682 km²)
            { 2, 250 },   // Đak Mi 4 (basin 1125 km²)
            { 3, 180 },   // Sông Bung 4 (basin 1448 km²)
            { 4, 220 },   // Sông Tranh 2 (basin 1100 km²)
        };

        /// <summary>
        /// Rule-based: Khi mưa 24h > ngưỡng hồ VÀ 3 ngày trước mưa đều > 20mm/ngày
        /// → boost dự báo lên để bắt đỉnh lũ tốt hơn.
        /// </summary>
        private static List<double> ApplyFloodPeakBoost(List<double> forecasts,
            List<double> fullRain, int rainHistLen, int reservoirId)
        {
            if (fullRain == null || rainHistLen < 96) return forecasts; // Cần ít nhất 96h (4 ngày) mưa
            if (!FloodRainThreshold.ContainsKey(reservoirId)) return forecasts;

            double threshold = FloodRainThreshold[reservoirId];

            // Tính mưa 24h gần nhất
            double rain24h = SumRain(fullRain, rainHistLen - 1, 24);

            if (rain24h < threshold) return forecasts;

            // Kiểm tra tổng mưa 3 ngày trước > 80mm
            double rain3days = SumRain(fullRain, rainHistLen - 1 - 24, 72); // 72h trước (ngày -1 đến -3)
            if (rain3days < 80) return forecasts;

            // Tính hệ số boost: mưa càng vượt ngưỡng → boost càng nhiều, tối đa 20%
            double boostBase = Math.Min((rain24h - threshold) / (threshold * 2), 0.20);

            // Boost mạnh ở bước gần (1h=0.7) → giảm dần ở bước xa (6h=0.5) → dự báo đỉnh sớm hơn
            var boosted = new List<double>();
            int steps = forecasts.Count;
            for (int i = 0; i < steps; i++)
            {
                double horizonFactor = 0.3 - 0.1 * (double)i / steps;
                double boost = 1.0 + boostBase * horizonFactor;
                boosted.Add(forecasts[i] * boost);
            }

            return boosted;
        }

        // --- ANALOG SHAPE MATCHING ---
        // Tìm đoạn lịch sử có hình dáng giống 12h gần nhất, lấy 6h tiếp sau làm "shape"
        // để blend với ARIMAX khi dòng chảy bình thường (không áp dụng khi có lũ lớn).
        private static List<double> FindAnalogShape(List<double> flowHistory, int queryLen, int forecastLen, int topK)
        {
            if (flowHistory == null || flowHistory.Count < queryLen + forecastLen + 24)
                return null;

            int n = flowHistory.Count;
            // Query = queryLen giờ gần nhất
            var query = new double[queryLen];
            for (int i = 0; i < queryLen; i++)
                query[i] = flowHistory[n - queryLen + i];

            // Gap-aware: nếu window gần nhất có giờ khuyết (NaN) → bỏ analog (không blend trên dữ liệu thiếu).
            if (Array.Exists(query, double.IsNaN)) return null;

            double qMean = query.Average();
            double qStd = Math.Sqrt(query.Select(x => (x - qMean) * (x - qMean)).Sum() / queryLen);
            if (qStd < 1e-6) return null; // dòng chảy quá phẳng → skip

            // Biên độ dao động tương đối quá nhỏ (< 5% qMean) → dòng chảy ổn định, skip analog
            if (qMean > 0 && qStd / qMean < 0.05) return null;

            var qNorm = query.Select(x => (x - qMean) / qStd).ToArray();

            // Quét lịch sử tìm đoạn tương tự (trừ đoạn query hiện tại)
            var candidates = new List<(int idx, double dist, double mean, double std)>();
            int searchEnd = n - queryLen - forecastLen - 1;
            // Bỏ qua 24h cuối để không match chính nó
            int skipRecent = queryLen + forecastLen;

            for (int i = 0; i < searchEnd - skipRecent; i++)
            {
                // Gap-aware: bỏ segment chứa giờ khuyết (cả phần query lẫn phần forecast phía sau).
                bool segHasNaN = false;
                for (int k = 0; k < queryLen + forecastLen; k++)
                    if (double.IsNaN(flowHistory[i + k])) { segHasNaN = true; break; }
                if (segHasNaN) continue;

                double sMean = 0;
                for (int k = 0; k < queryLen; k++) sMean += flowHistory[i + k];
                sMean /= queryLen;

                // LỌC 1: Chỉ match segment có qMean gần nhau (±50%)
                // Tránh match flow 30 m³/s với flood 3000 m³/s
                if (qMean > 10 && (sMean < qMean * 0.5 || sMean > qMean * 1.5)) continue;

                double sVar = 0;
                for (int k = 0; k < queryLen; k++)
                {
                    double d = flowHistory[i + k] - sMean;
                    sVar += d * d;
                }
                double sStd = Math.Sqrt(sVar / queryLen);
                if (sStd < 1e-6) continue;

                // Euclidean distance trên chuỗi đã chuẩn hóa
                double dist = 0;
                for (int k = 0; k < queryLen; k++)
                {
                    double sn = (flowHistory[i + k] - sMean) / sStd;
                    double diff = qNorm[k] - sn;
                    dist += diff * diff;
                }
                dist = Math.Sqrt(dist);
                candidates.Add((i, dist, sMean, sStd));
            }

            if (candidates.Count == 0) return null;

            // Lấy topK analog gần nhất
            var top = candidates.OrderBy(c => c.dist).Take(topK).ToList();

            // Nếu analog tốt nhất vẫn quá xa → skip
            double avgNormStd = qNorm.Select(x => Math.Abs(x)).Average() + 1;
            if (top[0].dist > queryLen * avgNormStd * 0.8) return null;

            // Trung bình có trọng số (1/dist) các đoạn 6h tiếp sau, scale về mức hiện tại
            var shape = new double[forecastLen];
            double wSum = 0;
            foreach (var c in top)
            {
                double w = 1.0 / (c.dist + 1e-6);
                wSum += w;
                for (int k = 0; k < forecastLen; k++)
                {
                    // Lấy giá trị đã chuẩn hóa theo segment rồi re-scale theo query
                    double normVal = (flowHistory[c.idx + queryLen + k] - c.mean) / c.std;
                    double scaled = normVal * qStd + qMean;
                    shape[k] += w * scaled;
                }
            }
            for (int k = 0; k < forecastLen; k++) shape[k] /= wSum;

            // Smooth transition: ép giờ đầu gần với giá trị hiện tại để không có "bước nhảy"
            double current = flowHistory[n - 1];
            double gap = current - shape[0];
            for (int k = 0; k < forecastLen; k++)
            {
                double decay = 1.0 - (double)k / forecastLen;
                shape[k] += gap * decay;
            }

            // LỌC 2: Clamp shape — không cho lệch quá ±50% so với giá trị hiện tại
            // Tránh analog gây spike giả nhưng vẫn cho phép shape biến động đủ
            double clampLow = current * 0.5;
            double clampHigh = current * 1.5;
            if (current < 10) { clampLow = 0; clampHigh = current + 30; } // Nếu flow rất nhỏ, dùng absolute
            for (int k = 0; k < forecastLen; k++)
            {
                if (shape[k] < clampLow) shape[k] = clampLow;
                if (shape[k] > clampHigh) shape[k] = clampHigh;
                if (shape[k] < 0) shape[k] = 0;
            }

            return shape.ToList();
        }

        /// <summary>
        /// Blend forecast ARIMAX với shape Analog có điều kiện.
        /// - Nếu đang lũ (mưa 24h > 70% ngưỡng lũ) → 100% ARIMAX, bỏ qua Analog
        /// - Bình thường → 70% ARIMAX + 30% Analog, weight analog giảm dần theo horizon
        /// </summary>
        private static List<double> BlendForecast(List<double> arimaxForecast, List<double> analogShape,
            List<double> fullRain, int rainHistLen, int reservoirId)
        {
            if (analogShape == null || analogShape.Count != arimaxForecast.Count)
                return arimaxForecast;

            // Nếu đang lũ → dùng 100% ARIMAX (bảo toàn logic Flood Peak Boost)
            if (fullRain != null && rainHistLen >= 24 && FloodRainThreshold.ContainsKey(reservoirId))
            {
                double rain24h = SumRain(fullRain, rainHistLen - 1, 24);
                double floodGate = FloodRainThreshold[reservoirId] * 0.7;
                if (rain24h > floodGate) return arimaxForecast;
            }

            var blended = new List<double>();
            int steps = arimaxForecast.Count;
            for (int i = 0; i < steps; i++)
            {
                // Analog weight: 0.30 → 0.20 giảm dần theo horizon
                double wAnalog = 0.30 - 0.10 * (double)i / steps;
                double wArimax = 1.0 - wAnalog;
                blended.Add(wArimax * arimaxForecast[i] + wAnalog * analogShape[i]);
            }
            return blended;
        }

        // Số cột mưa bổ sung: Rain tức thời + tích lũy 6h, 12h, 24h = 4 cột
        private const int RAIN_COLS = 4;

        /// <summary>
        /// Tính tổng mưa tích lũy từ endIdx ngược lại hours giờ
        /// </summary>
        private static double SumRain(List<double> rain, int endIdx, int hours)
        {
            double sum = 0;
            for (int h = 0; h < hours; h++)
            {
                int idx = endIdx - h;
                if (idx >= 0 && idx < rain.Count) sum += rain[idx];
            }
            return sum;
        }

        /// <summary>
        /// Điền 4 cột mưa vào hàng của OLS matrix: Rain tức thời + tích lũy 6h, 12h, 24h
        /// </summary>
        private static void FillRainColumns(double[,] X, int row, int colStart, List<double> rain, int rainIdx)
        {
            // Non-overlapping windows: [0-1h], [1-6h], [6-12h], [12-24h]
            // Tránh multicollinearity do cửa sổ chồng lấn
            X[row, colStart] = (rainIdx >= 0 && rainIdx < rain.Count) ? rain[rainIdx] : 0;           // Tức thời (1h)
            X[row, colStart + 1] = SumRain(rain, rainIdx - 1, 5);    // 1h-6h trước (5h)
            X[row, colStart + 2] = SumRain(rain, rainIdx - 6, 6);    // 6h-12h trước (6h)
            X[row, colStart + 3] = SumRain(rain, rainIdx - 12, 12);  // 12h-24h trước (12h)
        }

        // Overload điền 4 cột mưa vào 1 hàng dạng double[] (dùng cho gap-aware training).
        private static void FillRainColumns(double[] x, int colStart, List<double> rain, int rainIdx)
        {
            x[colStart] = (rainIdx >= 0 && rainIdx < rain.Count) ? rain[rainIdx] : 0;
            x[colStart + 1] = SumRain(rain, rainIdx - 1, 5);
            x[colStart + 2] = SumRain(rain, rainIdx - 6, 6);
            x[colStart + 3] = SumRain(rain, rainIdx - 12, 12);
        }

        /// <summary>
        /// Tính nextDiff contribution từ 4 biến mưa: tức thời + tích lũy 6h, 12h, 24h
        /// </summary>
        private static double CalcRainContribution(double[] coeffs, int p, double rainInput, List<double> fullRain, int rainIdx)
        {
            // Non-overlapping windows (nhất quán với FillRainColumns)
            double contrib = coeffs[p] * rainInput;                           // Tức thời (1h)
            contrib += coeffs[p + 1] * SumRain(fullRain, rainIdx - 1, 5);    // 1h-6h trước
            contrib += coeffs[p + 2] * SumRain(fullRain, rainIdx - 6, 6);    // 6h-12h trước
            contrib += coeffs[p + 3] * SumRain(fullRain, rainIdx - 12, 12);  // 12h-24h trước
            return contrib;
        }

        private static double[] TrainOLS(List<double> diffFlow, List<double> rainHistory, int p, int bestLag, double lambda = -1)
        {
            int n = diffFlow.Count;
            int trainLen = n - p - bestLag;
            if (trainLen <= 10) return null;

            // p AR + 4 rain (tức thời + 6h + 12h + 24h) + 1 intercept
            int cols = p + RAIN_COLS + 1;
            double[,] X = new double[trainLen, cols];
            double[] Y = new double[trainLen];

            for (int i = 0; i < trainLen; i++)
            {
                int currentIdx = i + p + bestLag;
                for (int k = 0; k < p; k++)
                    X[i, k] = diffFlow[currentIdx - 1 - k];

                int rainIdx = currentIdx - bestLag;
                FillRainColumns(X, i, p, rainHistory, rainIdx);
                X[i, p + RAIN_COLS] = 1.0; // intercept
                Y[i] = diffFlow[currentIdx];
            }

            // Auto-tune lambda nếu không chỉ định
            if (lambda < 0)
                lambda = AutoTuneLambda(X, Y);

            return SolveOLS(X, Y, lambda);
        }

        /// <summary>
        /// Grid search Ridge lambda trên 80/20 split nội bộ.
        /// </summary>
        private static double AutoTuneLambda(double[,] X, double[] Y)
        {
            int rows = X.GetLength(0);
            int cols = X.GetLength(1);
            int trainSize = (int)(rows * 0.8);
            int valSize = rows - trainSize;
            if (valSize < 5) return 0.01; // fallback

            double[,] Xtrain = new double[trainSize, cols];
            double[] Ytrain = new double[trainSize];
            double[,] Xval = new double[valSize, cols];
            double[] Yval = new double[valSize];

            for (int i = 0; i < trainSize; i++)
            {
                for (int j = 0; j < cols; j++) Xtrain[i, j] = X[i, j];
                Ytrain[i] = Y[i];
            }
            for (int i = 0; i < valSize; i++)
            {
                for (int j = 0; j < cols; j++) Xval[i, j] = X[trainSize + i, j];
                Yval[i] = Y[trainSize + i];
            }

            double[] lambdas = { 0.001, 0.01, 0.1, 1.0, 10.0 };
            double bestLambda = 0.01;
            double bestRMSE = double.MaxValue;

            foreach (var lam in lambdas)
            {
                try
                {
                    var coeffs = SolveOLS(Xtrain, Ytrain, lam);
                    double sse = 0;
                    for (int i = 0; i < valSize; i++)
                    {
                        double pred = 0;
                        for (int j = 0; j < cols; j++) pred += Xval[i, j] * coeffs[j];
                        double err = Yval[i] - pred;
                        sse += err * err;
                    }
                    double rmse = Math.Sqrt(sse / valSize);
                    if (rmse < bestRMSE)
                    {
                        bestRMSE = rmse;
                        bestLambda = lam;
                    }
                }
                catch { }
            }
            return bestLambda;
        }

        private static (double rmse, double mae, double nse) EvaluateModel(
            double[] coeffs, int p, int bestLag,
            List<double> prevFlow, List<double> prevDiff,
            List<double> evalFlow, List<double> evalRain, List<double> prevRain)
        {
            var lastDiffs = new List<double>();
            for (int k = 0; k < p; k++)
            {
                if (prevDiff.Count - 1 - k >= 0) lastDiffs.Add(prevDiff[prevDiff.Count - 1 - k]);
                else lastDiffs.Add(0);
            }

            double currentVal = prevFlow.Last();
            double sumSqError = 0, sumAbsError = 0;
            double meanObs = evalFlow.Average();
            double sumSqObs = 0;
            int count = 0;

            var fullRain = new List<double>(prevRain);
            fullRain.AddRange(evalRain);
            int rainOffset = prevRain.Count;

            for (int i = 0; i < evalFlow.Count - 1; i++)
            {
                int rainIdx = rainOffset + i - bestLag;
                double rainfallInput = (rainIdx >= 0 && rainIdx < fullRain.Count) ? fullRain[rainIdx] : 0;

                double nextDiff = 0;
                for (int k = 0; k < p; k++)
                    nextDiff += coeffs[k] * lastDiffs[k];
                nextDiff += CalcRainContribution(coeffs, p, rainfallInput, fullRain, rainIdx);
                nextDiff += coeffs[p + RAIN_COLS]; // intercept

                currentVal += nextDiff;
                if (currentVal < 0) currentVal = 0;

                double actual = evalFlow[i + 1];
                double error = actual - currentVal;
                sumSqError += error * error;
                sumAbsError += Math.Abs(error);
                sumSqObs += (actual - meanObs) * (actual - meanObs);
                count++;

                // Teacher forcing: dùng giá trị thực cho bước tiếp
                double actualDiff = evalFlow[i + 1] - evalFlow[i];
                lastDiffs.Insert(0, actualDiff);
                lastDiffs.RemoveAt(lastDiffs.Count - 1);
                currentVal = evalFlow[i + 1];
            }

            if (count == 0) return (double.NaN, double.NaN, double.NaN);

            double rmse = Math.Sqrt(sumSqError / count);
            double mae = sumAbsError / count;
            double nse = sumSqObs > 0 ? 1.0 - sumSqError / sumSqObs : double.NaN;
            return (rmse, mae, nse);
        }

        private static (double rmse, double mae, double nse) EvaluateModelInSample(
            double[] coeffs, int p, int bestLag,
            List<double> flow, List<double> diffFlow, List<double> rain)
        {
            int n = diffFlow.Count;
            int startIdx = p + bestLag;
            if (startIdx >= n) return (double.NaN, double.NaN, double.NaN);

            double sumSqError = 0, sumAbsError = 0;
            double meanObs = flow.Average();
            double sumSqObs = 0;
            int count = 0;

            for (int i = startIdx; i < n; i++)
            {
                double nextDiff = 0;
                for (int k = 0; k < p; k++)
                    nextDiff += coeffs[k] * diffFlow[i - 1 - k];

                int rainIdx = i - bestLag;
                double rainfallInput = (rainIdx >= 0 && rainIdx < rain.Count) ? rain[rainIdx] : 0;
                nextDiff += CalcRainContribution(coeffs, p, rainfallInput, rain, rainIdx);
                nextDiff += coeffs[p + RAIN_COLS]; // intercept

                double predicted = flow[i] + nextDiff;
                if (predicted < 0) predicted = 0;

                if (i + 1 < flow.Count)
                {
                    double actual = flow[i + 1];
                    double error = actual - predicted;
                    sumSqError += error * error;
                    sumAbsError += Math.Abs(error);
                    sumSqObs += (actual - meanObs) * (actual - meanObs);
                    count++;
                }
            }

            if (count == 0) return (double.NaN, double.NaN, double.NaN);

            double rmse = Math.Sqrt(sumSqError / count);
            double mae = sumAbsError / count;
            double nse = sumSqObs > 0 ? 1.0 - sumSqError / sumSqObs : double.NaN;
            return (rmse, mae, nse);
        }

        /// <summary>
        /// Dự báo ARIMAX với khả năng tự động tìm độ trễ mưa (Lag) tối ưu.
        /// Cải tiến: Tự động quét lag từ 1h đến 12h để tìm tương quan cao nhất.
        /// </summary>
        /// 
        public static List<double> ForecastFlowRainLake(List<double> flowHistory, List<double> rainLakeHistory, int steps)
        {
            // 1. Kiểm tra dữ liệu đầu vào
            if (flowHistory == null || flowHistory.Count == 0) return new List<double>();
            if (rainLakeHistory == null || rainLakeHistory.Count == 0)
            {
                // Nếu không có mưa, chạy Arima thuần túy (coi như mưa = 0)
                return ForecastARIMAX(flowHistory, new List<double>(), Enumerable.Repeat(0.0, steps).ToList(), steps);
            }

            // 2. Chuẩn bị dữ liệu Mưa Dự Báo (Future Rain)
            // Yêu cầu: "mưa dự báo = mưa hiện tại"
            // Lấy giá trị mưa cuối cùng trong lịch sử làm giá trị cho tương lai
            double currentRainValue = rainLakeHistory.Last();

            // Tạo list mưa dự báo (dài bằng số bước steps) với giá trị không đổi
            List<double> rainForecast = Enumerable.Repeat(currentRainValue, steps).ToList();

            // 3. Gọi hàm ARIMAX cốt lõi
            // Hàm này sẽ tự động tìm độ trễ (Lag) giữa dòng chảy và loại mưa này
            return ForecastARIMAX(flowHistory, rainLakeHistory, rainForecast, steps);
        }

        public static List<double> ForecastARIMAX(List<double> flowHistory, List<double> rainHistory, List<double> rainForecast, int steps,
            int reservoirId = 0)
        {
            try
            {
                // 1. Lọc nhiễu cơ bản (loại bỏ số âm)
                var cleanFlow = flowHistory.Select(x => x < 0 ? 0 : x).ToList();
                // Nếu dữ liệu quá ít, dùng exponential smoothing thay vì flat persistence
                if (cleanFlow.Count < 24) return ExponentialDecayForecast(cleanFlow, steps);

                // 2. Sai phân (Differencing) để khử xu thế, đưa về chuỗi dừng
                var diffFlow = new List<double>();
                for (int i = 1; i < cleanFlow.Count; i++)
                    diffFlow.Add(cleanFlow[i] - cleanFlow[i - 1]);

                // --- CẢI TIẾN 1: TỰ ĐỘNG TÌM ĐỘ TRỄ MƯA TỐI ƯU ---
                // Giới hạn maxLag = 6 để mưa forecast có tác dụng trong horizon 6h
                int bestLag = FindBestLag(diffFlow, rainHistory, maxLag: 6);

                // --- CẢI TIẾN 2: TỰ ĐỘNG TÌM BẬC AR TỐI ƯU (Auto-Tune p) ---
                // Sử dụng AICc để tìm p tốt nhất, max p=4 khi có mưa để chống overfit
                int p = FindBestP(cleanFlow, diffFlow, rainHistory, bestLag, minP: 3, maxP: 4);
                int n = diffFlow.Count;
                int trainLen = n - p - bestLag;

                if (trainLen <= 10) return ExponentialDecayForecast(cleanFlow, steps);

                // 3. Chuẩn bị ma trận huấn luyện (Matrix Construction)
                // p AR + 4 rain (tức thời + tích lũy 6h, 12h, 24h) + 1 intercept
                double[,] X = new double[trainLen, p + RAIN_COLS + 1];
                double[] Y = new double[trainLen];

                for (int i = 0; i < trainLen; i++)
                {
                    int currentIdx = i + p + bestLag;

                    for (int k = 0; k < p; k++)
                        X[i, k] = diffFlow[currentIdx - 1 - k];

                    int rainIdx = currentIdx - bestLag;
                    FillRainColumns(X, i, p, rainHistory, rainIdx);
                    X[i, p + RAIN_COLS] = 1.0; // intercept

                    Y[i] = diffFlow[currentIdx];
                }

                // 4. Tìm bộ tham số tối ưu (Coefficients) bằng OLS với auto-tune lambda
                double lambda = AutoTuneLambda(X, Y);
                var coeffs = SolveOLS(X, Y, lambda);

                // 5. Dự báo tương lai (Forecasting Loop)
                var forecasts = new List<double>();

                // Lấy các giá trị diff cuối cùng để làm đà dự báo
                var lastDiffs = new List<double>();
                for (int k = 0; k < p; k++)
                {
                    if (n - 1 - k >= 0) lastDiffs.Add(diffFlow[n - 1 - k]);
                    else lastDiffs.Add(0);
                }

                double currentVal = cleanFlow.Last();

                for (int i = 0; i < steps; i++)
                {
                    // Lấy mưa dự báo tương ứng với độ trễ
                    // Ví dụ: Dự báo giờ T+1, với lag=3, thì cần lấy mưa ở giờ T+1-3 = T-2 (đã xảy ra trong quá khứ)
                    // Hoặc mưa dự báo nếu thời gian cần lấy nằm trong tương lai

                    double rainfallInput = 0;
                    // Index cần thiết trong chuỗi mưa nối dài (History + Forecast)
                    // Tuy nhiên ở đây rainHistory và rainForecast tách riêng
                    // Logic đơn giản: Nếu cần mưa quá khứ -> lấy rainHistory. Nếu cần tương lai -> lấy rainForecast.

                    // Thời điểm tương lai đang xét là: (Hiện tại + i + 1)
                    // Thời điểm mưa tác động là: (Hiện tại + i + 1) - bestLag

                    // Khoảng cách từ hiện tại ngược về quá khứ
                    int timeShift = bestLag - (i + 1);

                    if (timeShift > 0)
                    {
                        // Cần lấy mưa trong quá khứ (cách đây timeShift giờ)
                        int histIdx = rainHistory.Count - 1 - timeShift;
                        if (histIdx >= 0 && histIdx < rainHistory.Count)
                            rainfallInput = rainHistory[histIdx];
                    }
                    else
                    {
                        // Cần lấy mưa trong tương lai (cách hiện tại |timeShift| giờ)
                        int futureIdx = Math.Abs(timeShift);
                        if (futureIdx < rainForecast.Count)
                            rainfallInput = rainForecast[futureIdx];
                    }

                    // Tính toán giá trị diff dự báo: Y = a1*Y(t-1) + ... + b*Rain + b6*Rain6h + ...
                    double nextDiff = 0;
                    for (int k = 0; k < p; k++)
                        nextDiff += coeffs[k] * lastDiffs[k];

                    // Nối mưa history + forecast để tính tích lũy
                    var allRain = new List<double>(rainHistory);
                    allRain.AddRange(rainForecast);
                    int timeShiftForIdx = bestLag - (i + 1);
                    int absRainIdx = timeShiftForIdx > 0
                        ? rainHistory.Count - 1 - timeShiftForIdx
                        : rainHistory.Count + Math.Abs(timeShiftForIdx);

                    nextDiff += CalcRainContribution(coeffs, p, rainfallInput, allRain, absRainIdx);
                    nextDiff += coeffs[p + RAIN_COLS]; // intercept

                    // Cộng dồn sai phân vào giá trị gốc
                    currentVal += nextDiff;
                    if (currentVal < 0) currentVal = 0; // Chặn số âm
                    forecasts.Add(currentVal);

                    // Cập nhật hàng đợi diff để dự báo bước tiếp theo
                    lastDiffs.Insert(0, nextDiff);
                    lastDiffs.RemoveAt(lastDiffs.Count - 1);
                }

                // Điều chỉnh đỉnh lũ (rule-based)
                var allRainFull = new List<double>(rainHistory);
                allRainFull.AddRange(rainForecast);
                forecasts = ApplyFloodPeakBoost(forecasts, allRainFull, rainHistory.Count, reservoirId);

                // Analog shape matching: blend với pattern lịch sử khi không phải lũ
                var analogShape = FindAnalogShape(cleanFlow, queryLen: 12, forecastLen: steps, topK: 3);
                forecasts = BlendForecast(forecasts, analogShape, allRainFull, rainHistory.Count, reservoirId);

                return forecasts;
            }
            catch
            {
                // Fallback an toàn nếu có lỗi tính toán
                return ExponentialDecayForecast(flowHistory, steps);
            }
        }

        // --- FALLBACK: EXPONENTIAL SMOOTHING ---
        // Dự báo bằng cách làm mượt hàm mũ về giá trị trung bình gần đây,
        // thay vì giữ nguyên giá trị cuối (flat persistence)
        private static List<double> ExponentialDecayForecast(List<double> flow, int steps)
        {
            var finite = flow?.Where(x => !double.IsNaN(x)).ToList() ?? new List<double>();
            if (finite.Count == 0)
                return Enumerable.Repeat(0.0, steps).ToList();

            // Trung bình 24h gần nhất làm mục tiêu hội tụ
            double mean24 = finite.Skip(Math.Max(0, finite.Count - 24)).Average();
            var result = new List<double>();
            double val = finite.Last();

            for (int i = 0; i < steps; i++)
            {
                // Mỗi bước hội tụ dần về mean24 với tốc độ α=0.3
                val = 0.7 * val + 0.3 * mean24;
                result.Add(Math.Max(0, val));
            }
            return result;
        }

        // --- HÀM TÌM ĐỘ TRỄ TƯƠNG QUAN (CORRELATION) ---
        // Tìm xem mưa trễ mấy giờ thì ảnh hưởng mạnh nhất đến dòng chảy
        private static int FindBestLag(List<double> diffFlow, List<double> rain, int maxLag)
        {
            // Mặc định nếu không tìm thấy mối liên hệ nào thì dùng 3h (trung bình)
            int bestLag = 3;
            double maxCorr = -1;

            int n = diffFlow.Count;
            if (n < 24) return 3;

            // Thử từng độ trễ từ 1 đến maxLag (mặc định 6h)
            // Dùng mưa tích lũy 6h thay mưa tức thời → correlation rõ hơn cho lưu vực lớn
            for (int lag = 1; lag <= maxLag; lag++)
            {
                double sumXY = 0, sumX = 0, sumY = 0, sumX2 = 0, sumY2 = 0;
                int count = 0;

                for (int i = lag + 6; i < n; i++)
                {
                    int rainIdx = i - lag;
                    if (rainIdx >= rain.Count) break;

                    double y = diffFlow[i];      // Dòng chảy tại t
                    if (double.IsNaN(y)) continue;   // Gap-aware: bỏ qua ΔQ khuyết
                    double x = SumRain(rain, rainIdx, 6); // Mưa tích lũy 6h tại t-lag

                    sumXY += x * y;
                    sumX += x;
                    sumY += y;
                    sumX2 += x * x;
                    sumY2 += y * y;
                    count++;
                }

                if (count < 10) continue;

                // Công thức Pearson Correlation
                double numerator = count * sumXY - sumX * sumY;
                double denominator = Math.Sqrt((count * sumX2 - sumX * sumX) * (count * sumY2 - sumY * sumY));

                if (denominator == 0) continue;

                double correlation = Math.Abs(numerator / denominator);

                // Lưu lại lag có độ tương quan cao nhất
                if (correlation > maxCorr)
                {
                    maxCorr = correlation;
                    bestLag = lag;
                }
            }

            return bestLag;
        }

        // --- HÀM TÌM BẬC AR TỐI ƯU (Auto-Tune p) BẰNG AICc ---
        // Thử các giá trị p từ minP đến maxP, chọn p có AICc nhỏ nhất (cân bằng fit vs complexity)
        private static int FindBestP(List<double> cleanFlow, List<double> diffFlow, List<double> rainHistory, int bestLag, int minP, int maxP)
        {
            int bestP = minP; // Mặc định = minP (an toàn, nằm trong search range)
            double minAICc = double.MaxValue;

            int n = diffFlow.Count;
            
            // Cần đủ dữ liệu để chia train/test
            if (n < 48) return bestP;

            // Chia dữ liệu: 80% train, 20% test
            int trainSize = (int)(n * 0.8);
            int testSize = n - trainSize;

            if (testSize < 6) return bestP;

            // Thử từng giá trị p
            for (int p = minP; p <= maxP; p++)
            {
                try
                {
                    int trainLen = trainSize - p - bestLag;
                    if (trainLen <= 10) continue;

                    // 1. Xây dựng ma trận training
                    double[,] X = new double[trainLen, p + RAIN_COLS + 1];
                    double[] Y = new double[trainLen];

                    for (int i = 0; i < trainLen; i++)
                    {
                        int currentIdx = i + p + bestLag;
                        for (int k = 0; k < p; k++)
                            X[i, k] = diffFlow[currentIdx - 1 - k];
                        int rainIdx = currentIdx - bestLag;
                        FillRainColumns(X, i, p, rainHistory, rainIdx);
                        X[i, p + RAIN_COLS] = 1.0; // intercept
                        Y[i] = diffFlow[currentIdx];
                    }

                    // 2. Tìm hệ số bằng OLS
                    var coeffs = SolveOLS(X, Y);

                    // 3. Dự báo trên tập test và tính RMSE
                    double sumSquaredError = 0;
                    int testCount = 0;

                    // Lấy các giá trị diff cuối của phần training
                    var lastDiffs = new List<double>();
                    for (int k = 0; k < p; k++)
                    {
                        if (trainSize - 1 - k >= 0) lastDiffs.Add(diffFlow[trainSize - 1 - k]);
                        else lastDiffs.Add(0);
                    }

                    double currentVal = cleanFlow[trainSize];

                    for (int i = 0; i < testSize; i++)
                    {
                        int rainIdx = trainSize + i - bestLag;
                        double rainfallInput = (rainIdx >= 0 && rainIdx < rainHistory.Count) ? rainHistory[rainIdx] : 0;

                        double nextDiff = 0;
                        for (int k = 0; k < p; k++)
                            nextDiff += coeffs[k] * lastDiffs[k];
                        nextDiff += CalcRainContribution(coeffs, p, rainfallInput, rainHistory, rainIdx);
                        nextDiff += coeffs[p + RAIN_COLS]; // intercept

                        currentVal += nextDiff;
                        if (currentVal < 0) currentVal = 0;

                        // So sánh với giá trị thực
                        double actual = cleanFlow[trainSize + i + 1];
                        double error = actual - currentVal;
                        sumSquaredError += error * error;
                        testCount++;

                        // Teacher forcing: dùng actual diff thay vì predicted diff
                        // (nhất quán với EvaluateModel)
                        double actualDiff = actual - cleanFlow[trainSize + i];
                        lastDiffs.Insert(0, actualDiff);
                        lastDiffs.RemoveAt(lastDiffs.Count - 1);
                        currentVal = actual;
                    }

                    // Tính AICc (penalize complexity để chống overfitting)
                    double mse = sumSquaredError / testCount;
                    int nParams = p + RAIN_COLS + 1; // Tổng số tham số
                    double aic = testCount * Math.Log(mse + 1e-12) + 2.0 * nParams;
                    double aicc = aic + (2.0 * nParams * (nParams + 1)) / Math.Max(testCount - nParams - 1, 1);

                    if (aicc < minAICc)
                    {
                        minAICc = aicc;
                        bestP = p;
                    }
                }
                catch
                {
                    // Bỏ qua nếu có lỗi với p này
                    continue;
                }
            }

            return bestP;
        }

        // --- CÁC HÀM GIẢI MA TRẬN OLS (GIỮ NGUYÊN HOẶC NÂNG CẤP) ---
        private static double[] SolveOLS(double[,] X, double[] Y, double lambda = 1e-4)
        {
            int rows = X.GetLength(0);
            int cols = X.GetLength(1);
            double[,] Xt = new double[cols, rows];
            for (int i = 0; i < rows; i++) for (int j = 0; j < cols; j++) Xt[j, i] = X[i, j];

            double[,] XtX = MultiplyMatrix(Xt, X);
            // Ridge Regression: lambda auto-tuned để chống overfitting
            for (int i = 0; i < cols; i++) XtX[i, i] += lambda;

            double[,] InvXtX = InverseGeneral(XtX, cols); // Dùng hàm nghịch đảo tổng quát cho ma trận NxN
            double[] XtY = MultiplyMatrixVector(Xt, Y);
            return MultiplyMatrixVector(InvXtX, XtY, cols);
        }

        private static double[,] MultiplyMatrix(double[,] A, double[,] B)
        {
            int rA = A.GetLength(0); int cA = A.GetLength(1); int cB = B.GetLength(1);
            double[,] C = new double[rA, cB];
            for (int i = 0; i < rA; i++) for (int j = 0; j < cB; j++) for (int k = 0; k < cA; k++) C[i, j] += A[i, k] * B[k, j];
            return C;
        }

        private static double[] MultiplyMatrixVector(double[,] A, double[] V, int size = -1)
        {
            int r = A.GetLength(0); int c = A.GetLength(1);
            if (size == -1) size = r;
            double[] res = new double[r];
            for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) res[i] += A[i, j] * V[j];
            return res;
        }

        // Hàm nghịch đảo ma trận tổng quát (cho kích thước N x N bất kỳ)
        private static double[,] InverseGeneral(double[,] matrix, int n)
        {
            double[,] result = new double[n, n];
            double[,] a = (double[,])matrix.Clone();
            for (int i = 0; i < n; i++) result[i, i] = 1;

            // Gaussian elimination
            for (int i = 0; i < n; i++)
            {
                int pivot = i;
                for (int j = i + 1; j < n; j++)
                    if (Math.Abs(a[j, i]) > Math.Abs(a[pivot, i])) pivot = j;

                // Swap rows
                for (int k = 0; k < n; k++)
                {
                    (a[i, k], a[pivot, k]) = (a[pivot, k], a[i, k]);
                    (result[i, k], result[pivot, k]) = (result[pivot, k], result[i, k]);
                }

                double div = a[i, i];
                if (Math.Abs(div) < 1e-9) div = 1e-9;

                for (int k = 0; k < n; k++) { a[i, k] /= div; result[i, k] /= div; }

                for (int j = 0; j < n; j++)
                {
                    if (i != j)
                    {
                        double mul = a[j, i];
                        for (int k = 0; k < n; k++)
                        {
                            a[j, k] -= mul * a[i, k];
                            result[j, k] -= mul * result[i, k];
                        }
                    }
                }
            }
            return result;
        }
    }
}
