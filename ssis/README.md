# Excel'den SQL Server'a besin aktarımı

[FoodImport.dtsx](FoodImport.dtsx) paketini Windows'ta 64 bit SSIS 2022 motoruyla çalıştırın. Örnek [Foods.xlsx](Foods.xlsx) dosyası 16 sentetik kayıt içerir. [Ölçüm sonuçları](../docs/database-performance-report.md#ssis-ile-excelden-besin-aktarımı) ayrı bir `DietCokEtl` veritabanında alındı.

## Kurulum

- Paket düzenlemek için Visual Studio 2022 Community 17.14, **SQL Server Data Tools** ve [SQL Server Integration Services Projects 2022+](https://marketplace.visualstudio.com/items?itemName=SSIS.MicrosoftDataToolsIntegrationServices) 2.2 kurun. Visual Studio Installer'da SSDT bileşenini seçin. Visual Studio'yu kapatıp SSIS uzantısının yükleyicisini çalıştırın.
- Windows'ta [SQL Server 2022 Developer kurulumunda](https://learn.microsoft.com/en-us/sql/integration-services/install-windows/install-integration-services) **Integration Services** özelliğini seçin. Bu kurulum yerel SSIS motorunu sağlar. Veritabanı Docker'daki SQL Server 2022 üzerinde çalışır.
- 64 bit `Microsoft.ACE.OLEDB.16.0` ve `MSOLEDBSQL19` sağlayıcıları gerekir. Test ortamında Excel ve OLE DB sürücüleri zaten kuruluydu.
- Visual Studio'da **Integration Services Project** oluşturup hedef sürüm olarak **SQL Server 2022** seçin. **SSIS Packages → Add Existing Package → File System** yoluyla paketi ekleyin. Çalıştırma için aşağıdaki PowerShell komutu yerel bağlantı bilgilerini bellekte ayarlar.

## İlk çalıştırma

1. SSMS'de yerel Docker sunucusuna bağlanın. İlk kurulumda yönetici hesabıyla aşağıdaki komutları çalıştırın. `YOUR_APP_LOGIN` yerine yerel SQL Server uygulama hesabınızın adını yazın.

   ```sql
   CREATE DATABASE DietCokEtl;
   GO
   USE DietCokEtl;
   CREATE USER YOUR_APP_LOGIN FOR LOGIN YOUR_APP_LOGIN;
   ALTER ROLE db_owner ADD MEMBER YOUR_APP_LOGIN;
   ```

2. Uygulama veritabanını başlatmak için **Windows PowerShell 5.1** ile depo kökünde aşağıdaki komutları çalıştırın. Uygulama `dbo.Foods` tablosunu ve 12 başlangıç kaydını oluşturduktan sonra Ctrl+C ile durdurun. Bu adım mevcut `ConnectionStrings:SqlServer` User Secrets kaydını kullanır.

   ```powershell
   $file = Join-Path $env:APPDATA 'Microsoft\UserSecrets\DietCok-CalorieTracker-Development\secrets.json'
   $secret = (Get-Content $file -Raw -Encoding UTF8 | ConvertFrom-Json).'ConnectionStrings:SqlServer'
   $builder = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($secret)
   $builder.InitialCatalog = 'DietCokEtl'
   $env:ConnectionStrings__SqlServer = $builder.ConnectionString
   try {
       dotnet run -- --environment Development --Database:Provider=SqlServer
   } finally {
       Remove-Item Env:ConnectionStrings__SqlServer
   }
   ```

3. SSMS'de `DietCokEtl` seçiliyken [setup.sql](setup.sql) dosyasını çalıştırın. Betik `etl` şemasını, geçici veri tablosunu, çalışma ve ret kayıtlarını ve iki saklı yordamı oluşturur.
4. Depo kökünde paketi çalıştırın. Betik SSIS 2022'nin `ManagedDTS` motoruyla gerçek `.dtsx` dosyasını yükler. Parolayı User Secrets'tan alır ve yalnızca bellekteki bağlantı yöneticisine aktarır. Paket `DontSaveSensitive` kullanır.

   ```powershell
   powershell.exe -NoProfile -File .\ssis\Run-FoodImport.ps1
   ```

   Başka bir dosya veya hazırlanmış hedef için `-Workbook` ve `-Database` parametreleri kullanılabilir. Varsayılan hedef `DietCokEtl` ve kaynak `ssis/Foods.xlsx` dosyasıdır.

5. [verify.sql](verify.sql) dosyasını aynı veritabanında çalıştırın. İlk yüklemede 6 yeni satır, 8 ret ve 2 mükerrer beklenir. Aynı komutu tekrar çalıştırın. İkinci yüklemede 0 yeni kayıt, 8 ret ve 8 mükerrer beklenir. Son sorgu yinelenen besin adlarını listeler. Örnek veriyle sonuç boş olmalıdır.

## Veri kuralları

`Foods` sekmesindeki sütunları metin biçiminde tutun. Başlıklar `SourceRow`, `Name`, `Calories`, `Protein`, `Carbs`, `Fat` olmalı. Her hücre en fazla 255 karakter olmalı. `SourceRow` dosya içinde benzersiz pozitif bir tam sayıdır. Ad ve kalori zorunludur. Kalori negatif olmayan bir tam sayı olmalı. Makrolar isteğe bağlıdır. Boş değerler SQL `NULL` olarak saklanır. Ondalık değerler virgül veya nokta kullanabilir. Binlik ayraç kullanmayın.

1. **Begin import** aynı SQL oturumunda uygulama kilidi alır, `etl.FoodStage` tablosunu temizler ve bir çalışma kaydı açar.
2. **Read Excel into staging** Excel Source ile ham metni okur ve OLE DB Destination ile SQL Server'a aktarır.
3. **Validate and load** boşlukları temizler, sayıları `TRY_CONVERT` ile dönüştürür ve geçersiz satırları ilk hata nedenleriyle `etl.FoodReject` tablosuna yazar. Geçerli kayıtlar için adın başındaki ve sonundaki boşluklar kaldırılır. Türkçe büyük/küçük harf duyarsız karşılaştırmada dosyadaki ilk geçerli satır seçilir. Hedefte aynı ad zaten varsa kayıt atlanır.
4. Yeni besinler, retler ve çalışma sayaçları aynı işlemde kaydedilir. Tekrar çalıştırıldığında retler her çalışmanın kendi kimliğiyle saklanır. Başarısız çalışmalarda `FinishedUtc` boş kalabilir. Sonraki çalıştırma geçici tabloyu yeniden hazırlar.
