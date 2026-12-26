namespace Envanex.Infrastructure.Persistence.SampleData;

/// <summary>
/// The products of a made-up supplier of technical goods. No brand and no real price list: the names,
/// codes and prices are examples.
/// </summary>
/// <remarks>
/// The set covers what the pages have to cope with: three currencies, a price with four decimal places,
/// a reorder point that is not a whole number, a long name, a long code, and inactive products.
/// </remarks>
internal static class SampleCatalogue
{
    private const string Try = "TRY";
    private const string Usd = "USD";
    private const string Eur = "EUR";

    public static IReadOnlyList<SampleUnit> Units { get; } =
    [
        new("ADT", "adet"),
        new("BDN", "bidon"),
        new("CFT", "çift"),
        new("KG", "kg"),
        new("KVA", "kova"),
        new("KTU", "kutu"),
        new("MT", "metre"),
        new("PKT", "paket"),
        new("RLO", "rulo"),
    ];

    public static IReadOnlyList<SampleProduct> Products { get; } =
    [
        new("AKU-12V-60AH", "Akü 12 V 60 Ah, kapalı tip", "ADT", 3_290m, Try, 6m),
        new("AKU-12V-7AH", "Akü 12 V 7 Ah, kuru tip", "ADT", 540m, Try, 20m),
        new("AYD-LED-40W", "LED panel 60 × 60 cm, 40 W, 6500 K", "ADT", 412.50m, Try, 40m),
        new("AYD-PRJ-100W", "LED projektör 100 W, IP65", "ADT", 865m, Try, 16m),
        new("BNT-IZO-19", "İzole bant 19 mm × 20 m, siyah", "ADT", 24.90m, Try, 300m),
        new("BNT-KOLI-48", "Koli bandı 48 mm × 100 m, şeffaf", "ADT", 39.90m, Try, 240m),
        new("BRU-CLK-34", "Çelik boru 3/4″, galvaniz, dişli", "MT", 148m, Try, 240m),
        new("BRU-PPRC-25", "PPRC boru 25 mm, PN 20", "MT", 42.75m, Try, 600m),
        new("BYA-ANT-3", "Antipas boya, gri, 3 kg", "KTU", 465m, Try, 24m),
        new("BYA-RAL7035-15", "Endüstriyel boya RAL 7035, 15 litre", "KVA", 1_975m, Try, 8m),
        new("CLK-HLT-8", "Çelik halat 8 mm, 6 × 19", "MT", 38.75m, Try, 200m),
        new("CVT-M10X60-88", "Altıköşe cıvata M10×60, 8.8 galvaniz", "ADT", 9.40m, Try, 400m),
        new("CVT-M12X80-109", "Altıköşe cıvata M12×80, 10.9 siyah", "ADT", 21.60m, Try, 250m),
        new("CVT-M8X40-A2", "İmbus cıvata M8×40, paslanmaz A2", "ADT", 6.85m, Try, 500m),
        new("CVT-SNT-42X38", "Sunta vidası 4,2 × 38 mm, 500 adetlik kutu", "KTU", 165m, Try, 40m),
        new("DRN-4K7-025", "Karbon direnç 4,7 kΩ, 1/4 W", "ADT", 0.0185m, Usd, 2_000m),
        new("ELD-DRI-10", "Deri iş eldiveni, 10 numara", "CFT", 142m, Try, 60m),
        new("ELD-NTR-L", "Nitril eldiven L, 100 adetlik kutu", "KTU", 189m, Try, 80m),
        new("ELD-NTR-XL", "Nitril eldiven XL, 100 adetlik kutu", "KTU", 189m, Try, 80m),
        new("FLT-HDR-10", "Hidrolik filtre elemanı, 10 mikron", "ADT", 38.60m, Eur, 12m),
        new("FLT-HVA-200", "Hava filtresi, silindirik, 200 × 400 mm", "ADT", 1_140m, Try, 10m),
        new("FLT-YAG-20", "Yağ filtresi, vidalı, 3/4″", "ADT", 276m, Try, 24m, IsActive: false),
        new("GZL-KRY-01", "Koruyucu gözlük, şeffaf, buğulanmaz", "ADT", 96.50m, Try, 50m),
        new("HRT-HDR-12", "Hidrolik hortum 1/2″, iki tel örgülü", "MT", 186m, Try, 120m),
        new("KBL-BAG-25X200", "Kablo bağı 2,5 × 200 mm, 100 adetlik paket", "PKT", 42m, Try, 150m),
        new("KBL-CAT6-305", "CAT6 veri kablosu, 305 metrelik makara", "ADT", 4_850m, Try, 4m),
        new("KBL-N2XH-4X10-1KV-TURUNCU", "Halojensiz güç kablosu N2XH 4×10 mm², 0,6/1 kV", "MT", 286.40m, Try, 150m),
        new("KBL-NYAF-15-KR", "NYAF kablo 1,5 mm², kırmızı", "MT", 12.35m, Try, 1_500m),
        new("KBL-NYAF-25-SY", "NYAF kablo 2,5 mm², siyah", "MT", 19.40m, Try, 1_500m),
        new("KBL-NYY-3X25", "NYY kablo 3×2,5 mm²", "MT", 62.75m, Try, 800m),
        new("KBL-TTR-3X15", "TTR kablo 3×1,5 mm²", "MT", 34.80m, Try, 900m),
        new("KLP-EL-5T", "Zincirli el ceraskalı, 5 ton", "ADT", 285m, Eur, 1m, IsActive: false),
        new("KLP-W4-40-60", "Paslanmaz çelik kelepçe W4, 40–60 mm ayarlı, solucan dişli, 10 adetlik paket", "PKT", 218m, Try, 30m),
        new("KMP-VDL-200", "Vidalı kompresör 15 kW, 200 litre", "ADT", 6_450m, Eur, 1m),
        new("KNT-25A-220", "Kontaktör 25 A, 220 V bobin", "ADT", 14.75m, Eur, 18m),
        new("KRN-PLT-2T", "Transpalet, 2 ton, poliüretan teker", "ADT", 465m, Eur, 1m, IsActive: false),
        new("KYN-E7018-325", "Kaynak elektrodu E7018, 3,25 mm", "KG", 128.50m, Try, 100m),
        new("KYN-TEL-08", "Gazaltı kaynak teli 0,8 mm, 15 kg", "KTU", 1_680m, Try, 10m),
        new("KYS-TRG-450", "Triger kayışı 5M, 450 mm", "ADT", 12.40m, Eur, 15m),
        new("KYS-VB-A56", "V kayış A 56", "ADT", 97.25m, Try, 30m),
        new("MTR-AC-15KW", "Asenkron motor 1,5 kW, 1400 d/dk", "ADT", 8_950m, Try, 4m),
        new("MTR-AC-55KW", "Asenkron motor 5,5 kW, 1400 d/dk", "ADT", 21_400m, Try, 2m),
        new("MTR-RDK-037", "Redüktörlü motor 0,37 kW, 28 d/dk", "ADT", 318m, Eur, 2m),
        new("ORG-NBR-20X3", "O-ring NBR 70, 20 × 3 mm", "ADT", 1.125m, Try, 1_000m),
        new("PLT-EUR-1208", "Ahşap palet 80 × 120 cm", "ADT", 465m, Try, 50m),
        new("PNO-FST-8", "Pnömatik rakor 8 mm, 1/4″", "ADT", 3.15m, Usd, 150m),
        new("PNO-PST-50X100", "Pnömatik silindir Ø50, strok 100 mm", "ADT", 64.90m, Usd, 5m),
        new("PNO-VLF-52", "Pnömatik valf 5/2, 1/4″, 24 V DC", "ADT", 42.30m, Usd, 8m),
        new("PRF-ALM-4040", "Alüminyum sigma profil 40×40", "MT", 312m, Try, 90m),
        new("RDK-SK32-10", "Redüktör SK 32, oran 1:10", "ADT", 412m, Eur, 2m),
        new("RLM-6204-2RS", "Rulman 6204 2RS", "ADT", 84.50m, Try, 60m),
        new("RLM-6308-ZZ", "Rulman 6308 ZZ", "ADT", 236m, Try, 24m),
        new("RLM-UCP-205", "Yataklı rulman UCP 205", "ADT", 198m, Try, 20m),
        new("SGT-16A-C", "Otomatik sigorta C16, tek kutuplu", "ADT", 118m, Try, 100m),
        new("SLK-RTV-310", "RTV silikon 310 ml, kırmızı", "ADT", 135m, Try, 48m),
        new("SMN-M8-A2", "Fiberli somun M8, paslanmaz A2", "ADT", 2.15m, Try, 1_000m),
        new("SNS-FTO-R4", "Fotoelektrik sensör, reflektörlü, 4 m", "ADT", 27.80m, Eur, 10m),
        new("SNS-IND-M12", "Endüktif sensör M12, PNP, 4 mm", "ADT", 18.40m, Eur, 20m),
        new("SNS-PT100-50", "Sıcaklık sensörü PT100, 6 × 50 mm", "ADT", 16.20m, Eur, 12m),
        new("STR-23-500", "Streç film 23 mikron, 50 cm", "RLO", 214m, Try, 60m),
        new("TRP-UST-01", "Üstüpü, beyaz, preslenmiş", "KG", 38m, Try, 75.5m),
        new("TSL-115-1", "Kesici taş 115 × 1 mm, inox", "ADT", 18.90m, Try, 300m),
        new("TSL-FLP-115", "Flap zımpara 115 mm, 80 kum", "ADT", 46m, Try, 200m),
        new("VNA-KRS-100", "Küresel vana DN 100, flanşlı, paslanmaz", "ADT", 465m, Usd, 2m),
        new("VNA-KRS-34", "Küresel vana 3/4″, pirinç", "ADT", 214m, Try, 40m, IsActive: false),
        new("YAG-GRS-18", "Gres yağı NLGI 2, 18 kg", "KVA", 3_150m, Try, 6m),
        new("YAG-HD46-20", "Hidrolik yağ ISO 46, 20 litre", "BDN", 2_480m, Try, 12m),
        new("YAG-KMP-5", "Kompresör yağı ISO 46, 5 litre", "BDN", 1_290m, Try, 8m),
        new("YPS-EPX-50", "Epoksi yapıştırıcı, 50 ml", "ADT", 218m, Try, 30m),
    ];
}

internal sealed record SampleUnit(string Code, string Name);

internal sealed record SampleProduct(
    string Code,
    string Name,
    string UnitCode,
    decimal ListPrice,
    string CurrencyCode,
    decimal ReorderPoint,
    bool IsActive = true);
