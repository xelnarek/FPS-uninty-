# Analiza portu wersji 2 do Ember Abyss

Porównanie z `xelnarek/FPS-unity-wersja-2-` (commit eb455077ec990f605eb77ce44754c9d120be1ff7) w zakresie gry, bez importowania natywnej aplikacji Android, identyfikatora pakietu, binariów APK, sekretów ani osobnego projektu LOBO.

| Obszar | Stan Unity po 1.5.1 | Dalszy kierunek |
|---|---|---|
| Ciemność, światła i retro render | Własny renderer Unity: trzy tryby ciemności, światło rękawicy, dynamiczna rozdzielczość | Kontrola kontrastu na fizycznym Androidzie, ewentualny przełącznik CRT |
| Punktacja, rangi, medale, TOP 5 | Przeniesione z zachowaniem oddzielnej ekonomii PD/pieczęci | Szczegółowa statystyka typów pokonanych demonów i historia przyczyn porażek |
| Sterowanie i ruch | Istnieją: skoki, unik, asysta celu, bezpieczna arena, 4 układy dotyku, czułość i przezroczystość | Konfigurowalny autofire, skala HUD, gamepad, haptics |
| Progresja i wyposażenie | Istnieją: Kuźnia, pięć talentów, pięć magicznych form, losowe dary, poziomy 1–4 | Więcej skinów i indywidualnych traili bez zmiany obrażeń; nie dublować obecnych talentów |
| Przeciwnicy i walka | Istnieją: 13 typów, 2 bossy, łowcy, przywołujący kapłan, ataki skokowe, kolejki i limity | Wyraźnie odrębne kamikaze z zapowiedzią, rycerz z kierunkową gardą, aura ochronna kapłana, pociski przeciwników |
| Wydarzenia areny i rytm | Istnieją: 3 wydarzenia, 4 losowane motywy fal, 5 etapów i bossowie | Burza klejnotów, szał roju, przeładowanie z niezależnym balansem; nie kopiować wszystkich parametrów bez testu |
| Otoczenie | Istnieją: oryginalna arena, filary dekoracyjne, oznaczenie krawędzi, prolog | Niskie przeszkody do osłony wymagają osobnego sprawdzenia kolizji graczy, demonów, pocisków i przyciągania klejnotów |

Każda pozycja w dalszym kierunku jest zaległością, nie deklaracją wdrożenia. Zachować obecne save'y, podpis APK, działanie offline i własną tożsamość graficzną. Odróżniać mechanikę nową od mechaniki istniejącej pod inną nazwą; wydawać sprawdzone paczki, nie kopiować całego silnika Kotlin do Unity.