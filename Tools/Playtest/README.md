# Ant Passage oyuncu profilleriyle QA

```sh
./Tools/Playtest/Run.sh
```

Betik mevcut sahneyi ayrı bir macOS Unity projesinde derler. Oyun kayıtları için farklı bir uygulama kimliği kullanır. Kampanya sonuçları, ekran görüntüleri ve konsol kayıtları varsayılan olarak `Builds/Playtest-*` klasörüne yazılır. Unity Editor konumunu gerektiğinde `UNITY_EDITOR` ile belirtin. macOS'ta grafik oturumu gerekir.

| Profil | Simülasyon davranışı |
|---|---|
| First-time | Yeni kayıtla açılır, rehberi ve kampanya akışını izler. |
| Fast tapper | Büyük grupları tercih eder ve ilk üç bölümde uygun ikinci çıkışa beklemeden dokunur. |
| Planner | Önce dış katmanda aynı rengi bulunan grupları değerlendirir. |
| Explorer | Bölüm listesinden girer, kilitli çıkışı dener ve farklı öncelikle hamle seçer. |
| Low precision | Çıkış merkezinin yerine hücre kenarına yakın noktalara dokunur. |
| Interrupted | Belirli bölümlerde ayarları ve yeniden başlatma onayını açıp kapatır. |
| Low frame rate | Oyun mantığına 30 Hz zaman adımı uygular. |
| Completionist | Bölüm listesinden başlayıp kampanya sonu ve bölüm listesine dönüş dahil ilerler. |

Rota araması gerçek çekirdek kurallarını kullanır. Ardından hamleler Unity'nin kullanıcı etkileşiminde kullanılan yöntemle uygulanır ve oyun içi animasyon saati ilerletilir. Bu senaryolar gerçek insan oyuncu davranışını, dokunmatik donanımı veya iPhone kare hızını ölçmez. Animasyon görüntüleri belirli anlardan alınır.

`Summary.py` ile kampanya sonuçları Markdown tablosuna çevrilir.

```sh
python3 Tools/Playtest/Summary.py Builds/Playtest-...
```
