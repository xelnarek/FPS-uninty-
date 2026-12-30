# Ember Abyss V3 Preview 2 – 1.9.2

Osobny natywny wariant Kotlin/OpenGL, NIE Unity. Baza V3: `xelnarek/fps-versja-3-p.g@24e7e80a6bcd8f9223c296bc60a4dcc1d5a27e37`. Nie zmienia Unity Main ani oryginalnego V3. Patch jest samodzielny względem tego SHA i zawiera wcześniejsze poprawki 1.9.1.

## Odtworzenie
Sklonuj V3 na wskazanym SHA i zastosuj `git apply v3-24e7e80-ember-1.9.2.patch`. JDK 21, Gradle 9.3.1, Android SDK Platform 37.0 i Build Tools 36.0.0. Ustaw lokalne SDK, użyj właściwego prywatnego klucza testowego Preview 2 w debug.keystore; nie dołączaj klucza do repozytorium. 

`./gradlew :app:testDebugUnitTest --tests com.example.game.engine.ArenaBoundaryTest --tests com.example.game.engine.ArenaSecretTest --tests com.example.game.engine.BossEchoTest --tests com.example.game.engine.BossTacticalIntegrationTest :app:assembleDebug`

## Nowości
- Czwarty pełnoprawny archetyp bossa: Strażnik Zwierciadła (Echo Zimnych Gwiazd), czytelne cyjanowe/violetowe kręgi, dwa osobno zapowiedziane magiczne impulsy (nie instant), odrębna sylwetka z lustrzanymi aureolami oraz zmienna orbita.
- Seedowany cykl czterech bossów bez powtórki na styku cykli; zachowana zgodność podglądu następnego bossa i faktycznego spawnu. Pierwszy Władca Żaru jak wcześniej; później losowany porządek.
- Sekret II: Zakazany Glif ujawnia lustrzane echo po drugiej stronie areny; zbierane raz, dodatkowe klejnoty i relikt. Deterministyczny seed, bez naruszania wcześniejszych fal i bariery.
- Zachowano większą arenę (promień 27) i 3D księgę V3. Nowy identyfikator testowy `com.xelnarek.emberabyss.v3preview2` pozostawia poprzednią aplikację i zapisy nietknięte. 

## Weryfikacja
Gradle Android assembleDebug zakończony pomyślnie. Następny przebieg testów: 12/12, w tym 2 testy rzeczywistego kontrolera taktycznego potwierdzające oba impulsy i bezpieczny reset puli bossa. Weryfikacja archiwum, podpisu v2 i braku pozwolenia INTERNET. APK 21,042,622 B, versionCode 192, SHA-256 `1821aed12bf417e0fa75d68079477537e4761b5795fc178d0440d8cce0be8ca3`; ZIP 20,271,848 B, SHA-256 `180803fde6edf761d337fd777320b1532d549e2b297f9ab4624eb6639de1db9c`. Certyfikat Preview 2 SHA-256 `2114c16b1411d892d238f546580fa40bfb3fcead86079a66db84f0bb72d588ac`. Poprzedni podpis Preview 1 niedostępny po odtworzeniu środowiska; nowy klucz testowy zachowano prywatnie, poza repo. Nie testowano na fizycznym telefonie.
