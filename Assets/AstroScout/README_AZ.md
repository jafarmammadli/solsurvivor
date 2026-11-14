# SolSurvivor (oyundakı ad: ASTRO SCOUT) — kiçik astronavtın kəşfləri

Uşaq astronavt və robot köməkçisi Bip Ayda, Marsda, Avropada və Titanda gəzir, 24 real kəşf tapır. Hər kəşfdən sonra qısa öyrədici animasiya çıxır. Oksigen, enerji və radiasiya oyunçunu seçim etməyə məcbur edir: uzağa getsən daha çox tapırsan, amma vaxtında bazaya qayıtmalısan.

Oyunun dili yalnız ingiliscədir. Hakimlər üçün ingiliscə təsvir repo-nun kökündəki `README.md` faylındadır; bu fayl onun qısa Azərbaycan dilində qarşılığıdır.

## Canlı NASA məlumatı (DONKI)

Oyun açılanda NASA-nın DONKI kosmik hava bazasından son 30 günün ən güclü Günəş alışmasını (məsələn, M3.5) götürür. Aydakı Günəş fırtınası bu real hadisəyə görə qurulur:

- alışmanın sinfi fırtınanın radiasiyasını (zəif alışmada təxminən 5 dəfə, güclü X sinfində 10 dəfəyə qədər) və xəbərdarlıq vaxtını təyin edir;
- xəbərdarlığın altında hadisə yazılır: "Real flare: M3.5 on 5 Nov 2026 (NASA DONKI)" və "LIVE NASA DATA" nişanı;
- Bip alışma siniflərini izah edir (A, B, C, M, X — hər hərf əvvəlkindən 10 dəfə güclüdür).

Oyun heç vaxt şəbəkəni gözləmir. İnternet yoxdursa, son saxlanmış nəticə, o da yoxdursa, oyunun içindəki real hadisə (3 oktyabr 2024, X9.0) işlədilir və nişanda "saved data" yazılır.

## Unity-də açmaq

1. Unity 6000.3.22f1 (Unity 6.3 LTS, URP) qur.
2. Bu repo-nu Unity Hub-da aç.
3. İstənilən səhnəni aç və **Play** bas. Oyun özü qurulur (prefab, səhnə ayarı lazım deyil).

Layihədə **Input System** aktivdirsə (Unity 6 şablonlarında belədir), oyun onu istifadə edir. Köhnə Input Manager-də də işləyir.

## İdarəetmə

| Kompüter | Telefon |
| --- | --- |
| WASD / oxlar — yerimək, Shift — qaçmaq | Sol tərəfdə joystik (kənara qədər çək — qaçış) |
| Boşluq — tullan, havada saxla — jetpak (Titanda süzülmə) | Sağda tullanma düyməsi |
| E — skan | SKAN düyməsi (kəşfin yanında çıxır) |
| Siçanı sürüşdür / sağ düymə — kamera, təkər — yaxınlaşdırma | Ekranı sürüşdür — kamera, iki barmaq — yaxınlaşdırma |
| Esc — pauza | Sağ yuxarıda pauza düyməsi |

## Fayllar

| Qovluq | Nə var |
| --- | --- |
| `Scripts/Core` | Oyunun axını, missiya qaydaları (oksigen/enerji/radiasiya), mətnlər (ingiliscə), real faktlar və mənbələr, NASA DONKI sorğusu, səslər və musiqi (hamısı kodla yaradılır) |
| `Scripts/World` | Relyef, 4 dünya, modellər, effektlər (toz burulğanı, buxar fontanı, metan yağışı), Günəş sistemi xəritəsi, raket səyahəti |
| `Scripts/Player` | Astronavt (model, animasiya, fizika — hər dünyanın real cazibəsi), robot Bip, kamera |
| `Scripts/UI` | Menyular, HUD, toxunuş idarəsi, kəşf kartları və öyrədici animasiyalar |
| `Shaders` | 3 sadə URP şeyderi (səma, unlit, holoqram) |
| `Editor` | Yalnız redaktor üçün: test körpüsü və build üçün material hazırlığı. Silinə bilər |

## Komanda

| | Hissə |
| --- | --- |
| Hüseyn | Oyun mexanikası: missiya qaydaları, oyunçu, yaddaş, DONKI sorğusu |
| Seymur | Dünyalar və görüntü: relyef, səma, effektlər, xəritə, raket səyahəti |
| Cəfər | İnterfeys, məzmun və təqdimat: HUD, kartlar, animasiyalar, səs, mətnlər |

## Qeydlər

- **Real rəqəmlər** (cazibə, radio gecikməsi, temperatur, radiasiya və s.) NASA, ESA və elmi məqalələrdəndir; hər kartda mənbə yazılıb.
- **AI qeydi:** kod və oyundakı mətnlər Claude (AI) ilə yazılıb, komanda yoxlayıb. Şəkil, video və səs faylları AI ilə yaradılmayıb: modellər, teksturalar, səslər və musiqi oyunun öz kodu ilə yaranır. Bunu Space Apps formunun "Use of Artificial Intelligence" hissəsində yazırıq. Oyunda NASA loqosu və bayraq yoxdur.
- **Space Apps qaydası:** yarışa təqdim olunan layihəni 14 noyabrda başlamaq lazımdır, bu prototip isə ondan əvvəl başlayıb. Təşkilatçılardan soruşmaq və formda düzünü yazmaq lazımdır.
- Şrift: Nunito (SIL Open Font License) — `Resources/Fonts/Nunito_OFL.txt`.
