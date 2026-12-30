# Ember Abyss V3 Preview (oddzielny wariant natywny Android)

Wydanie 1.9.1-v3-preview, code 191. Baza: xelnarek/fps-versja-3-p.g commit 24e7e80a6bcd8f9223c296bc60a4dcc1d5a27e37. To nie jest port Unity. Gałąź Main Unity oraz PR #24 są niezależne; ten katalog służy wyłącznie do odtworzenia natywnego preview.

## Odtworzenie
1. Sklonuj repo V3, checkout wskazanego SHA.
2. Zastosuj `git apply v3-24e7e80-ember-1.9.1.patch`.
3. Użyj JDK 21, Gradle 9.3.1, Android SDK Platform 37.0 i Build Tools 36.0.0. Ustaw lokalny SDK w local.properties. Wygeneruj własny debug.keystore lub użyj legalnie posiadanego podpisu preview. Nie dołączaj klucza do repo.
4. `./gradlew :app:testDebugUnitTest --tests com.example.game.engine.ArenaBoundaryTest --tests com.example.game.engine.ArenaSecretTest :app:assembleDebug`.

## Zmiany
- Baza V3: interaktywna księga 3D bestii i arsenału, odsłuch, ewolucje, ulepszone siatki i efekty, istniejące sześć klas i drzewo reliktów.
- Promień areny 24→27, powierzchnia +26.6%, wspólna stała dla fizyki, siatek i znaczników; późniejsze fale rozłożone szerzej.
- Testowany wspólny bezalokacyjny mechanizm bariery, również niepoprawne współrzędne i odzyskanie pionowe po upadku.
- Jeden deterministyczny sekretny glif na rundę; zbierany raz, trzy fizyczne klejnoty, odrębny RNG od fal.
- Odrębny identyfikator com.xelnarek.emberabyss.v3preview (stare zapisy Unity nie są modyfikowane), brak INTERNET.

## Weryfikacja
Kompilacja Android zakończyła się sukcesem, 6/6 testów Kotlin/Gradle. Podpis APK v2 zweryfikowany; certyfikat SHA-256 7ed948936b4b90b89f7b0151b39f8626687190b58bc74cc45a5a574ae11c3971. APK 21,026,234 B SHA-256 5551b732561f3302d956320c0cb43ff76bccd77499d24543d3a63fe605bab54d; ZIP 20,267,550 B SHA-256 7ebf8a2c8ac57eeb0fdf6c863c8a182f9bd6df7adefed759ab4e07ff0315d8d4. Pakiet dostarczono w rozmowie. Nie przeprowadzono testu na fizycznym telefonie. Nie publikować kluczy ani binariów w gałęzi Unity.
