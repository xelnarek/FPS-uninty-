# EMBER ABYSS — kierunek jakości wizualnej i technologia

## Decyzja architektoniczna
Nie mieszamy równocześnie HDRP, URP i Unreal: jeden projekt Unity 6.6 pozostaje w URP 17.6, a Blender służy do autorskiej geometrii, tekstur i bake'ów materiałów. Profile jakości rozdzielają koszt technologii. Unity wymaga kompatybilnych assetów i kodu przy zmianie pipeline, więc nie przenosimy w ciemno HDRP ani nie kupujemy pakietów.

## Stan i praktyczna partia 1.42
- Już jest: HDR FP16/ACES, Bloom, PBR albedo/normal/packed, adaptacyjna rozdzielczość, SMAA/FXAA Android, 4K cienie Ultra, proceduralne niebo/mgła i kontaktowe cienie, animowane modele i pooling. Są to faktyczne systemy, nie marketingowe opcje.
- Nowość: istniejący URP renderer z rzeczywistym ScreenSpaceAmbientOcclusion (half-res, DepthNormals, bilateral blur), włączany tylko na PC Ultra; nie dokładamy jego pasm na telefonach. Dokładna height map WetBasalt regenerowana z tych samych deterministycznych danych co albedo/normal, stock URP parallax .026 w Ultra — **nie** POM ani ray-tracing. PBR floor również w Katedrze. 4K shadow map, wyższe filtrowanie miękkich cieni i rzucanie cieni przez cztery zbatczowane grupy architektury na PC Ultra; HDR i pozostałe ustawienia pozostają kompatybilne.
- Biblioteka: jeden statyczny batch 8 autorskich modułów, 18 816 trójkątów łącznie, albedo 1K i normal 512, wyłącznie poza fizycznym dyskiem. Oddzielny sygnał Archiwum. Ulepszone karapaksy wrogów i pojedynczy renderer osłony Rycerza.

## Kolejność następnych jakościowych etapów
1. Na prawdziwym PC porównawcze 60-sekundowe rozgrywki, frame time GPU/CPU, 1% lows, liczba rendererów i pamięć. Pomiary na fizycznym Androidzie oddzielnie. Nie interpretować FPS podczas automatycznych screenshotów jako normalnego FPS.
2. Dalsze PBR atlasy, materiał metalu z kontrolowanym odbiciem środowiska (lokalny, niedynamiczny cubemap/reflection probe), więcej autorskich detali modeli i normal map. LOD oraz uproszczone wersje mobilne. Profilowane Screen-space effects zamiast niestabilnych mieszanek silników.
3. Osobna ścieżka badawcza PC dla Forward+/Deferred lub rozwiązań GI z probe volumes; testy z realnymi shaderami i wydajnością. Nie przełączać produkcji bez korzyści potwierdzonej na sprzęcie. Na telefonie zachować Forward i ograniczyć wiele pełnoekranowych passów.
4. Architektura żyjąca, Biblioteka jako pełny akt, odrębne modele bossów, animacje śmierci, profilowana szeroka rozgrywka. Atmosfera i odrębny styl świata są ważniejsze niż samo zwiększenie liczby wielokątów. Nie obiecujemy identycznej jakości budżetowej AAA na każdym telefonie.

## Dokumentacja Unity (zweryfikowana)
- https://docs.unity3d.com/6000.1/Documentation/Manual/srp-setting-render-pipeline-asset.html — aktywny SRP i kompatybilność.
- https://docs.unity3d.com/ja/current/Manual/xr-untethered-device-optimization.html — koszt pełnoekranowych passów, SSAO i deferred na tiled GPU.
- Lokalny pakiet URP 17.6: ScreenSpaceAmbientOcclusion.cs i Lit.shader — konkretne API feature oraz `_PARALLAXMAP`.