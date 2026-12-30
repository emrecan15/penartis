# Penartis gizlilik politikası

30 Aralık 2026 tarihinden itibaren geçerlidir · Windows için Penartis · Emre Can (Emre Can Software)

Penartis ile Windows masaüstüne veya tahtaya çizim yapabilir ve görüntüleri dışa aktarabilirsiniz. Hesap açmadan, çevrimdışı çalışabilirsiniz. Uygulama çalışmalarınızı cihazınızda işler. Çizimlerinizi, ekran içeriğinizi, tercihlerinizi veya tanılama kayıtlarınızı Emre Can’a otomatik olarak göndermez. Uygulamada reklam, kullanım analizi veya uzaktan çökme raporlama hizmeti bulunmaz.

## Çizim ve klavye girdileri

Penartis çizim ve kalem geri bildirimi için fare ve kalem konumlarını, zaman bilgilerini, işaretçi kimliklerini ve varsa basınç değerlerini işler. Açıklama olarak girdiğiniz metinleri de işler. Tahtalar, çizimler ve geri alma geçmişi oturum boyunca bellekte kalır. Uygulamadan çıktığınızda kaydedilmemiş çalışmalar silinir. Araç çubuğunu gizlemek oturumu sonlandırmayabilir.

Başka bir uygulama odaktayken de kayıtlı bir kısayola bastığınızda Windows bunu Penartis’e bildirir. Penartis şekil çizerken Shift tuşunun durumunu kontrol eder ve kısayol ayarlarken bastığınız tuş birleşimini alır. Başka uygulamalarda yazdıklarınızın kaydını tutmaz.

## Ekran görüntüleri ve pano

Bir yakalama komutunu veya kısayolunu kullandığınızda tüm ekranları, araç çubuğunun bulunduğu ekranı ya da seçtiğiniz bölgeyi yakalayabilirsiniz. **Diğer uygulamalardaki görünür bilgiler ve bildirimler görüntüye dahil olabilir.** Yakalama, kaydetme penceresi açılmadan önce gerçekleşir. Pencereyi iptal ederseniz bu komut yeni bir PNG dosyası oluşturmaz. Saydam dışa aktarma yalnızca çizimlerinizi işler.

Görüntüyü seçtiğiniz konuma PNG olarak kaydedebilir veya Windows panosuna kopyalayabilirsiniz. Metin alanları da standart pano işlemlerini destekler. Penartis pano geçmişini izlemez. Diğer uygulamalar panoya erişebilir. Windows, ayarlarınıza bağlı olarak pano içeriğini saklayabilir veya eşitleyebilir. Paylaşılan veya eşitlenen klasörlerdeki dosyalara başkaları erişebilir. Paylaşmadan önce görüntüleri kontrol edin.

## Ayarlar, imleç dosyaları ve tanılama

Yükleyiciyle kurulan ve taşınabilir sürümler Windows hesabınızdaki `%LOCALAPPDATA%\penartis` klasörünü paylaşır. MSIX sürümü kendi `%LOCALAPPDATA%\Packages\<paket ailesi>\LocalState\penartis` klasörünü kullanır. Diğer sürümlerin ayarlarını içe aktarmaz. Etkin klasöre Ayarlar → Hakkında bölümündeki günlük klasörü düğmesinden ulaşabilirsiniz.

- `settings.json` ve kurtarma kopyası `settings.json.bak` dil, tema, araç çubuğu konumu, başlangıç tercihi, kısayollar, renkler, kalem ayarları ve ön ayarlara verdiğiniz adları içerebilir. Kayıt sırasında geçici bir dosya kullanılır. Sistem modunda Windows tema tercihi okunur.
- İçe aktardığınız imleç dosyası, oluşturulan bir adla `Cursors` klasörüne kopyalanır. Ayarlar başarıyla kaydedildiğinde geçerli ayarların ve yedeğin kullandığı kopyalar korunur, artık kullanılmayan yönetilen kopyalar kaldırılır. Asıl dosya seçtiğiniz konumda kalır.
- `penartis.log` sorunları gidermek için zaman damgalarını, görüntü oluşturma bilgilerini, çizgi ve girdi sayılarını, bellek kullanımını, işlem sürelerini ve hataları kaydeder. Hata iletilerinde dosya yolları, Windows kullanıcı adınız ve başka ayrıntılar bulunabilir. İsteğe bağlı performans profili ek süre ve bellek ayırma istatistikleri içerir. Günlük 1 MiB boyutuna ulaşınca bir sonraki yazma işleminde eski kopyanın yerine `penartis.log.1` olarak saklanır.

Dosyaları Windows hesabınızın ve dosya sisteminin izinleri korur. Penartis bunları ayrıca şifrelemez. Dosyalara erişebilen kişiler içeriklerini okuyabilir. Destek için paylaşmadan önce günlükleri inceleyin.

Oturum açıldığında başlatma isteğe bağlıdır. Kurulu ve taşınabilir sürümler yürütülebilir dosyanın yolunu Windows hesabınızın başlangıç kayıt defteri ayarlarına yazar. MSIX sürümü ayrı bir Windows başlangıç görevi kullanır. Kuruluşunuzun ilkeleri izin verdiği ölçüde bu seçeneği Penartis’ten veya Windows başlangıç uygulamalarından kapatabilirsiniz.

## Web siteleri ve gönüllü destek

Hakkında sayfasındaki [GitHub](https://github.com/emrecan15/penartis) veya sunulduğu sürümlerde [Buy Me a Coffee](https://buymeacoffee.com/emrecan15) bağlantısı yalnızca seçtiğinizde varsayılan tarayıcınızda açılır. Penartis sabit adrese çalışmalarınızı veya ayarlarınızı eklemez. Site, tarayıcıdan IP adresinizi ve çerezleri içerebilen istekler alır. Ziyaretiniz ve gönderdiğiniz bilgiler için ilgili sitenin gizlilik uygulamaları geçerlidir. Destek gönüllüdür. Penartis ödeme bilgilerini işlemez.

## Tercihleriniz ve silme

Yerel tercihleri, yedekleri, içe aktarılan kopyaları ve günlükleri kaldırmak için otomatik başlatmayı kapatın, bildirim alanındaki menüden uygulamadan çıkın ve yukarıda belirtilen ilgili veri klasörünü silin. Ortak klasörü silmek hem kurulu hem taşınabilir sürümü sıfırlar. Uygulamayı kaldırdığınızda bu klasör kalabilir.

Aynı paket ailesindeki normal MSIX güncellemeleri yerel dosyaları korur. Windows paketi sıfırladığınızda veya kaldırdığınızda genellikle bu dosyaları siler. Önce ihtiyacınız olan dosyaları yedekleyin. Uygulama klasörü dışındaki görüntüleri, eşitlenen kopyaları ve pano geçmişini Windows veya kullandığınız hizmet üzerinden ayrıca silin.

## İletişim

Gizlilikle ilgili sorularınızı ve bilgilerinize ilişkin taleplerinizi [penartis.support@gmail.com](mailto:penartis.support@gmail.com) adresine iletebilirsiniz. Destek istediğinizde Emre Can, e-posta hizmeti aracılığıyla adresinizi, mesajınızı ve eklerinizi alır ve yanıt vermek için kullanır. Yalnızca gerekli bilgileri gönderin. Ekran görüntülerinden ve günlüklerden kişisel bilgileri kaldırın. Gönderdiğiniz bilgilere erişmeyi, bu bilgilerin düzeltilmesini veya silinmesini isteyebilirsiniz. Yalnızca cihazınızda bulunan dosyalar sizin denetiminizdedir.
