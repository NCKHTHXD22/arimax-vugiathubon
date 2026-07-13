using System;
using System.Collections.Generic;
using System.Linq;

namespace AutoForecaster.Services
{
    public static class ArimaService
    {
        // Số cột mưa bổ sung: Rain tức thời + tích lũy 6h, 12h, 24h = 4 cột
        private const int RAIN_COLS = 4;

        // Ngưỡng mưa 24h để kích hoạt Flood Peak Boost cho từng hồ (mm)
        private static readonly Dictionary<int, double> FloodRainThreshold = new Dictionary<int, double>
        {
            { 1, 150 },   // A Vương (basin 682 km²)
            { 2, 250 },   // Đak Mi 4 (basin 1125 km²)
            { 3, 180 },   // Sông Bung 4 (basin 1448 km²)
            { 4, 220 },   // Sông Tranh 2 (basin 1100 km²)
            { 20, 200 },  // Hương Điền (basin ~707 km², sông Bồ - TT Huế)
        };

        public static List<double> ForecastFlowRainLake(List<double> flowHistory, List<double> rainLakeHistory, int steps, int reservoirId = 0)
        {
            if (flowHistory == null || flowHistory.Count == 0) return new List<double>();
            if (rainLakeHistory == null || rainLakeHistory.Count == 0)
            {
                return ForecastARIMAX(flowHistory, new List<double>(), Enumerable.Repeat(0.0, steps).ToList(), steps, reservoirId);
            }

            double currentRainValue = rainLakeHistory.Last();
            List<double> rainForecast = Enumerable.Repeat(currentRainValue, steps).ToList();

            return ForecastARIMAX(flowHistory, rainLakeHistory, rainForecast, steps, reservoirId);
        }

        public static List<double> ForecastARIMAX(List<double> flowHistory, List<double> rainHistory, List<double> rainForecast, int steps,
            int reservoirId = 0)
        {
            try
            {
                var cleanFlow = flowHistory.Select(x => x < 0 ? 0 : x).ToList();
                if (cleanFlow.Count < 24) return ExponentialDecayForecast(cleanFlow, steps);

                var diffFlow = new List<double>();
                for (int i = 1; i < cleanFlow.Count; i++)
                    diffFlow.Add(cleanFlow[i] - cleanFlow[i - 1]);

                int bestLag = FindBestLag(diffFlow, rainHistory, maxLag: 6);
                int p = FindBestP(cleanFlow, diffFlow, rainHistory, bestLag, minP: 3, maxP: 4);
                int n = diffFlow.Count;
                int trainLen = n - p - bestLag;

                if (trainLen <= 10) return ExponentialDecayForecast(cleanFlow, steps);

                double[,] X = new double[trainLen, p + RAIN_COLS + 1];
                double[] Y = new double[trainLen];

                for (int i = 0; i < trainLen; i++)
                {
                    int currentIdx = i + p + bestLag;
                    for (int k = 0; k < p; k++)
                        X[i, k] = diffFlow[currentIdx - 1 - k];

                    int rainIdx = currentIdx - bestLag;
                    FillRainColumns(X, i, p, rainHistory, rainIdx);
                    X[i, p + RAIN_COLS] = 1.0;

                    Y[i] = diffFlow[currentIdx];
                }

                double lambda = AutoTuneLambda(X, Y);
                var coeffs = SolveOLS(X, Y, lambda);

                var forecasts = new List<double>();
                var lastDiffs = new List<double>();
                for (int k = 0; k < p; k++)
                {
                    if (n - 1 - k >= 0) lastDiffs.Add(diffFlow[n - 1 - k]);
                    else lastDiffs.Add(0);
                }

                double currentVal = cleanFlow.Last();

                for (int i = 0; i < steps; i++)
                {
                    double rainfallInput = 0;
                    int timeShift = bestLag - (i + 1);

                    if (timeShift > 0)
                    {
                        int histIdx = rainHistory.Count - 1 - timeShift;
                        if (histIdx >= 0 && histIdx < rainHistory.Count)
                            rainfallInput = rainHistory[histIdx];
                    }
                    else
                    {
                        int futureIdx = Math.Abs(timeShift);
                        if (futureIdx < rainForecast.Count)
                            rainfallInput = rainForecast[futureIdx];
                    }

                    double nextDiff = 0;
                    for (int k = 0; k < p; k++)
                        nextDiff += coeffs[k] * lastDiffs[k];

                    var allRain = new List<double>(rainHistory);
                    allRain.AddRange(rainForecast);
                    int timeShiftForIdx = bestLag - (i + 1);
                    int absRainIdx = timeShiftForIdx > 0
                        ? rainHistory.Count - 1 - timeShiftForIdx
                        : rainHistory.Count + Math.Abs(timeShiftForIdx);

                    nextDiff += CalcRainContribution(coeffs, p, rainfallInput, allRain, absRainIdx);
                    nextDiff += coeffs[p + RAIN_COLS];

                    currentVal += nextDiff;
                    if (currentVal < 0) currentVal = 0;
                    forecasts.Add(currentVal);

                    lastDiffs.Insert(0, nextDiff);
                    lastDiffs.RemoveAt(lastDiffs.Count - 1);
                }

                var allRainFull = new List<double>(rainHistory);
                allRainFull.AddRange(rainForecast);
                forecasts = ApplyFloodPeakBoost(forecasts, allRainFull, rainHistory.Count, reservoirId);

                var analogShape = FindAnalogShape(cleanFlow, queryLen: 12, forecastLen: steps, topK: 3);
                forecasts = BlendForecast(forecasts, analogShape, allRainFull, rainHistory.Count, reservoirId);

                return forecasts;
            }
            catch
            {
                return ExponentialDecayForecast(flowHistory, steps);
            }
        }

        // --- FALLBACK: EXPONENTIAL SMOOTHING ---
        private static List<double> ExponentialDecayForecast(List<double> flow, int steps)
        {
            if (flow == null || flow.Count == 0)
                return Enumerable.Repeat(0.0, steps).ToList();

            double mean24 = flow.Skip(Math.Max(0, flow.Count - 24)).Average();
            var result = new List<double>();
            double val = flow.Last();

            for (int i = 0; i < steps; i++)
            {
                val = 0.7 * val + 0.3 * mean24;
                result.Add(Math.Max(0, val));
            }
            return result;
        }

        // --- TÍCH LŨY MƯA TRONG WINDOW ---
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

        // --- ĐIỀN 4 CỘT MƯA (NON-OVERLAPPING WINDOWS) ---
        private static void FillRainColumns(double[,] X, int row, int colStart, List<double> rain, int rainIdx)
        {
            X[row, colStart] = (rainIdx >= 0 && rainIdx < rain.Count) ? rain[rainIdx] : 0;
            X[row, colStart + 1] = SumRain(rain, rainIdx - 1, 5);
            X[row, colStart + 2] = SumRain(rain, rainIdx - 6, 6);
            X[row, colStart + 3] = SumRain(rain, rainIdx - 12, 12);
        }

        private static double CalcRainContribution(double[] coeffs, int p, double rainInput, List<double> fullRain, int rainIdx)
        {
            double contrib = coeffs[p] * rainInput;
            contrib += coeffs[p + 1] * SumRain(fullRain, rainIdx - 1, 5);
            contrib += coeffs[p + 2] * SumRain(fullRain, rainIdx - 6, 6);
            contrib += coeffs[p + 3] * SumRain(fullRain, rainIdx - 12, 12);
            return contrib;
        }

        // --- AUTO-TUNE RIDGE LAMBDA ---
        private static double AutoTuneLambda(double[,] X, double[] Y)
        {
            int rows = X.GetLength(0);
            int cols = X.GetLength(1);
            int trainSize = (int)(rows * 0.8);
            int valSize = rows - trainSize;
            if (valSize < 5) return 0.01;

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

        // --- TÌM ĐỘ TRỄ MƯA TỐI ƯU ---
        private static int FindBestLag(List<double> diffFlow, List<double> rain, int maxLag)
        {
            int bestLag = 3;
            double maxCorr = -1;

            int n = diffFlow.Count;
            if (n < 24) return 3;

            for (int lag = 1; lag <= maxLag; lag++)
            {
                double sumXY = 0, sumX = 0, sumY = 0, sumX2 = 0, sumY2 = 0;
                int count = 0;

                for (int i = lag + 6; i < n; i++)
                {
                    int rainIdx = i - lag;
                    if (rainIdx >= rain.Count) break;

                    double y = diffFlow[i];
                    double x = SumRain(rain, rainIdx, 6);

                    sumXY += x * y;
                    sumX += x;
                    sumY += y;
                    sumX2 += x * x;
                    sumY2 += y * y;
                    count++;
                }

                if (count < 10) continue;

                double numerator = count * sumXY - sumX * sumY;
                double denominator = Math.Sqrt((count * sumX2 - sumX * sumX) * (count * sumY2 - sumY * sumY));

                if (denominator == 0) continue;

                double correlation = Math.Abs(numerator / denominator);

                if (correlation > maxCorr)
                {
                    maxCorr = correlation;
                    bestLag = lag;
                }
            }

            return bestLag;
        }

        // --- TÌM BẬC AR TỐI ƯU BẰNG AICc ---
        private static int FindBestP(List<double> cleanFlow, List<double> diffFlow, List<double> rainHistory, int bestLag, int minP, int maxP)
        {
            int bestP = minP;
            double minAICc = double.MaxValue;

            int n = diffFlow.Count;
            if (n < 48) return bestP;

            int trainSize = (int)(n * 0.8);
            int testSize = n - trainSize;
            if (testSize < 6) return bestP;

            for (int p = minP; p <= maxP; p++)
            {
                try
                {
                    int trainLen = trainSize - p - bestLag;
                    if (trainLen <= 10) continue;

                    double[,] X = new double[trainLen, p + RAIN_COLS + 1];
                    double[] Y = new double[trainLen];

                    for (int i = 0; i < trainLen; i++)
                    {
                        int currentIdx = i + p + bestLag;
                        for (int k = 0; k < p; k++)
                            X[i, k] = diffFlow[currentIdx - 1 - k];
                        int rainIdx = currentIdx - bestLag;
                        FillRainColumns(X, i, p, rainHistory, rainIdx);
                        X[i, p + RAIN_COLS] = 1.0;
                        Y[i] = diffFlow[currentIdx];
                    }

                    var coeffs = SolveOLS(X, Y);

                    double sumSquaredError = 0;
                    int testCount = 0;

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
                        nextDiff += coeffs[p + RAIN_COLS];

                        currentVal += nextDiff;
                        if (currentVal < 0) currentVal = 0;

                        if (trainSize + i + 1 >= cleanFlow.Count) break;
                        double actual = cleanFlow[trainSize + i + 1];
                        double error = actual - currentVal;
                        sumSquaredError += error * error;
                        testCount++;

                        double actualDiff = actual - cleanFlow[trainSize + i];
                        lastDiffs.Insert(0, actualDiff);
                        lastDiffs.RemoveAt(lastDiffs.Count - 1);
                        currentVal = actual;
                    }

                    if (testCount == 0) continue;
                    double mse = sumSquaredError / testCount;
                    int nParams = p + RAIN_COLS + 1;
                    double aic = testCount * Math.Log(mse + 1e-12) + 2.0 * nParams;
                    double aicc = aic + (2.0 * nParams * (nParams + 1)) / Math.Max(testCount - nParams - 1, 1);

                    if (aicc < minAICc)
                    {
                        minAICc = aicc;
                        bestP = p;
                    }
                }
                catch { continue; }
            }

            return bestP;
        }

        // --- FLOOD PEAK BOOST (RULE-BASED) ---
        private static List<double> ApplyFloodPeakBoost(List<double> forecasts,
            List<double> fullRain, int rainHistLen, int reservoirId)
        {
            if (fullRain == null || rainHistLen < 96) return forecasts;
            if (!FloodRainThreshold.ContainsKey(reservoirId)) return forecasts;

            double threshold = FloodRainThreshold[reservoirId];
            double rain24h = SumRain(fullRain, rainHistLen - 1, 24);
            if (rain24h < threshold) return forecasts;

            double rain3days = SumRain(fullRain, rainHistLen - 1 - 24, 72);
            if (rain3days < 80) return forecasts;

            double boostBase = Math.Min((rain24h - threshold) / (threshold * 2), 0.20);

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
        private static List<double>? FindAnalogShape(List<double> flowHistory, int queryLen, int forecastLen, int topK)
        {
            if (flowHistory == null || flowHistory.Count < queryLen + forecastLen + 24)
                return null;

            int n = flowHistory.Count;
            var query = new double[queryLen];
            for (int i = 0; i < queryLen; i++)
                query[i] = flowHistory[n - queryLen + i];

            double qMean = query.Average();
            double qStd = Math.Sqrt(query.Select(x => (x - qMean) * (x - qMean)).Sum() / queryLen);
            if (qStd < 1e-6) return null;

            if (qMean > 0 && qStd / qMean < 0.05) return null;

            var qNorm = query.Select(x => (x - qMean) / qStd).ToArray();

            var candidates = new List<(int idx, double dist, double mean, double std)>();
            int searchEnd = n - queryLen - forecastLen - 1;
            int skipRecent = queryLen + forecastLen;

            for (int i = 0; i < searchEnd - skipRecent; i++)
            {
                double sMean = 0;
                for (int k = 0; k < queryLen; k++) sMean += flowHistory[i + k];
                sMean /= queryLen;

                if (qMean > 10 && (sMean < qMean * 0.5 || sMean > qMean * 1.5)) continue;

                double sVar = 0;
                for (int k = 0; k < queryLen; k++)
                {
                    double d = flowHistory[i + k] - sMean;
                    sVar += d * d;
                }
                double sStd = Math.Sqrt(sVar / queryLen);
                if (sStd < 1e-6) continue;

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

            var top = candidates.OrderBy(c => c.dist).Take(topK).ToList();

            double avgNormStd = qNorm.Select(x => Math.Abs(x)).Average() + 1;
            if (top[0].dist > queryLen * avgNormStd * 0.8) return null;

            var shape = new double[forecastLen];
            double wSum = 0;
            foreach (var c in top)
            {
                double w = 1.0 / (c.dist + 1e-6);
                wSum += w;
                for (int k = 0; k < forecastLen; k++)
                {
                    double normVal = (flowHistory[c.idx + queryLen + k] - c.mean) / c.std;
                    double scaled = normVal * qStd + qMean;
                    shape[k] += w * scaled;
                }
            }
            for (int k = 0; k < forecastLen; k++) shape[k] /= wSum;

            double current = flowHistory[n - 1];
            double gap = current - shape[0];
            for (int k = 0; k < forecastLen; k++)
            {
                double decay = 1.0 - (double)k / forecastLen;
                shape[k] += gap * decay;
            }

            double clampLow = current * 0.5;
            double clampHigh = current * 1.5;
            if (current < 10) { clampLow = 0; clampHigh = current + 30; }
            for (int k = 0; k < forecastLen; k++)
            {
                if (shape[k] < clampLow) shape[k] = clampLow;
                if (shape[k] > clampHigh) shape[k] = clampHigh;
                if (shape[k] < 0) shape[k] = 0;
            }

            return shape.ToList();
        }

        // --- BLEND ARIMAX VỚI ANALOG SHAPE ---
        private static List<double> BlendForecast(List<double> arimaxForecast, List<double>? analogShape,
            List<double> fullRain, int rainHistLen, int reservoirId)
        {
            if (analogShape == null || analogShape.Count != arimaxForecast.Count)
                return arimaxForecast;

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
                double wAnalog = 0.30 - 0.10 * (double)i / steps;
                double wArimax = 1.0 - wAnalog;
                blended.Add(wArimax * arimaxForecast[i] + wAnalog * analogShape[i]);
            }
            return blended;
        }

        // --- OLS RIDGE REGRESSION ---
        private static double[] SolveOLS(double[,] X, double[] Y, double lambda = 1e-4)
        {
            int rows = X.GetLength(0);
            int cols = X.GetLength(1);
            double[,] Xt = new double[cols, rows];
            for (int i = 0; i < rows; i++) for (int j = 0; j < cols; j++) Xt[j, i] = X[i, j];

            double[,] XtX = MultiplyMatrix(Xt, X);
            for (int i = 0; i < cols; i++) XtX[i, i] += lambda;

            double[,] InvXtX = InverseGeneral(XtX, cols);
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

        private static double[,] InverseGeneral(double[,] matrix, int n)
        {
            double[,] result = new double[n, n];
            double[,] a = (double[,])matrix.Clone();
            for (int i = 0; i < n; i++) result[i, i] = 1;

            for (int i = 0; i < n; i++)
            {
                int pivot = i;
                for (int j = i + 1; j < n; j++)
                    if (Math.Abs(a[j, i]) > Math.Abs(a[pivot, i])) pivot = j;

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
