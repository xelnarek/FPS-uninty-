# Ember Abyss – kierunek 2.0 (Android / Unity)

Stan bazowy: Unity 1.10.2, Main `d095e9918e5b1c18ab9bb5faf195c06dcdf7b1f3`. Natomiast V3 Kotlin i LOBO Adventure 3D są odrębnymi projektami. Nie importujemy do tej gry ich kodu bez przemyślanej adaptacji. Podpis APK Unity ma pozostać zgodny z wydaniami 1.9.0 i 1.10.1 (com.xelnarek.emberabyss); nie publikujemy klucza ani nie wymuszamy odinstalowania.

## Etap 1 – grywalność
- 1.11.0: pięć rzeczywistych, aktywowanych w próbie ewolucji istniejących form na podstawie kombinacji darów, przewodnik w arsenale, wskazanie domknięcia kombinacji, unikatowe zachowanie pocisków i testy resetu/puli. Trzy dobrowolne pakty z jawnymi kosztami w tej samej próbie. 1.12.0: sześć aktywnych Ultimate z licznikiem mocy. 1.13.0: trzy mutacje elit z osobnym RNG, limitem i stawką nagród. Dalsza praca: balans PD / trudności, dodatkowe klątwy i osobne zdolności o krótszym cooldownie. Nie traktować tego etapu jako ukończonego bez testów rzeczywistej rozgrywki i APK.
- Już istnieją: 6 klas + Wędrowiec, 11 darów, trzy sygnety, 4 formy specjalne, podstawowe kombinacje piętna i zmiany formy, sklep PD, poziomy, bestiariusz, wydarzenia i tryby. Nie dublować.

## Etap 2 – klimat
Poczytalność (czytelne rozróżnienie halucynacji od obrażeń, możliwość ograniczenia efektów), bóstwa obserwujące z zewnątrz, żywa architektura, wielofazowi bossowie, sekrety i historia. Istnieje już mgła 3D i rytuał Lewiatana; nowe mechaniki nie zastępują działających.

## Etap 3 – areny
Katedra Otchłani (ołtarze), Zatopione Miasto (przypływy), Biblioteka Szaleństwa (zmienna geometria), Serce Lewiatana (pulsujące pułapki), Czarny Kosmos (grawitacja). Wspólny bezpieczny obrys, odzyskanie po spadnięciu, sprawdzenie spawnów i ścieżek dla każdej areny.

## Etap 4 – oprawa
Więcej rozpoznawalnych sylwetek i zachowań, animowane dłonie, ograniczona budżetowo dynamika świetlna, efekty pokonania zależne od formy, wejścia bossów, interaktywne menu 3D. Zachować czytelność, tryb ograniczonego ruchu i dostępność na ekranie dotykowym.

## Etap 5 – technologia (ciągła)
Prawdziwy pomiar FPS na fizycznym Androidzie, budżety baterii/pamięci i puli, rozkład sterowania, kompatybilny podpis APK, kopie/zapisy postaci i test migracji. Automatyczny licznik FPS nie jest dowodem testu fizycznego urządzenia.

- 1.14.0: lokalne filmowe intro dostarczone przez autora, przed menu, bez zmieniania prologu fabularnego; Main, natywne Android/Windows i 45 ujęć QA potwierdzone. Podpis APK z chmury różni się od wcześniejszego.
- 1.15.0: poczytalność w próbie, izolowane powidoki, szum oddechu, łagodny tint, odzyskanie po walce, jawny koszt magnesu. Wyłączenie efektów i tryb ograniczonego ruchu nie zmieniają reguł. Natywne testy przed scaleniem.

- 1.16.0: dwa ogromne, animowane Obserwatory Wieczności poza obszarem rozgrywki, których reakcja na czas i poczytalność pozostaje wyłącznie wizualna. Brak nowych koliderów, świateł i spawnów. Oględziny natywne przed scaleniem.

- 1.17.0: lokalne pomiary tempa rozwoju i płynności: pierwszy dostępny przepis ewolucji, gotowość/użycie Ultimate, PD z 60/120/180 sekund, P50/P95 ostatnich 1024 klatek i udział spóźnionych klatek. Bez zmiany ekonomii i zapisów; fizyczny Android nadal wymaga pomiaru.

- 1.18.0 (w przygotowaniu): żywa katedra, rozgałęzione naczynia na 12 filarach i łukach, jeden mesh i shader. Płynny oddech i światło bez nowych lamp; zatrzymane animacje w niskiej jakości i z ograniczeniem ruchu. Weryfikacja rzeczywista po 1.17.0.

- 1.19.1 (w przygotowaniu): dynamiczne rozmieszczenie napisów Dzwonu i ostrzeżenia krawędzi w obszarze bez przycisków; testy czterech układów dotykowych i obszaru z wcięciami. Kontrolki nie zmieniają położenia.

- 1.20.0 – Echo postaci. Przenośna kopia profilu, podgląd importu i lokalne cofnięcie. Osobny test odrzucania uszkodzonych danych oraz test natywnego interfejsu. Do weryfikacji pozostaje schowek na fizycznym telefonie i stały podpis przyszłych wydań Androida.

- 1.20.1 (w przygotowaniu): test i reflow napisów także w końcowym compositorze QA; jawna rezerwa koła joysticka, napisów RUCH/KAMERA oraz dynamiczne odświeżanie przy przesuwaniu gałki. Bez zmian mechaniki i profilu.

- 1.21.0 (scalone, native QA zaliczone): oprawa „Głębia katedry” – ciepłe światło główne, chłodne kontury, ograniczona długość i jakość prawdziwych cieni, miękki kontakt wrogów z podłożem bez nowych źródeł światła. Wygładzone współdzielone siatki, spójne UV, 1024 px importowane materiały czaszki i metalu, 256 px proceduralne; Android 810/1080 przy limicie 2,4 mln pikseli i istniejącym automatycznym skalowaniu. Zachować 18 identyfikatorów wrogów oraz stare profile.


- 1.23.0 (integracja, weryfikacja): scenografia katedry — tkane chorągwie, zawieszone łańcuchy z relikwiarzami, niskie odłamki kamienia i pęknięcia posadzki. Siedem statycznych batchy, bez kolizji, dodatkowych lamp i kosztu per-frame; smoke marker sprawdza kompletność dekoracji.
- 1.23.0 (integracja, weryfikacja): oddzielne obrysy kolizyjne uzbrojonych wrogów i segmentów stonogi; ciągły sweep kapsuły bohatera Ember Abyss, z przesuwaniem po krawędzi i istniejącą obsługą obrażeń. Rozdzielanie wrogów w trzech ograniczonych przebiegach, przeciwne magiczne pociski przechwytują się bez nagrody, własne salwy i celowo przebijające czary zachowane. Brak zmian identyfikatorów i schematu profilu.
