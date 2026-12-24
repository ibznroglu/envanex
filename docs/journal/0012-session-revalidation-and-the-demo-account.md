# 0012 — Cookie ve circuit için oturum yeniden doğrulaması, demo hesabının yaşam döngüsü

Dal `feat/pr7-session-security` (PR 7a), HEAD `55d7a3c`. Plan: `thoughts/shared/plans/2026-11-08_pr7-session-and-demo-security.md`.
ADR 0009'u sen yazacaksın; bu not onun altlığı ve hiçbir deploy'u onaylamıyor. Dalın son incelemesinden sonra
düzeltildi; o düzeltmenin değiştirdiği dosyaların satır numaraları düzeltmeden sonrasına ait.

## Ne yaptık

Bu PR'dan önce cookie şemasında `OnValidatePrincipal` ve `ExpireTimeSpan` yoktu (framework'ün 14 günlük kayan ömrü
geçiyordu), cookie'yi veritabanıyla karşılaştıran hiçbir şey yoktu; circuit'teki eski provider 30 dakikada bir yalnız
kullanıcıya ve damgaya bakıyordu ve hiçbir bileşen render mode bildirmediği için hiç çalışmıyordu. Artık cookie ve
circuit tek bir kararı (`SessionVerdictService`) paylaşıyor: kullanıcı var mı, damgası ve rol kümesi aynı mı, oturum
mutlak ömrünün içinde mi; her kontrol bir son tarihe bağlı ve her başarısızlıkta oturumu kapatıyor. Demo hesabı bir
işaret claim'iyle tanınıyor, kilitlenmiyor ve `Demo:Enabled=false` onu tek transaction'da siliyor; silme hizmet
sırasındaki bir girişe denk gelince REST kapısı artık 500 değil 401 veriyor. Cookie yarısı uçtan uca test edildi;
circuit yarısı yalnız provider düzeyinde, canlı doğrulaması 7b'nin (`docs/roadmap.md:182`); demo parolası (OQ-1) açık.

## Yeni giren teknolojiler

### `CookieAuthenticationEvents.OnValidatePrincipal`

- **Ne işe yarar:** Cookie handler'ı şifreli cookie'yi çözüp süresinin dolmadığını görünce bu olayı çağırır; olay
  principal'ı kabul eder, değiştirip cookie'yi yeniden yazdırır (`ReplacePrincipal` + `ShouldRenew`) ya da reddeder
  (`RejectPrincipal`). Sunucuda, her HTTP isteğinde çalışan bir route guard gibi.
- **Bu projede nerede:** `src/Envanex.Web/Authentication/EnvanexAuthenticationEvents.cs`, `SessionCookieValidator.cs`.
- **Alternatifi neydi:** `SecurityStampValidator`: plana göre (OQ-2, AR-C1) reddederken bu host'un kaydetmediği iki
  şemadan çıkmaya çalışıp exception atıyor ve rol değişince rolleri tazeliyor. Vazgeçilen: bakımı Microsoft'ta olan kod.
- **Nerede okunur:** https://learn.microsoft.com/aspnet/core/security/authentication/cookie

### Kendi `AuthenticationStateProvider`'ımız

- **Ne işe yarar:** Blazor bileşenlerine "kim giriş yapmış" bilgisini veren servis (`GetAuthenticationStateAsync`,
  `SetAuthenticationState`, `NotifyAuthenticationStateChanged`); React'teki bir auth context gibi, ama sunucuda ve
  circuit başına bir tane.
- **Bu projede nerede:** `src/Envanex.Web/Authentication/RevalidatingIdentityAuthenticationStateProvider.cs`
  (`Program.cs:55`). İçindeki `System.Threading.Lock` .NET 9'un kilitleme tipi: `lock` gövdesine aynı anda tek
  thread girer, gövdede `await` derleme hatasıdır; tek thread'li JavaScript'te karşılığı yok.
- **Alternatifi neydi:** `main`'deki, framework'ün `RevalidatingServerAuthenticationStateProvider`'ından türeyen sınıf;
  plan anchor'lı saat, tek yazma noktası ve geç sonuçların atılmasını istedi. Vazgeçilen: basitlik (~700 satır kod).
- **Nerede okunur:** https://learn.microsoft.com/aspnet/core/blazor/security/ ve
  https://learn.microsoft.com/dotnet/api/system.threading.lock

### `TimeProvider` ve `FakeTimeProvider`

- **Ne işe yarar:** `TimeProvider` saati ve zamanlayıcıları soyutlar; `Task.Delay(süre, timeProvider, token)` ve
  `new CancellationTokenSource(süre, timeProvider)` ondan beslenir. `FakeTimeProvider` zamanı yalnız `Advance` ile
  ilerletir ve vadesi gelen zamanlayıcıları o çağrıda tetikler: Jest'in `useFakeTimers` + `advanceTimersByTime`'ı gibi.
- **Bu projede nerede:** üretimde `TimeProvider.System` (`IdentityInfrastructureExtensions.cs:36`),
  `SessionVerdictService.cs:136`, provider'ın `WaitUntilAsync`'i (:507-512); testte `Fixtures/SessionTimeProvider.cs`.
- **Alternatifi neydi:** gerçek saat; 15 dakikalık aralık ya beklenir ya küçültülür ve sonuç thread zamanlamasına kalır.
- **Nerede okunur:** https://learn.microsoft.com/dotnet/api/system.timeprovider ve
  https://learn.microsoft.com/dotnet/api/microsoft.extensions.time.testing.faketimeprovider

## Kavramlar

### 1. Cookie neden kullanıcısından uzun yaşıyordu, security stamp nedir

Auth cookie bir oturum numarası değil: principal'ın claim'leri (user id, roller, damga) şifreli olarak içinde durur ve
sunucu her istekte veritabanına sormadan onu çözer, localStorage'daki bir JWT gibi; "kullanıcı silindi" bilgisi ona
ancak biri veritabanına sorarsa ulaşır. Security stamp, `AspNetUsers.SecurityStamp`'teki rastgele değer: girişte claim
olarak kopyalanır, parola değişimi gibi olaylarda ya da `UpdateSecurityStampAsync` ile yenilenir; kopya farklıysa
cookie eski bir duruma aittir.

`SessionCookieValidator` artık her istekte store'suz bir yerel kontrol yapıyor (claim'ler okunuyor mu, cap geçti mi);
`ValidatedAt + RevalidationInterval` geçmişse `SessionStateReader` ile okuyup kullanıcının varlığını, damgasını ve rol
kümesini (iki yönde) karşılaştırıyor. Rol eklemek bile oturumu bitiriyor (H18); bedeli, yetki verilen kullanıcının
yeniden giriş yapması. Lockout okunmuyor: başarısız girişlerden doğan kilit de, `LockoutEnd` ile konan idari kilit de
açık oturumu bitirmiyor (2026-10-23 kararı; `Cookie_AfterFailedSignInsLockTheUserOut_ShouldStayValid`); `main`'deki
roadmap tersini hedefliyordu ve bu farkları ADR 0009'da sen yazacaksın.

### 2. Tek karar: aralık, son tarih, mutlak ömür ve fail closed

`SessionVerdict`'in `Valid` dışındaki yedi değeri oturumu bitiriyor; cookie de circuit de aynı
`SessionVerdictService.CheckAsync`'i çağırıyor. `Auth:Session` (H17, 2026-11-13 kararı): `RevalidationInterval` (I)
15 dk, yeniden sorma aralığı; `ValidationDeadline` (δ) 15 sn, bir kontrolün en uzun bekleyişi; `IdleTimeout` 8 sa,
kullanılmayan cookie'nin kayan ömrü; `AbsoluteLifetime` (L) 12 sa, girişten sonra oturumun bittiği an (cap).

Principal iki an taşıyor (`SessionTimes`): `StartedAt` (giriş; cap `StartedAt + L`) ve `ValidatedAt` (son başarılı
kontrolün başı, saniyeye aşağı yuvarlanmış); girişte ikisi de parola kontrolünden önce yakalanan an. Cookie'de `Valid`
gelince principal yeni `ValidatedAt` ile yeniden yazılıyor (`ShouldRenew`) ve idle süresi kayıyor. *Baş* olması
bilinçli: okumadan önce yakalanan an, okumanın göremediği bir iptalden sonra olamaz; kontrolün sonu kullanılsaydı
okumadan hemen sonraki bir iptal bir aralıktan uzun süre görünmezdi
(`Cookie_WhenTheStampChangesAfterTheReadAndBeforeTheVerdict_ShouldStampTheCheckStartAndCatchItOneIntervalLater`).
Her kontrol okumadan önce bir `ApplyBefore` sabitliyor (cookie'de `min(t_c + δ, cap)`, circuit'te `min(a + I + δ, cap)`);
cevaptan sonra saat yeniden okunuyor ve `Valid` ancak o an `ApplyBefore`'dan önceyse uygulanıyor.

**Fail closed (G = 0, H9).** Store hata verirse (`StoreFailed`) ya da son tarihe kadar cevap vermezse
(`DeadlineExceeded`) oturum bir iptal gibi biter; "cevap yok, geçerli sayayım" demek, ulaşılamayan her anı iptallerin
görünmediği bir pencereye çevirirdi. Bedeli: geçici bir veritabanı hatası kullanıcıyı dışarı atar; plan, aday ücretsiz
veritabanının uyanmasının yaklaşık bir dakika sürdüğünü not ediyor (OQ-3), maliyet ölçülmedi. İsteğin kendi iptali ise
karar değil: exception yukarı çıkar, cookie reddedilmez.

**Sınır.** R, iptalin store'a işlendiği an. Cookie: uygulanmış her `ValidatedAt` R'de ya da önce, o halde R + I'da ya
da sonra başlayan her istek due'dur, iptali görür ve kararı en fazla δ bekler. Circuit: anchor `a` da R'den önce,
`Valid`'i ancak `a + I + δ`'dan önce uygulanır; circuit en geç R + I + δ'da anonim, bugün 15 dk 15 sn, tolerans yok.
Silmeye denk gelip yine de verilen bir cookie (H13) de bu sınırın içinde: `ValidatedAt`'i parola kontrolünden, yani
silmeden önceki an. Okumadan önce geri alınan değişiklik görülmez; "ne olursa olsun bitsin" diyen damgayı döndürmeli
(H18). İptalden önce verilmiş bir JWT access token `exp`'ine (`Jwt:AccessTokenMinutes`, 15) kadar geçerli: bir sınır,
iptal değil (`DemoDisable_ShouldLeaveAnIssuedAccessTokenValidForItsConfiguredLifetime`).

### 3. Blazor Server circuit, tek yazma noktası, lock ve generation

Blazor Server'da bileşenler sunucuda çalışır: tarayıcı `/_blazor` üzerinden bir SignalR bağlantısı (çoğunlukla
WebSocket) kurar, tıklamalar oradan gider, DOM farkları geri gelir; bu oturumun adı circuit. Cookie yalnız bağlantı
kurulurken giden HTTP isteklerinde kontrol edilir (`BlazorHubRequest_WithARevokedSessionPastTheInterval_ShouldReachTheHubAnonymous`),
sonra saatlerce istek olmayabilir. Circuit'in saati provider'ın `RunAsync` döngüsü ve açılışa değil principal'ın
`ValidatedAt`'ine bağlı (anchor). Örnek: cookie 10:00'da doğrulanmış, kullanıcı 10:14'te yeni sekme açıyor; açılışa
bağlı bir saat ilk kontrolü 10:29'a koyar ve 10:01'deki bir iptal neredeyse iki aralık görünmezdi; anchor'la kontrol
10:15'te (`Provider_ForACircuitStartedJustBeforeTheCookieFallsDue_ShouldEnforceARevocationWithinIntervalPlusDeadlineOfIt`).

State'e statik render, circuit host'u (framework kaynağının okunmasına göre başlangıçta, reconnect'te, resume'da;
canlı doğrulaması 7b'nin) ve provider'ın run'ı yazıyor; hepsi tek bir `Write`'tan geçiyor, state'in alanları tek bir `lock`
içinde değişiyor. Her yayın `_generation`'ı artırıyor, her run kendi generation'ını taşıyor; güncel olmayan
generation'ın kararı atılıyor (log 3204), provider dispose edilmişse de (3205).

Bunlar olmasaydı, örnek bir sıra: eski run'ın okuması yavaşken circuit yeni bir principal'la yeniden bağlanır; eski
okuma eski principal için doğru, yeni principal için yanlış bir `StampChanged` getirir ve yeni state'i anonime çevirir
(AR-K1; `Provider_WhenALateInvalidResultArrivesAfterAReconnect_ShouldKeepTheNewerState`). Geç bir `Valid` eski run'ı
sürdürüp istenmeyen kontroller planlardı
(`Provider_WhenASupersededRunsReadReturnsValidAfterTheSupersede_ShouldEndThroughItsTokenAndScheduleNoCheck`). Lock
olmasaydı karşılaştırmayla yazım arasına başka bir yazar girebilirdi: o lock'u almayan bir set (M15) 7 testi kırdı.

### 4. Testte zaman ve bu PR'ın karşılaştığı yarış

`SessionTimeProvider` `FakeTimeProvider`'ı sarıp testin tek bir saat okumasına müdahale etmesini sağlıyor
(`AdvanceOnNextRead`, `BlockNextReadUnder(lock)`, `ObserveTimerDueAt`), `src/`'ye kanca eklemeden. Servicing sırasında
`Provider_WhenTheStampChangesAfterTheReadAndBeforeTheVerdict_ShouldReadAgainAtTheCheckStartPlusTheInterval` bir kez
`TimeoutException` ile düştü. Bir coder analizinin önerdiği sıra: run bir `Valid` uyguladıktan sonra `WaitUntilAsync`
saati okuyup kalan süreyi hesaplar (:509), sonra `Task.Delay` ile zamanlayıcıyı kaydeder (:511); test arada `Advance`
yaparsa `FakeTimeProvider` kalan süreyi kendi *yeni* saatine ekler. Örnek: run 12:00:14'te okur, hedef 12:15:00, kalan
14 dk 46 sn; test 12:14:59'a ilerletir; zamanlayıcı şimdi kaydedilir, vadesi 12:29:45; son `Advance` 12:15:00'a gider.

Süreyi kayıttaki saate bağlama bir kaynak okumasıyla kuruldu; zamanlayıcının bu araya girişe izin verdiği UNVERIFIED,
timeout'un nedeni bilinmiyor. Düzeltme yalnız testte (H47): `ObserveTimerDueAt(dueAt)` o vadeli zamanlayıcı oluşunca
tamamlanan bir task döner, test önce onu bekleyip sonra ilerletiyor (`CircuitSessionRevalidationTests.cs:690-698`).
Üretim değişmedi: geç kaydedilen bekleme daha geç vadeye gelir, o anda başlayan kontrol `ApplyBefore`'u geçmişse
okumadan biter; sıra fail closed.

### 5. Demo hesabı: işaret, sahiplenmeme, silme, kilitlenmeme

**Adres değil claim.** Demo hesabı `envanex:demo_account = true` user claim'ini taşıyan hesap (`DemoAccountMarker.cs`).
Yalnız adrese bakılsaydı `Demo:Email`'i tutan, seeder'ın yaratmadığı bir hesap bile sahiplenilir ya da silinirdi; adres
değişince sonraki boot eskisini claim'inden bulup siliyor (`SeedAsync_WhenDemoEmailChanged_ShouldCreateTheNewAccountAndDeleteThePreviousOne`).
Etkin boot o adreste işaretsiz bir hesap bulursa `DemoAccount.NotMarked` ile, o hesabın Viewer dışında bir rolü varsa
`DemoAccount.HasOtherRoles` ile düşüp hiçbir şey yazmıyor; devre dışı boot adresi hiç okumuyor (M18, M19).
Vazgeçilen: bu PR'dan önceki seeder hesabı işaretsiz yaratıyordu; öyle bir hesap duruyorsa etkin boot düşer ve elle
düzeltme gerekir.

**Kapatmak, tek transaction'da silmek.** Silinen kullanıcıya her kapı aynı cevabı veriyor: giriş kullanıcıyı bulamıyor,
refresh token'lar `OnDelete(Cascade)` ile (`RefreshTokenConfiguration.cs:55`) aynı silmede gidiyor, cookie ve circuit
`UserMissing` görüyor. Kilitlemek (`LockoutEnd`) yetmezdi: kilide yalnız giriş kapıları bakıyor, `RotateAsync` ve
`SessionVerdictService` bakmıyor; eski refresh token'lar yenilenmeye, açık oturumlar çalışmaya devam ederdi.
Transaction sayesinde ikinci hesabın silinmesi başarısız olursa ilki de geri geliyor
(`SeedAsync_WhenADisabledBootFailsAtItsSecondDeletion_ShouldRestoreEveryMarkedAccountAndARetryShouldConverge`; M21
39 testin 12'sini kırdı). Vazgeçilenler: silme geçmiş bırakmaz, yeniden açmak yeni id'li bir hesap yaratır; okuma
aşaması transaction'ın dışında, arada gelen bir hizmet yazımı boot'u `ConcurrencyFailure` ile düşürür, sonraki boot
(yine çakışmazsa) toparlar (H14); başarısız bir kapatma hesabı kullanılabilir bırakabilir (bilinen açık, 7c).

**Kilitlenmiyor.** `SetLockoutEnabledAsync(false)`; kodun gerekçesi: parola paylaşılıyor, lockout hiçbir şeyi korumuyor
ve herkes beş yanlış parolayla herkesi dışarıda bırakabilirdi (`DemoAccount_AfterFiveWrongPasswords_ShouldStillSignIn`).
Vazgeçilen: hesap başına kaba kuvvet freni; geriye giriş rate limit'i kalıyor, onun proxy arkasındaki anahtarı da açık
bir blocker (`docs/roadmap.md:180`). Var olan hesabın parolasına dokunulmuyor; bu OQ-1'i bekliyor.

### 6. Site hizmet verirken silme

**Kayıp güncelleme.** Senaryo: `Demo:Enabled=false` ile açılan yeni süreç hesabı silerken eski süreç ona hizmet veriyor.
Identity kullanıcı satırını iyimser eşzamanlılıkla günceller: EF, `UPDATE`'in `WHERE`'ine okuduğu `ConcurrencyStamp`'i
ekler; satır arada silinmiş ya da değişmişse 0 satır etkilenir ve store `IdentityResult.Failed` + `ConcurrencyFailure`
döndürür (planda kaynak okuması). Kontrol olmasa ikinci yazar birincinin değişikliğini görmeden ezerdi ("lost
update"). `IdentityService.cs:91-101` artık başarısız bir `ResetAccessFailedCountAsync`'te `InvalidCredentials` dönüyor
(H12); devam etseydi başarısız güncelleme context'te Modified kalır, REST kapısının sonraki `SaveChanges`'ı onu yeniden
gönderir, form kapısının `FindByIdAsync`'i bayat varlığı döndürürdü. Testler silinmiş kullanıcıyı ve önce yazan başka
bir scope'u ayrı sınıyor (M28).

**547 ve cascade.** 547, bir ifade bir constraint'le (foreign key ya da check) çatışınca SQL Server'ın verdiği hata;
refresh token tablosunda check constraint yok, yani orada yalnız kullanıcıya giden foreign key'den gelir. Silinmiş
kullanıcıya token eklemek 547 verir; `RefreshTokenService.IsMissingUser` onu `InvalidCredentials`'a çeviriyor, eskiden
500'dü (M23). Sürmekte olan bir rotation'ın kaydı ise ebeveyn güncellemesiyle çocuk eklemesini birlikte taşıyor; EF'in
hangisini raporladığı UNVERIFIED, bir istek 500 dönebilir (7c).

**Yalnız okumayla görülen deadlock.** İki transaction birbirinin kilidini bekleyince SQL Server birini kurban seçer
(hata 1205). Phase 4 db-review'ı (O1) koddan okuyarak giriş, rotation ya da logout ile kapatma boot'unun silmesinin
deadlock'a girebileceğini söylüyor: kurban istekse 500, boot ise boot düşer, sonraki (yine çakışmazsa) toparlar; foreign key
tuttuğu, boot başarıyı commit'ten sonra bildirdiği için yanlış veri kalmıyor. Test yok; 7c'nin retry stratejisine (H51). Bu
bekleme anlatımları SQL Server'ın varsayılanına (`READ_COMMITTED_SNAPSHOT` kapalı, Testcontainers'da da) dayanıyor;
Azure SQL Database'de açık geliyor, oradaki davranış UNVERIFIED ve 7c'nin.

| Kapı | Silmeye denk gelince |
|---|---|
| `POST /api/auth/login` | 401, `InvalidCredentials` detayıyla |
| `POST /login` (form) | kayıp güncellemede hata mesajlı sayfa, cookie yok; kontrolden sonra silinmişse cookie verilir (H13, kabul edildi) ve ilk due istek `UserMissing` ile `/login`'e yollar |
| `POST /api/auth/refresh` | silmeden sonra ret (`Deletion_ShouldRefuseTheUsersRefreshToken`); tam yarışta 500 olabilir |
| `POST /api/auth/logout` | 204; okumaya göre yalnız deadlock'ta 500 |

### 7. Mutasyon kanıtı ne gösterir

Yeşil test yalnız "kod şu an böyle davranıyor" der. Mutasyon kanıtı commit edilmiş koda bilerek küçük bir hata sokar
(M23: 547 sınıflandırmasını sil; M21: transaction'ı kaldır), testleri koşar ve hangilerinin kırmızıya döndüğünü
kaydeder: kırmızıya dönen test o satırı koruyordur, yeşil kalan korumuyordur. M17 (circuit'te `Valid`'den önceki zaman
kontrolünü kaldır) altında cap'teki benzer test yeşil kaldı (H49); o yolu ayrı bir mutasyon ve test korudu.

## Komutlar ve ne yaptıkları

```bash
dotnet test tests/Envanex.IntegrationTests --filter "FullyQualifiedName~Envanex.IntegrationTests.Sessions|FullyQualifiedName~DemoAccountSeederTests"
dotnet test tests/Envanex.IntegrationTests --filter "FullyQualifiedName~DeletionWhileServingTests" --logger "console;verbosity=detailed"
git diff main...HEAD --stat -- src/ tests/
```

İlki oturum, demo kapatma, silme ve seeder testlerini koşar (Testcontainers için Docker çalışıyor olmalı); `--filter`
VSTest filtresi, `~` "içerir", `|` "veya". İkincisindeki `detailed` geçen testlerin çıktısını da basar: `StoreOutcome`
satırları Identity'nin her müdahalede ne döndürdüğünü gösterir. Üçüncüsü `src/` ve `tests/` altında
değişen dosyaları listeler.

## Dikkat edilen tuzaklar

- **Son tarih okumadan önce kurulur.** `CheckAsync` deadline zamanlayıcısını okumayı başlatmadan kaydedip kalan süreyi
  mutlak andan hesaplıyor; okuma sırasında saat ilerlerse bekleme kısalır, kaybolmaz
  (`CheckAsync_WhenTheClockPassesTheDeadlineDuringTheReaderCall_ShouldReturnDeadlineExceeded`).
- **Bırakılan okumanın yaşayacak yeri olmalı.** Okuma kendi DI scope'unda koşup onu kendisi kapatıyor; son tarihten
  sonra biten okuma dispose edilmiş bir `DbContext`'e çarpmıyor
  (`CheckAsync_WhenAnAbandonedReadFinishesAfterTheDeadline_ShouldCompleteWithoutADisposedScope`).
- **Kapalı lockout'ta da `LockoutEnd` yazılıyor.** `AccessFailedAsync` onu lockout'u kapalı hesapta da damgaladığı için
  "kilitlendi" logu `user.LockoutEnabled &&` ile başlıyor, yoksa demo için yalan bir 1002 logu düşerdi (M22). Loglar
  yalnız user id taşıyor, e-postayı asla (`*Logs_ShouldCarryTheUserIdAndNeverTheEmail`).
- **Framework sınıfının yerine geçen kod, onun hata yolunu da taşımalı.** Dalın son incelemesi bir boşluk gösterdi:
  bekleme ya da kontrol cevap vermek yerine hata fırlatırsa run bitiyor, circuit ise cap'ten sonra bile açık kalıyordu.
  `RevalidatingServerAuthenticationStateProvider` böyle bir hatayı loglar, sonra oturumu kapatır; bizimki kapatmıyordu.
  Artık run önce aynı `Write`'tan anonim state yazıyor, sonra logluyor; böylece log yazılamasa bile circuit kapanıyor
  (H54; `Provider_WhenACheckThrowsInsteadOfAnswering_ShouldStillSignTheCircuitOut`).

## Farklı düşündüğüm yer

- **Form kapısının silinmiş kullanıcıya cookie vermesi (H13).** Pencerenin zararsızlığı 7b'nin her okumadaki
  `CanRead`'ine, yani henüz yazılmamış koda dayanıyor. Ben `SignInAsync`'ten hemen önce `ISessionStateReader` ile takip
  edilmeyen bir okuma yapardım: giriş başına bir sorgu; pencere sıfıra inmez ama izlenen varlığın yanlış "var" cevabı gider.
- **Sıra.** Provider'ın kodu ve testleri framework'ün state'i ne zaman set ettiğine dair bir kaynak okumasına dayanıyor;
  bunu gösterecek canlı test (`LiveCircuit_OnStartReconnectAndResume_ShouldSetTheStateThroughTheRevalidatingProvider`)
  7b'de. Ben onun en basit halini önce yazardım; okuma yanlış çıkarsa bu makinenin bir kısmı yeniden düşünülecek.

## Kendini sına

1. Bugünkü `Auth:Session` değerleriyle bir kullanıcı 09:00:00'da giriş yapıp tam 10 dakikada bir sayfa yeniliyor;
   hiçbir iptal yok. Cookie'si store'u hangi saatlerde okur, oturumu en geç ne zaman, hangi `SessionVerdict` ile biter?
2. `Cookie_SequentialRequestsOnOneClientWithinOneInterval_ShouldReadTheStoreOnce` tek okuma,
   `Cookie_ParallelRequestsCarryingOneDueCookie_ShouldEachReadTheStore` istek başına bir okuma bekliyor. Farkı
   `SessionCookieValidator`'daki hangi satırlar yaratıyor?
3. `SessionStateReader` `UserManager` yerine tek bir `AsNoTracking` sorgusu kullanıyor. `FindByIdAsync`,
   `GetSecurityStampAsync` ve `GetRolesAsync` ile yazılsaydı son tarih ve bırakılan okuma açısından ne kaybedilirdi?
4. `DemoAccountMarker` bir rol değil, bir user claim. `Demo` adlı bir rol seçilseydi `DemoAccountSeeder.HoldsViewerOrNoRole`
   ve `SessionVerdictService`'in rol karşılaştırması bununla nasıl etkileşirdi? Claim seçimi neyden vazgeçiyor?
5. `SessionCookieValidator.RejectAsync`'ten `SignOutAsync` satırı silinip yalnız `context.RejectPrincipal()` kalsa, hangi
   istekte reddedilmiş principal tarayıcıya yeniden yazılabilirdi? Bunu hangi mevcut test yakalardı, yoksa hiçbiri mi?
6. `EnvanexSessionOptionsGuard` `ValidationDeadline >= RevalidationInterval`'ı reddediyor. Kontrol kaldırılıp deadline 20
   dakika yapılsa R + I + δ ne olur, ve `RunAsync`'te bir kontrol sürerken bir sonrakinin vadesi gelirse ne olur?
7. Circuit'te bir `Valid`'in uygulanıp uygulanmayacağına karar veren saat okuması `Write`'ın lock'unun içinde
   (`RevalidatingIdentityAuthenticationStateProvider.cs:212`). `RunAsync`'te, `Write`'tan hemen önce yapılsaydı hangi
   sıralamada sınır aşılırdı? Testlerin `BlockNextReadUnder(circuit.Lock)` kullanması bununla nasıl ilgili?
8. `StateSet.Read` set anında tamamlanmamış bir task'ı anonim yayınlıyor ve run başlatmıyor (H11). Task tamamlanınca
   principal'ı yayınlayan bir continuation (M26'nın uyguladığı gibi) hangi iki zaman sınırını task'ın tamamlanma anına
   bağlardı? Bu kural kullanıcıya hangi bedeli ödetebilir?
