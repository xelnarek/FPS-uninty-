# EMBER ABYSS — FPS arena survival

Oryginalny projekt Unity 6, osobny od LOBO. Mroczna stylizowana arena, magiczne pociski, przeciwnicy fantasy, kryształowy system progresji i wynik czasowy. Bez logowania, sieci, mikropłatności lub zewnętrznych usług podczas gry.

## Sterowanie
| PC | Funkcja |
| --- | --- |
| WASD, mysz | ruch i obrót |
| Spacja | skok |
| Krótki LPM / przytrzymanie | salwa / strumień |
| PPM, E lub Shift | magiczny atak naprowadzany od poziomu 3 |
| R / Escape | restart / pauza |

Na Androidzie: osobne obszary ruchu i kamery, przyciski FIRE, HOMING, JUMP i R. Zbieranie klejnotów odbywa się pomiędzy salwami. Cztery poziomy mocy i zapis najlepszego czasu lokalnie.

## Uruchomienie i kompilacja
Otwórz projekt w **Unity 6000.6.12f1** z modułami Windows Build Support (Mono) oraz Android Build Support (SDK/NDK i OpenJDK).
Otwórz `Assets/Scenes/Arena.unity` i wybierz Play. Scena oraz efekty są montowane przez kod przy uruchomieniu.
Menu **Tools → Ember Arena → Build Windows portable** tworzy `Builds/Windows/EmberAbyss.exe` i katalogi danych. Polecenie `python scripts/package-windows.py` pakuje prawdziwy build do ZIP z sumą SHA-256. Rozpakuj cały katalog i uruchom EXE. Nie potrzebujesz Unity ani połączenia do gry.
Menu **Build Android APK** tworzy `Builds/Android/EmberAbyss.apk` (ARM64, Android 8+); instalacja wymaga zgody Androida na instalację spoza sklepu.
Opcjonalny WebGL nie jest wymagany do gry offline.

Testy logiki niezależnej od Unity: `dotnet run --project Tests/RulesTests.csproj`.
Paczka źródłowa nie jest binarnym wydaniem gry. Gotowe wydanie powstaje dopiero po udanej kompilacji Unity i sprawdzeniu artefaktów.
