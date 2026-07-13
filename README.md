# ARIMAX — Dự báo lưu lượng về hồ chứa lưu vực Vu Gia – Thu Bồn

Mã nguồn thuật toán **ARIMAX cải tiến** trong hệ hỗ trợ ra quyết định vận hành
hồ chứa lưu vực Vu Gia – Thu Bồn (Quảng Nam – Đà Nẵng): dự báo lưu lượng về
(inflow) **tới 24 giờ, cập nhật mỗi giờ**, đầu vào là lưu lượng quá khứ và mưa
đo tại các trạm quanh lưu vực từng hồ.

Áp dụng cho 4 hồ thủy điện lớn: **A Vương, Đắk Mi 4, Sông Bung 4, Sông Tranh 2**.

> Engine đầy đủ đang chạy trong ứng dụng: [`csharp/ArimaService.cs`](csharp/ArimaService.cs)
> (kèm bộ huấn luyện/backtest/kiểm định thống kê Diebold–Mariano dùng trong nghiên cứu).

---

## 1. Sơ đồ luồng hoạt động

```mermaid
flowchart TD
    subgraph INPUT["ĐẦU VÀO (mỗi giờ)"]
        A1["Lưu lượng về Q(t)<br/>chuỗi giờ, quan trắc VNDMS"]
        A2["Mưa các trạm quanh lưu vực<br/>(2–9 trạm tùy hồ, VNDMS/Vrain)"]
    end

    A2 --> B["Mưa đại diện lưu vực (Thiessen)<br/>lưới 50×50 phủ lưu vực, tâm dịch về<br/>thượng nguồn; ô lưới → trạm gần nhất;<br/>trọng số = tỉ lệ ô mỗi trạm chiếm"]

    A1 --> C["Tiền xử lý<br/>chặn giá trị âm → 0"]
    C --> D["Sai phân bậc 1<br/>ΔQ(t) = Q(t) − Q(t−1)<br/>(khử xu thế, về chuỗi dừng)"]

    B --> E
    D --> E["Tự chọn ĐỘ TRỄ MƯA (lag 1–6h)<br/>tương quan chéo giữa mưa 6h<br/>và ΔQ — chọn lag tương quan mạnh nhất"]

    E --> F["Tự chọn BẬC AR p ∈ {3,4}<br/>đánh giá walk-forward trên 20% cuối,<br/>chọn theo tiêu chí AICc"]

    F --> G["Dựng ma trận hồi quy<br/>X = [ΔQ(t−1..t−p) | 4 đặc trưng mưa | 1]<br/>mưa: tức thời, tổng 5h, tổng 6h, tổng 12h"]

    G --> H["Hồi quy RIDGE<br/>λ tự dò trên grid {0.001…10}<br/>bằng validation 80/20 (chống overfit)"]

    H --> I["VÒNG DỰ BÁO 1→24h<br/>ΔQ̂ = Σaₖ·ΔQ + Σbⱼ·mưa + c<br/>Q̂(t+h) = Q̂(t+h−1) + ΔQ̂, chặn ≥ 0<br/>mưa tương lai lấy từ dự báo mưa"]

    I --> J{"Mưa 24h ><br/>ngưỡng lưu vực?<br/>(150–250mm tùy hồ<br/>+ mưa 3 ngày > 80mm)"}
    J -- "Có" --> K["FLOOD-PEAK BOOST<br/>khuếch đại đỉnh ≤ +20%,<br/>giảm dần theo tầm dự báo<br/>(an toàn: thà báo dư)"]
    J -- "Không" --> L

    K --> L["ANALOG SHAPE MATCHING<br/>tìm 3 đoạn 12h quá khứ giống nhất<br/>(chuẩn hóa z-score), mượn 'hình dạng'<br/>24h kế tiếp của chúng"]

    L --> M{"Đang mưa lớn?<br/>(> 70% ngưỡng lũ)"}
    M -- "Có" --> N["Tin ARIMAX thuần<br/>(không blend)"]
    M -- "Không" --> O["BLEND<br/>w_analog = 0.30 → 0.20<br/>giảm dần theo tầm"]

    N --> P["ĐẦU RA<br/>Q̂(t+1) … Q̂(t+24) (m³/s)"]
    O --> P

    style INPUT fill:#e8f4fd
    style P fill:#d4edda
    style K fill:#fff3cd
```

**Fallback an toàn:** nếu lịch sử < 24h hoặc lỗi tính toán → dự báo làm mượt hàm mũ
về trung bình 24h gần nhất (không bao giờ trả lỗi cho người vận hành).

## 2. Cấu hình theo hồ (Vu Gia – Thu Bồn)

| Hồ | id | Trạm mưa (Thiessen) | Ngưỡng flood-boost (mưa 24h) | Diện tích lưu vực |
|---|---|---|---|---|
| A Vương | 1 | Xà Prao, A Tiêng | 150 mm | 682 km² |
| Đắk Mi 4 | 2 | Phước Mỹ, Phước Chánh, Phước Hiệp | 250 mm | 1.125 km² |
| Sông Bung 4 | 3 | Thành Mỹ, Ka Dăng, Zuôich, Xà Prao, A Tiêng, Ch'ơm | 180 mm | 1.448 km² |
| Sông Tranh 2 | 4 | 9 trạm khu Trà My (Trà Giáp, Trà Nam, Trà Giác, Trà Vân, Trà My, Trà Leng, Tắk Pát, Trà Don…) | 220 mm | 1.100 km² |

Trạm nào mất dữ liệu trong khung thời gian xét sẽ tự loại khỏi phép Thiessen
(trọng số tính lại trên các trạm còn lại). Engine dùng chung, thêm hồ mới chỉ cần
khai báo danh sách trạm + ngưỡng lưu vực.

## 3. Các khối chính trong mã nguồn

| Khối | Hàm (trong `ArimaService.cs`) | Vai trò |
|---|---|---|
| Chọn độ trễ mưa | `FindBestLag` | Mưa cần mấy giờ để dồn về hồ (mỗi lưu vực khác nhau) |
| Chọn bậc AR | `FindBestP` | Cân bằng độ nhớ quán tính vs overfit (AICc) |
| Hồi quy | `SolveOLS` + `AutoTuneLambda` | Ridge regression, λ tự dò |
| Đặc trưng mưa | `FillRainColumns` / `CalcRainContribution` | Mưa tức thời + tích lũy 5/6/12h |
| Khuếch đại lũ | `ApplyFloodPeakBoost` | Luật chuyên gia theo ngưỡng mưa lưu vực |
| So khớp hình mẫu | `FindAnalogShape` + `BlendForecast` | Làm mượt bằng pattern lịch sử khi không lũ |
| Dự báo tổng | `ForecastARIMAX` | Ghép toàn bộ pipeline trên |
| Nghiên cứu | `TrainARIMAX`, `BacktestFlood`, `BacktestNaive`, `DieboldMarianoTest`… | Huấn luyện / backtest / kiểm định thống kê |

Trọng số mưa Thiessen: `ExcelRainfallService.ComputeThiessenWeights` trong ứng dụng
(mô tả ở sơ đồ trên — repo này tập trung phần thuật toán dự báo).

## 4. Cách dùng

**Gọi engine trực tiếp (C#):**
```csharp
List<double> forecast = ArimaService.ForecastARIMAX(
    flowHistory,   // chuỗi Q về theo giờ (m3/s)
    rainHistory,   // mưa lưu vực theo giờ (mm)
    rainForecast,  // mưa dự báo cho các giờ tới (mm)
    steps: 24,
    reservoirId: 1 // A Vương — để áp ngưỡng flood-boost đúng lưu vực
);
```

**Backtest cuốn trên dữ liệu của bạn (C#, không phụ thuộc app):**
```bash
cd csharp/backtest
dotnet run -c Release -- <dataset.csv> <reservoir_id>
# dataset.csv: [time, qvao, rain_lake] theo giờ
```
> `backtest/ArimaServiceStandalone.cs` là bản engine rút gọn (chỉ phần dự báo, bỏ
> phụ thuộc UI của app) — **đã đối chiếu giống hệt từng bước** với engine đầy đủ.

**Bản Python đối chiếu:**
```bash
cd python
python run_arimax_backtest.py <dataset.csv> <thư_mục_out> <reservoir_id>
```
> ✅ **Kiểm chứng chéo:** bản C# và bản Python chạy độc lập trên cùng dataset cho
> kết quả trùng khớp từng chữ số thập phân — xác nhận tính đúng đắn của implementation.

Protocol kiểm định dùng trong nghiên cứu: warmup 168h lịch sử liên tục, mỗi 24h
phát một lượt dự báo 1..24h, chỉ chấm trên đoạn quan trắc thật (không nội suy).
Kết quả số liệu chi tiết: xem báo cáo nghiên cứu đi kèm.

## 5. Cấu trúc repo

```
├── csharp/
│   ├── ArimaService.cs            # Engine ĐẦY ĐỦ đang chạy trong ứng dụng
│   └── backtest/                  # Harness backtest độc lập (dotnet run được ngay)
│       ├── ArimaServiceStandalone.cs
│       ├── Program.cs
│       └── Backtest.csproj
└── python/
    ├── arimax_python_port.py      # Port Python 1-1 của engine (đối chiếu)
    └── run_arimax_backtest.py     # Backtest cuốn theo cùng protocol
```

*Ghi chú: engine thiết kế dùng chung — ngoài 4 hồ VGTB, mã nguồn có sẵn cấu hình
mở rộng cho hồ ngoài lưu vực (ví dụ id=20). Dữ liệu quan trắc thuộc VNDMS
(cần tài khoản), không phân phối kèm repo.*

---

*Nhóm nghiên cứu NCKH — hệ thống cảnh báo ngập lụt AI lưu vực Vu Gia – Thu Bồn.
Mã nguồn phục vụ mục đích học thuật, đi kèm báo cáo nghiên cứu về mô hình ARIMAX.*
