# Analiza portu wersji 2 do Ember Abyss

Porównanie z `xelnarek/FPS-unity-wersja-2-` (commit eb455077ec990f605eb77ce44754c9d120be1ff7) w zakresie gry, bez importowania natywnej aplikacji Android, identyfikatora pakietu, binariów APK, sekretów ani osobnego projektu LOBO.

| Obszar | Stan Unity po 1.7.0 | Dalszy kierunek |
|---|---|---|
| Ciemność, światła i retro render | Własny renderer Unity: trzy tryby ciemności, światło rękawicy, dynamiczna rozdzielczość i licznik FPS | Kontrola kontrastu na fizycznym Androidzie, ewentualny przełącznik CRT |
| Punktacja, rangi, medale, TOP 5 i statystyki pauzy | Przeniesione z zachowaniem oddzielnej ekonomii PD/pieczęci | Szczegółowa statystyka typów pokonanych demonów i historia przyczyn porażek |
| Sterowanie i ruch | Istnieją: skoki, unik, asysta celu, bezpieczna arena, 4 układy dotyku, czułość i przezroczystość | Konfigurowalny autofire, skala HUD, gamepad, haptics |
| Progresja i wyposażenie | Istnieją: Kuźnia, pięć talentów, pięć magicznych form, losowe dary, poziomy 1–4 | Więcej skinów i indywidualnych traili bez zmiany obrażeń; nie dublować obecnych talentów |
| Przeciwnicy i walka | 15 typów: dwa nowe taktyczne demony (pękacz i rycerz), aura ochronna kapłana; istnieją 2 bossy, pociski przeciwników, łowcy, ataki skokowe, kolejki i limity | Dodatkowe odrębne archetypy i fazy bossów bez powielania istniejących mechanik |
| Wydarzenia areny i rytm | 6 wydarzeń (dodano burzę klejnotów, szał roju i przeładowanie), 4 motywy fal, 5 etapów i bossowie | Ewentualne nowe tryby z aktualizacji Gemini po synchronizacji |
| Otoczenie | Istnieją: oryginalna arena, filary dekoracyjne, oznaczenie krawędzi, prolog | Niskie przeszkody do osłony wymagają osobnego sprawdzenia kolizji graczy, demonów, pocisków i przyciągania klejnotów |

Każda pozycja w dalszym kierunku jest zaległością, nie deklaracją wdrożenia. Zachować obecne save'y, podpis APK, działanie offline i własną tożsamość graficzną. Odróżniać mechanikę nową od mechaniki istniejącej pod inną nazwą; wydawać sprawdzone paczki, nie kopiować całego silnika Kotlin do Unity.
## Porównanie wersji 3 (495b9b2db27121cf6930d972b330014a45e60aef)

Repo `xelnarek/fps-versja-3-p.g` to rozwinięcie natywnego Kotlin/OpenGL, a nie projekt Unity. Kod źródłowy, nie test fizycznego APK, jest podstawą porównania.

| Obszar | Wersja 3 | Ember Abyss 1.7.0 / priorytet portu |
|---|---|---|
| Tryby | Survival, Boss Rush, dzienny seed | Brak dwóch dodatkowych trybów; oddzielne rekordy, uczciwy zapis i osobna logika etapów |
| Trudność | Normal, Hard, Nightmare, 4 klątwy | Brak wyboru poziomu trudności; nowy panel z realnym wpływem na walkę |
| Ewolucje | Per-form kill threshold i synergie | 5 form magicznych zamiast 4 w Kotlin; przenieść ideę ewolucji z przypisaniem trafień/zdobycia punktów do faktycznego czaru |
| Katalog i nagrody | Bestiariusz, 12 osiągnięć, tytuły | Wdrożono kartotekę 15 typów, liczniki, 12 osiągnięć, jednorazowe pieczęcie i wybór odblokowanego tytułu |
| Walka | Chrono-Dodge, afiksy żywiołów, aktywna premia kontrowania | Istnieją unik/kontra, 6 wydarzeń, dwa nowe taktyczne demony i aura; adaptacja time-slow na idealnym uniku, afiksy po osobnych testach |
| Grafika | Native/retro, CRT, 3 quality, FPS, proceduralne monolity | Unity ma domyślną ciemność i adaptacyjne skalowanie, własne modele oraz licznik FPS; brakuje opcjonalnego CRT i wyboru natywnego trybu renderowania |
| Sterowanie i audio | Wibracje, Auto Fire, Aim Assist, reverb, skala dotyku | Unity ma asystę i barierę, 4 układy, osobne formy i polskie nagrania; brak wibracji, automatycznego ataku (opcjonalny) i skali dotyku |

Rekomendowana kolejność: najpierw bestiariusz/osiągnięcia i personalizacja wyników albo odmienne tryby i trudności; potem ewolucje i synergie, na końcu opcjonalny CRT/haptics/sterowanie. Nie kopiować obcego APK ani zastępować własnego projektu.
## Nowy commit V3 111bc9dc808b32bf27883f7d4d23d9527c4246db

W kodzie 12 zmienionych plików: klasy bohaterów, ładowanie reliktów i wyposażenia, platformy skoku, adaptacyjny dźwięk, ulepszone VFX, HUD. Nie zmieniano muzyki w tym wydaniu. Klasy i platformy skoku wymagają osobnego zbilansowania i testów; nie są jeszcze wdrożone.

## 1.8.0 – Rytuał Strażników
Trzy tryby (Przetrwanie, Rytuał Strażników, Szept dnia), trzy poziomy trudności, odrębne lokalne TOP 5; dzienny seed UTC, bez porównywania różnych dni. Rytuał ma przemienne wejścia bossów, osobne cele etapów. Warianty nie nadpisują klasycznego rekordu. Dodano statyczne, cyklopowe monolity i sygile ponad mroczną areną (bez dodatkowych kolizji lub świateł). Dalsze: klasy, ewolucje, synergie, CRT opcjonalne.


V3 najnowszy commit 3b5083fa22523b944b2b3b9a838fabbb8e807370: dalszy director, proceduralne siatki, oświetlenie, pity power-upów. Osobny kandydat do audytu; nie przeniesiono surowego obcego kodu.


## Audyt pełnego V3, 3b5083f (78 plików)
Pobrano kompletny checkout referencyjny. Kod Kotlin/GL/Compose nie jest bezpośrednio zgodny z Unity C#.
- 6 klas: Łowca Cieni, Piromanta, Inkwizytor, Żniwiarz, Nekromanta, Alchemik. 12 węzłów reliktów i cztery gałęzie; zestawy klas i reliktów, odblokowania, rezonanse. Priorytet: unikalne, testowalne efekty dostosowane do naszych 5 form.
- 1.8.0: trzy tryby oraz poziomy trudności, odrębne wyniki, dzienny seed; własna rytualna architektura i trzy niskokontrastowe nastroje mgły (indygo, czerwień furii bossa, cyjan serii), bez utraty klasycznej opcji i statyczny kolor w trybie ograniczonego ruchu.
- V3: ulepszone losowe formacje i pity drop power-upów, limit serii identycznych afiksów, znaki żywiołów, modele z profilowanymi siatkami. Nasz EncounterDeck i 4 motywy już są; kolejne sensowne różnice to pity oraz afiksy.
- Kolejne odrębne paczki: klasy, relikty / zapisy zestawów, ewolucje czarów, klątwy, affix i bossowie, skoki i platformy, HUD i szczegółowy raport porażki, style i mobilne opcje. Każdy etap oddzielnie zweryfikować. Nie kopiować muzyki ani aplikacji binarnej.

## V3 jako baza funkcjonalna – decyzja 30.12
Parytet funkcji V3 jest wymogiem, nie tylko lista inspiracji. Zachować Unity i działający Android, własne animacje i modele, bez przepisywania działającego Main innym silnikiem.
Kandydat 1.9.0: sześć klas V3 i zachowany Wędrowiec ze starych zapisów; osobne rekordy wg klasy/trybu/trudności. Formy początkowe zgodne z naszym arsenałem, zdolności adaptowane: odnowienie uniku, premia obszarowa/słabe punkty, odnowienie tarczy i fala dusz, leczenie po zabójstwie, podwójne klejnoty. Zabezpieczenie krawędzi zawsze aktywne, widoczność znaku opcjonalna; naprawa pozycji także po upadku i wznowieniu. Kandydat wymaga natywnej weryfikacji.
