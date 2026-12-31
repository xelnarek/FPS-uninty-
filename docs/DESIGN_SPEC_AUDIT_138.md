# Audyt specyfikacji produkcyjnej — kierunek po 1.37

Baza: natywna Unity 6 (6000.6.12f1), URP 17.6, uGUI, Windows offline i Android IL2CPP ARM64. Nie tworzymy drugiego projektu ani nie mieszamy z WebGL/Adventure 3D. Specyfikacja AI Studio jest kierunkiem rozwoju, nie powodem do usuwania istniejących klas, perków, zapisów i sprawdzonego pipeline.

| Obszar | Już działa | Kolejne partie |
|---|---|---|
| Render, wydajność | URP, HDR FP16/ACES, bloom, PBR, autogovernor, desktop Ultra/SSAA, SMAA/FXAA, własne shadery | Profil pomiarowy Android i PC, oszczędny POM, czytelne krawędzie modeli; backend DX12/Vulkan dopiero po testach, D3D11 pozostaje działającym Windows |
| HUD i sterowanie | Safe area, cztery układy dotyku, drag z przycisku strzału, osobna kamera, wskaźnik FPS, wygodne przyciski, liczby realnych obrażeń, bezpieczne napisy | 1.38: semantyka HP/Obłędu/ALT, rzeczywiste powiadomienia i przydatne opisy synergii; następnie kolejka komunikatów i kołowe cooldowny, pozostawienie przełączalnej asysty celowania |
| Core | 7 klas, 5 form broni + ewolucje, alternatywne czary, unik, pęd, poczytalność, 20 przeciwników, pakt, fizyczne trafienia | Warunki odnowienia i okno odzysku HP z testami; osobny rytuał Dzwonu po sprawdzeniu zależności fabularnych, bez fałszywych opisów |
| Dary i progresja | 15 perków, 7 synergii, procedury kontraktów, klasy/ult, sklep, mistrzostwo i osiągnięcia | 1.38: 2 mechaniczne synergie (dłuższe spowolnienie i jednorazowe leczenie po idealnym uniku); później rozgałęzienia Astrolabium, z zapisem i kosztami |
| Świat i wrogowie | Katedra, Otchłań, Zatopione Miasto (3 scenografie tego samego pola walki), 10 zdarzeń, minibossy/bossowie, pieczęcie etapów, lore | Faktyczne Akty i odrębne mechaniki, portale i ekstrakcja, boss wielofazowy, test wzajemnego zabicia |
| Audio i cutscenki | Nagrany narrator, prolog w silniku, film startowy jako dekoderowo niezależne klatki + dźwięk, dźwięki przestrzenne | Rozdzielanie warstw i priorytetów, opcjonalne szepty i haptyka; nie zastępujemy stabilnego intro ciężkim MP4 |
| Profil i dostarczanie | Offline, eksport profilu z kontrolą integralności, CI i stały podpis APK, Windows ZIP/instalator | Wersjonowanie dalszych drzewek i migracji, test rzeczywistego rozpakowania; nowe pakiety tylko po zaliczeniu testów |

Priorytet: mała partia, testy reguł C#, native Windows/Android, rzeczywisty smoke, brak regresji poprzednich funkcji. Fizyczna wydajność Androida wymaga rzeczywistego urządzenia. Funkcje wymienione w kolumnie „Kolejne partie” nie są deklarowane jako wdrożone.
## Etap 1.39 (kandydat)
- HealthRally: ograniczona ostatnia rana, 2,5 s, realne trafienia, widoczny pasek; testowane niezależnie od 1.38. Kolejny etap: Dzwon bojowy; później przejścia między aktami.

## Etap 1.40 (kandydat)
- Dzwon bojowy: osobne ładowanie, 7 m, 8 pkt poczytalności, zatrzymanie zwykłych wrogów i znak elit/bossów, własny HUD, bez duplikacji BellHunt. Rozbudowa klasowych wariantów Dzwonu w późniejszym etapie.

## Etap 1.41 (kandydat)
- Odrębny tryb Pielgrzymka z rzeczywistymi bossami i fizycznymi portalami; 3 istniejące scenografie, odrębne bramki wygranej/ryzyka, atomowe usunięcie wrogich pocisków i odrębny ranking. Nie udajemy jeszcze czwartej odrębnej mapy; Biblioteka i jej unikatowe pułapki są kolejnym etapem.
