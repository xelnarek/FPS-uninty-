# Audyt jakości wizualnej i bezpieczeństwa — Ember Abyss 1.23.0

## Zakres i zasady

Ten audyt jest niezależny od implementacji Momentum Flow. Nie zmienia i nie powinien zmieniać:
- `PlayerController.cs`, `MotionRules`, sterowania, skoku, dashu ani limitów prędkości;
- `BodyCollisionRules`, kolizji gracza, przeciwników i pocisków;
- balansu fal, obrażeń, punktacji ani zapisu profilu.

Cel: poprawiać czytelność sceny, jakość obrazu, stabilność renderowania i dostępność bez pogarszania wydajności, sterowania ani rozpoznawalności zagrożeń.

## Stan bazowy potwierdzony w kodzie

- Wersja bazowa: **1.23.0**, commit `71e5cb92e231cba3f15f4c5054176dcfe2cdd9c0`.
- Trzy presety jakości renderowania: 0–2; osobne ustawienia cieni, MSAA, liczby świateł pikselowych i filtrowania anizotropowego.
- Na urządzeniach mobilnych działa adaptacyjny governor rozdzielczości; docelowe wysokości to 360 / 810 / 1080 px, a budżet renderowania mobilnego wynosi 2,4 mln pikseli.
- Istnieją trzy poziomy ciemności, światło kluczowe i kontrowe, mgła, cienie kontaktowe, tekstury normalne z fallbackiem, proceduralne materiały oraz ograniczone scenograficzne meshe.
- Jest przełącznik ograniczenia ruchu. Powidoki są wyłączane przy ograniczeniu ruchu; pulsowanie architektury również ma ścieżkę statyczną.
- HUD ma safe area, automatyczne rozmieszczanie napisów oraz testy kolizji napisów z kontrolkami dotykowymi.
- Scenografia dekoracyjna jest statyczna, łączona w batch'e i nie dodaje colliderów ani świateł.

## Ważne zastrzeżenie dotyczące CI

Weryfikacja ostatniego uruchomienia Actions dla bieżącego `main` (run 52762422475):
- testy reguł C# — **PASS**;
- job licencyjny — **PASS**;
- natywny build Unity — **SKIPPED**;
- smoke test uruchomionej gry — **SKIPPED**.

Dlatego zielony status całego workflow nie jest sam w sobie dowodem, że najnowszy natywny build i wszystkie 55 zrzutów zostały wykonane w tym konkretnym uruchomieniu. Do zatwierdzenia zmian wizualnych wymagany jest run z aktywnym Unity license, natywnym buildem i smoke testem. Nie wolno zastępować brakującego testu stwierdzeniem „zweryfikowano”.

**Uzupełnienie dowodów wydania 1.23.0:** dokładnie ta sama zawartość źródeł (tree `1ed5f336e4724511c808020daca7645868754269`) została zweryfikowana przez autoryzowany izolowany [run 52760077554](https://github.com/xelnarek/Lobo-gam-/actions/runs/52760077554). Kompilacje Windows i Android ARM64 oraz natywny smoke zakończyły się sukcesem po pojedynczej powtórce testu intro; 55 rzeczywistych kadrów QA, markery `GUIDE`, `DRESSING`, `VISUAL DEPTH`, `COLLISION BODIES`, `CAPTION COMPOSITOR` i `TRANSFER` zaliczone. To potwierdza wydanie bazowe, nie zastępuje nowego testu po zmianach ani pomiarów na fizycznym Androidzie. Własny workflow FPS nadal wymaga konfiguracji licencji, aby samodzielnie wykonywać natywne buildy.

## Najważniejsze ryzyka do sprawdzenia

### P0 — czytelność i bezpieczeństwo rozgrywki

1. **Sylwetki w ciemności**: na presetach ciemności 1 i 2 sprawdzić, czy krawędzie przeciwników, pociski, telegraphy i elementy areny nie zlewają się z mgłą ani tłem.
2. **Kontrast HUD**: sprawdzić tekst, paski PŻ, ostrzeżenia, cele i komunikaty na jasnych oraz ciemnych fragmentach sceny, także na ekranach o niskiej jasności.
3. **Brak zasłaniania celu**: napisy, ostrzeżenia krawędzi, boss cues, wskaźnik celu i dotykowe przyciski nie mogą zakrywać przeciwników ani siebie nawzajem.
4. **Ruch i błyski**: opcja ograniczenia ruchu musi wyłączyć dekoracyjne pulsowanie, powidoki i zbędne gwałtowne przejścia, ale nie może wyłączać czytelnych sygnałów bojowych.
5. **Kolor nie może być jedynym kodem**: słaby punkt, zagrożenie, aktywny unik i stan bossa powinny mieć również różnicę kształtu, obrysu, położenia lub animacji o ograniczonej intensywności.

### P1 — jakość obrazu

1. Sprawdzić stabilność ekspozycji i separację planów: podłoże / postać / przeciwnicy / architektura / horyzont.
2. Zweryfikować normal mapy i tekstury na urządzeniu docelowym; brak zasobu nie może powodować różowych materiałów ani błędów shaderów.
3. Porównać jakość presetów 0, 1 i 2 przy identycznym kadrze. Wyższy preset powinien poprawiać obraz, a nie zmieniać gameplay.
4. Sprawdzić krawędzie, migotanie cienkich elementów, aliasing i czytelność drobnych detali przy ruchu kamery.
5. Nie dodawać bloom, motion blur ani ciężkiego post-processingu bez pomiaru kosztu i testu czytelności pocisków.

### P1 — wydajność i stabilność

1. Rejestrować medianę i P95 czasu klatki po rozgrzaniu sceny, osobno dla menu, zwykłej walki i maksymalnego obciążenia.
2. Sprawdzić, czy governor mobilny nie przełącza rozdzielczości zbyt często; wymagane są testy spadku i odzyskiwania wydajności oraz brak oscylacji jakości.
3. Zweryfikować budżet 2,4 mln pikseli dla proporcji 16:9, 20:9 i bardzo szerokich ekranów.
4. Upewnić się, że obiekty scenografii nie generują colliderów, świateł ani pracy per-frame.
5. Wymagać braku wyjątków, błędów shaderów, brakujących zasobów i niekontrolowanego wzrostu pamięci.

## Macierz odbioru

| Obszar | Minimalny test | Kryterium zaliczenia |
|---|---|---|
| PC / jakość 0, 1, 2 | ten sam kadr i scena walki | rosnąca jakość bez zmiany mechaniki |
| Android / jakość 0, 1, 2 | 16:9 i 20:9, rozgrzana scena | brak oversamplingu, stabilny governor |
| Ciemność 0, 1, 2 | przeciwnik, pocisk, boss cue, arena | wszystkie zagrożenia rozpoznawalne |
| Ograniczenie ruchu | menu, walka, niski poziom poczytalności | brak dekoracyjnych powidoków/pulsowania; sygnały bojowe pozostają czytelne |
| HUD / safe area | 960×540, 1280×720, 1920×1080 | brak nakładania i ucięcia tekstu |
| Długie obciążenie | co najmniej 10 min | brak degradacji pamięci i rosnących błędów |
| Zasoby graficzne | pełne i brakujące tekstury opcjonalne | bez różowych shaderów i wyjątków |

## Kolejność dalszych prac

1. **Najpierw pomiary i materiał porównawczy** — zachować bazowe zrzuty i metryki dla tych samych scen oraz presetów.
2. **Następnie poprawki czytelności** — kontrast sylwetek, telegraphy, HUD i sygnały zagrożeń; bez zmiany mechaniki.
3. **Potem optymalizacja** — governor, koszt cieni, tekstury i batching; nie obniżać jakości globalnie, jeśli problem dotyczy tylko jednego urządzenia.
4. **Na końcu dodatki wizualne** — tylko jeśli mają mierzalną korzyść i przechodzą test wydajności oraz dostępności.

## Warunki scalania

- Nie dotykać plików ruchu ani kolizji, dopóki Momentum Flow jest implementowane w osobnej gałęzi.
- Każda poprawka wizualna ma mieć opis problemu, porównanie przed/po i wskazanie kosztu wydajnościowego.
- Testy reguł C# muszą przejść.
- Natywny build Unity i smoke test muszą być wykonane, a nie pominięte.
- Wymagane są zrzuty z PC i Androida, wszystkie trzy presety jakości oraz wszystkie trzy poziomy ciemności.
- Nie scalać zmian tylko dlatego, że kompilacja C# jest zielona.

**Wniosek:** baza 1.23.0 ma już rozbudowany system jakości, ograniczeń mobilnych i bezpiecznego HUD. Następny krok nie powinien polegać na dokładaniu efektów „na oko”. Najpierw trzeba zamknąć lukę w dowodach z natywnego CI, a potem poprawiać konkretne miejsca wykazane na zrzutach i metrykach.
