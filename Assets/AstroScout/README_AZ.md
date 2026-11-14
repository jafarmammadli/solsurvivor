# ASTRO SCOUT — kiçik astronavtın kəşfləri (Unity prototipi)

Uşaq astronavt və robot köməkçisi Bip Ayda, Marsda, Avropada və Titanda gəzir, 24 real kəşf tapır. Hər kəşfdən sonra qısa öyrədici animasiya çıxır. Oksigen, enerji və radiasiya oyunçunu seçim etməyə məcbur edir: uzağa getsən daha çox tapırsan, amma vaxtında bazaya qayıtmalısan.

## Unity-də açmaq

1. Unity 6 (6000.3 LTS), şablon **Universal 3D**.
2. `Assets/AstroScout` qovluğunu layihənin `Assets` qovluğuna köçür.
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
| `Scripts/Core` | Oyunun axını, missiya qaydaları (oksigen/enerji/radiasiya), mətnlər (AZ/EN), real faktlar və mənbələr, səslər |
| `Scripts/World` | Relyef, 4 dünya, modellər, effektlər (toz burulğanı, buxar fontanı, metan yağışı), Günəş sistemi xəritəsi, raket səyahəti |
| `Scripts/Player` | Astronavt (model, animasiya, fizika — hər dünyanın real cazibəsi), robot Bip, kamera |
| `Scripts/UI` | Menyular, HUD, toxunuş idarəsi, kəşf kartları və öyrədici animasiyalar |
| `Shaders` | 3 sadə URP şeyderi (səma, unlit, holoqram) |
| `Editor` | Yalnız redaktor üçün: test körpüsü və build üçün material hazırlığı. Silinə bilər |

## Qeydlər

- **Real rəqəmlər** (cazibə, radio gecikməsi, temperatur, radiasiya və s.) NASA, ESA və elmi məqalələrdəndir; hər kartda mənbə yazılıb.
- **AI qeydi:** kod və mətnlər Claude (AI) ilə yazılıb. Space Apps formunun "Use of Artificial Intelligence" hissəsində qeyd edin. Oyunda NASA loqosu və bayraq yoxdur.
- **Space Apps qaydası:** yarışa təqdim olunan layihəni 14 noyabrda başlamaq lazımdır. Bu prototipi nümunə və plan kimi saxlayın.
- Şrift: Nunito (SIL Open Font License) — `Resources/Fonts/Nunito_OFL.txt`.
