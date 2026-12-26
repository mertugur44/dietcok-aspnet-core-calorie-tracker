# DietCok SQL Server performans raporu

## Uygulama sorguları

SQL Server 2022 Developer 16.0.4335.5, Docker Linux amd64, 32 mantıksal işlemci, 12.777.352 KiB bellek, uyumluluk düzeyi 160. Uygulama .NET SDK 8.0.428 ve EF Core 8.0.0 ile derlendi. Başlangıç sürümü `cc66c72`. Bu sürümün uygulama kodu ölçümde kullanılan yerel sürümle aynıdır. Yayımlanan geçmişte yerel bağlantı ayrıntıları çıkarıldı.

**Günlük sorguda mantıksal okumalar %99,79, aylık sorguda %94,77 azaldı.** Aşağıdaki süreler SQL Server'ın ölçtüğü sorgu süreleridir. HTTP yanıt süresi, Razor oluşturma ve tarayıcı işlemleri ölçüme dahil değildir.

| Sorgu | Ölçüt | Önce | Sonra | Azalma |
|---|---|---:|---:|---:|
| Günlük | CPU (ms) | 120,576 | 0,085 | %99,93 |
| Günlük | Yürütme süresi (ms) | 10,617 | 0,086 | %99,19 |
| Günlük | Mantıksal okuma (8 KiB sayfa) | 9.121 | 19 | %99,79 |
| Aylık | CPU (ms) | 177,467 | 0,380 | %99,79 |
| Aylık | Yürütme süresi (ms) | 16,410 | 0,381 | %97,68 |
| Aylık | Mantıksal okuma (8 KiB sayfa) | 9.601 | 502 | %94,77 |

Her hücre 40 yürütmenin ortalamasıdır. Azalma, yuvarlanmamış değerlerle `100 × (önce − sonra) / önce` olarak hesaplandı. Paralel planlarda CPU süresi iş parçacıklarının toplamı olduğu için geçen süreden yüksek olabilir.

## Veri seti ve tekrar yöntemi

- Ayrı `DietCokPerf` veritabanı, 256 kullanıcı, 12 besin ve 1.495.040 tüketim. 1 Ocak 2024'ten başlayarak 730 gün boyunca kullanıcı başına günde sekiz tüketim. Son tarih 30 Aralık 2025.
- Ölçüm öncesi ve sonrası satır sayısı aynıydı. `SUM(CONVERT(bigint, CHECKSUM(Id,UserId,FoodId,[Date],MealType,Amount)))` iki durumda da `-13535404243` verdi.
- Yeni bir test veritabanında uygulamayı SQL Server ile başlatın. İlk kullanıcı olarak `perf_0001` hesabını kaydedin. [Veri üretim betiğini](../scripts/performance/seed.sql) bir kez çalıştırın. Betik mevcut tüketim kayıtları varsa durur.
- Query Store'u `READ_WRITE` ve `QUERY_CAPTURE_MODE=ALL` ile etkinleştirin. Ölçümde bir dakikalık istatistik aralığı ve 60 saniyelik yazma aralığı kullanıldı.
- Aynı kullanıcıyla oturum açın. `/day/2025-03-15` sekiz satır, `/dashboard?year=2025&month=3` 248 satır döndürdü. Her rota için sırayla beş ısınma isteği, [Query Store anlık görüntüsü](../scripts/performance/query-store.sql), 40 istek ve ikinci anlık görüntü alındı. İstekler aynı makinede tek istemciden sıralı gönderildi. Önbellek temizlenmedi.
- Önce `cc66c72` ile, sonra güncel kod ve [bileşik indeks](../scripts/sqlserver/consumption-index.sql) ile çalıştırın. İlk ölçümde test indeksini devre dışı bırakıp ikinci ölçüm için yeniden oluşturduk. Mevcut veritabanları için indeks betiği gerekir. Yeni SQL Server veritabanlarında EF Core indeksi oluşturur.
- Her plan için iki anlık görüntünün toplamlarını çıkarın. CPU ve süre farklarını yürütme sayısına ve 1.000'e, okuma farkını yürütme sayısına bölün. Sorgu kimlikleri veritabanına özgüdür. Aynı sorgunun farklı planlarını ayrı değerlendirin.

## Query Store ve gerçek yürütme planları

| Uygulama sorgusu | Önce sorgu / plan | Sonra sorgu / plan | Önce CPU / süre (µs toplam) | Sonra CPU / süre (µs toplam) | Önce / sonra toplam okuma |
|---|---|---|---:|---:|---:|
| Günlük | 20 / 54 | 20 / 45 | 4.823.045 / 424.682 | 3.417 / 3.421 | 364.840 / 760 |
| Aylık | 19 / 25 | 33 / 44 | 7.098.683 / 656.411 | 15.218 / 15.221 | 384.040 / 20.080 |

Günlük SQL aynı kaldı. Query Store aynı sorgunun paralel tarama planından seri arama planına geçişini kaydetti. Aylık sorgunun seçtiği sütunlar değiştiği için yeni bir sorgu kimliği oluştu. Tabloda yalnızca ölçüm aralığındaki 40 yürütme yer alıyor. Geçmişteki diğer planlar, ısınma ve farklı tarih istekleri dışarıda bırakıldı.

| Plan | Önce | Sonra |
|---|---|---|
| [Günlük önce](plans/before-daily.sqlplan) · [Günlük sonra](plans/after-daily.sqlplan) | Paralel Clustered Index Scan, Sort, Nested Loops | Index Seek, Nested Loops, Foods üzerinde Clustered Index Seek |
| [Aylık önce](plans/before-monthly.sqlplan) · [Aylık sonra](plans/after-monthly.sqlplan) | Paralel Clustered Index Scan, Nested Loops | Tarih aralığında Index Seek, Nested Loops, Foods üzerinde Clustered Index Seek |

Planlar uygulama istekleri sırasında SQL Trace olay 146 ile alındı. Bunlar çalışma zamanı sayaçları içeren gerçek XML planlarıdır. Günlük planda tüketim tablosu 9.105 yerine 3 sayfa, aylık planda 9.105 yerine 6 sayfa okudu. Aylık sorguda 248 gıda araması 496 ek mantıksal okumaya yol açtı. Plan toplama, süre ölçümünden ayrı yapıldı.

## Değişiklikler ve ek kontrol

`(UserId, Date, MealType) INCLUDE (FoodId, Amount)` indeksi kullanıcı ve tarih filtresini, günlük öğün sıralamasını ve tüketim sütunlarını kapsıyor. Test veritabanında indeks 8.482 sayfa, yaklaşık 66,3 MiB kullandı. Yazma maliyeti ölçülmedi.

Günlük görünümde EF Core değişiklik takibi kapatıldı. Aylık sorgu 11 yerine 6 sütun getiriyor. Her kayıtta kalori kesme ve boş makroları sıfır kabul etme davranışını korumak için toplamlar uygulamada hesaplanıyor.

[Yakalanan RPC sorgularını](../scripts/performance/captured-queries.sql) ayrıca `sqlcmd` ile aynı parametrelerle çalıştırdık. Bu bağlantıda aylık planda Hash Match seçildi. Query Store bağlantı bağlamları uygulamada 3, `sqlcmd` için 5 olarak kaydedildi. Bu nedenle aşağıdaki sonuçlar uygulama ölçümleriyle birleştirilmedi.

| Sorgu ve sürüm | CPU (ms) | Süre (ms) | Mantıksal okuma |
|---|---:|---:|---:|
| Günlük, önce | 190,458 | 19,160 | 9.108 |
| Günlük, yalnızca indeks | 0,052 | 0,052 | 19 |
| Günlük, son | 0,042 | 0,042 | 19 |
| Aylık, önce | 189,988 | 19,475 | 9.108 |
| Aylık, yalnızca indeks | 0,466 | 0,466 | 9 |
| Aylık, son | 0,497 | 0,497 | 9 |

Her satır beş ısınma ve 40 ölçümden oluşuyor. Okuma azalması indeksten kaynaklandı. Aylık sütun daraltması son tekrar grubunda ek hız kazancı göstermedi. Günlük SQL değişmediğinden bu karşılaştırma EF Core takibinin maliyetini ölçmüyor.

## İzleme ve regresyon

### SQL Server Profiler

24 Aralık 2026'da SSMS 22 ile kurulan SQL Server Profiler'da `DatabaseName` ve `ApplicationName` filtrelerinin ikisi de `DietCokPerf` olarak ayarlandı. Sunucuda etkin filtreler doğrulandı. Uygulamada `perf_0001` hesabıyla günlük ve aylık sayfalara birer HTTP isteği gönderildi. İkisi de HTTP 200 döndü.

| Uygulama isteği | RPC:Completed | CPU (ms) | Mantıksal okuma | Yazma | Süre (µs) |
|---|---|---:|---:|---:|---:|
| `/day/2025-03-15` | 16:23:54.137 | 0 | 19 | 0 | 366 |
| `/dashboard?year=2025&month=3` | 16:23:54.197 | 1 | 502 | 0 | 707 |

Saatler SQL Server'ın olay başlangıç zamanlarıdır. Profiler'da iki olay aynı uygulama sürecinden geldi. Sorgu metinleri ve parametreler [önceden kaydedilen iyileştirilmiş RPC çağrılarıyla](../scripts/performance/captured-queries.sql) birebir eşleşti. Günlük sorgu kullanıcı 1 için 15 Mart'ı, aylık sorgu 1–31 Mart aralığını seçti. Okuma sayıları Query Store ortalamalarıyla eşleşti.

Profiler iki süreyi de tam milisaniye olarak 0 gösterdi. Tablodaki mikro saniye değerleri aynı istekler sırasında eşzamanlı alınan SQL Trace kayıtlarından geldi. CPU da tam milisaniye çözünürlüğünde kaydedildi. Bu iki tekil gözlem 40 tekrarlı karşılaştırmanın dışında tutuldu. İzleme durduruldu ve sunucuda etkin özel izleme kalmadığı doğrulandı.

### Profiler ile tekrar

1. [SSMS 22 yükleyicisini](https://learn.microsoft.com/en-us/ssms/install/install) yönetici olarak çalıştırın. Kurulumdan sonra [Tools → SQL Server Profiler](https://learn.microsoft.com/en-us/sql/tools/sql-server-profiler/start-sql-server-profiler?view=sql-server-ver16) menüsünü açın.
2. **File → New Trace** ile Docker'da yayımlanan yerel sunucuya SQL Server Authentication kullanarak bağlanın. İzleme hesabı `ALTER TRACE` yetkisine sahip olmalı. Yerel geliştirme kapsayıcısında **Trust server certificate** seçeneğini etkinleştirin.
3. **Olay Seçimi** sekmesinde `RPC:Completed` olayını seçip bu satırda `TextData`, `ApplicationName`, `CPU`, `Duration`, `Reads` ve `Writes` sütunlarını işaretleyin. **Tüm sütunları göster** seçeneğini açın. **Sütun Filtreleri** altında `DatabaseName` ve `ApplicationName` için ayrı ayrı `DietCokPerf` girin. Her değeri Enter ile onaylayın.
4. Uygulamayı test veritabanına bağlayın ve oturum açın. İzlemeyi başlatıp günlük ve aylık sayfaları açın. İzlemeyi durdurun. `Consumptions` sorgularını [kaydedilen RPC metinleriyle](../scripts/performance/captured-queries.sql) karşılaştırın. Profiler'da görünen süre birimini kontrol edin.

### Regresyon kontrolleri

SQLite ve SQL Server'da 16 ortak HTTP kontrolü geçti. Kayıt, yinelenen kullanıcı adı, büyük/küçük harf duyarlılığı, giriş, çıkış, yetki yönlendirmesi, hedef güncelleme, gıda API'si, tüketim ekleme ve silme, günlük ve aylık toplamlar, makrolar ve yeniden başlatma sonrası kalıcılık doğrulandı. SQLite bütünlük kontrolü geçti. Derleme 0 hata ve 0 uyarıyla tamamlandı.

Mart 2025 ve Şubat 2024 aylık HTML çıktıları ile boş gün çıktısı eşleşti. Dolu gün için aynı öğündeki kayıt sırası değişebildi. Her öğünün satırları karşılaştırma öncesinde sıralandığında HTML eşleşti. Sorgu yalnızca öğün türüne göre sıralama tanımlıyor.

**Ondalık ayraç düzeltmesi (Issue #2)** – Türkçe ortamda `1.1` daha önce `11` olarak kaydediliyordu. Düzeltme sonrası SQLite ve SQL Server'da hem `1.1` hem `1,1` girdisinin sayısal `1.1` olarak saklandığı doğrudan veritabanından doğrulandı. Her iki girişte de muz için günlük ve aylık toplam 97 kcal, öğün toplamı 98 kcal oldu. Günlük protein, karbonhidrat ve yağ değerleri sırasıyla 1,2 g, 25,1 g ve 0,3 g olarak görüntülendi. Her sağlayıcıda 16 mevcut HTTP kontrolü ve [iki yeni regresyon testi](../tests/decimal_separator.py) geçti.

## SSIS ile Excel'den besin aktarımı

24 Aralık 2026'da [FoodImport.dtsx](../ssis/FoodImport.dtsx) paketi Windows üzerinde 64 bit SQL Server 2022 Integration Services `16.0.1000.6` motoruyla dört kez çalıştırıldı. Excel Source, [Foods.xlsx](../ssis/Foods.xlsx) dosyasındaki 16 metin kaydını okudu. OLE DB Destination bunları Docker'daki `DietCokEtl` veritabanına aktardı. SQL görevleri [temizleme ve doğrulama yordamlarını](../ssis/setup.sql) çalıştırdı.

| Çalıştırma | Kaynak | Yeni besin | Reddedilen | Atlanan mükerrer | Paket süresi (ms) | SQL kayıt aralığı (ms) |
|---|---:|---:|---:|---:|---:|---:|
| 1 · İlk yükleme | 16 | 6 | 8 | 2 | 625,7427 | 344 |
| 2 · Aynı dosya | 16 | 0 | 8 | 8 | 459,7144 | 242 |
| 3 · Paket kontrolü | 16 | 0 | 8 | 8 | 467,1540 | 246 |
| 4 · Yerel bağlantı bilgileri çıkarılmış paket | 16 | 0 | 8 | 8 | 489,8821 | 271 |

Her çalıştırmada SSIS sonucu `Success` oldu. Paket süresi, `Package.Execute()` çağrısının başından dönüşüne kadar `Stopwatch` ile ölçüldü. SQL kayıt aralığı, `etl.FoodRun` tablosundaki UTC başlangıç ve bitiş zamanlarının farkıdır. Bu aralık Excel okumasını da kapsar. Her çalışmada kaynak sayısı yeni, reddedilen ve mükerrer satırların toplamına eşitti.

İlk çalışmada `Badem (100g)` dosyada iki kez yer aldı. İlk geçerli kayıt seçildi. `Muz (100g)` başlangıç verisinde zaten vardı. Üç tekrarın her birinde sekiz geçerli satırın tümü mükerrer olarak atlandı. `dbo.Foods` 12 satırdan 18'e çıktı ve 18'de kaldı. [Doğrulama sorgusu](../ssis/verify.sql) yinelenen ad bulmadı.

Her çalışmanın sekiz ret kaydı bir eksik ad, bir eksik kalori, üç geçersiz kalori, bir geçersiz protein, bir geçersiz karbonhidrat ve bir geçersiz yağ değerinden oluştu. `/api/FoodApi` üzerinden altı yeni besinin ad, kalori ve makro değerleri doğrulandı. Mercimeğin adındaki boşluklar temizlendi, virgüllü değerler dönüştürüldü ve pırasanın boş protein alanı `NULL` olarak korundu. ETL dönüşümleri uygulamanın günlük miktar girişinden bağımsızdır.

Örnek kaynak SHA-256 değeri `C1A011F6D8E0881D8307DE7E5253FC56F7DBF5DDB8D0438805DA00AB05404D84`. [Kurulum ve tekrar adımları](../ssis/README.md) yerel SSIS motorunu, kaynak biçimini ve bağlantı ayarlarını açıklar.
