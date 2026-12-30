# Aktywne zdolności sześciu klas – 1.12.0

> **For agentic workers:** verify each action, test-driven-development and executing-plans.

**Goal:** zebrana w próbie moc pozwala klasie wykonać wyróżniający ją, jednokrotny atak lub obronę.
**Architecture:** czyste reguły ładowania i resetu w ArenaRules.cs, GameLoopManager wykonuje efekty istniejącymi pulami i reliktami; ArenaHud pokazuje stan, klawiatura U oraz MobileHoldTrigger aktywują to samo wejście.
**Spec:** docs/ROADMAP-2.0.md. Bazuje na gałęzi 1.11.0, lecz nie zmienia jej PR.

- Wędrowiec pozostaje bez Ultimate. Klasy 1–6, ładowanie: +6 zwykłe pokonanie, +30 boss, +2 fizyczny klejnot (nie mnożyć Alchemikiem), maks. 100. Wydanie tylko w aktywnej rozgrywce i reset na początek kolejnej próby. Bez zmian profilu.
- Łowca: odnowienie uniku, Haste i Veil; Piromanta: osiem magicznych kul radialnych; Inkwizytor: rezerwa tarczy i 3 lance; Żniwiarz: +35 PŻ i wachlarz dziewięciu sierpów; Nekromanta: fala czyszcząca wrogie pociski do 10 m, bliskie trafienia i grawitacja; Alchemik: sześć fizycznych klejnotów w bezpiecznym obrysie i grawitacja. Wykorzystaj istniejące pule, nie dodawaj nieskończonych spawnów ani nowych świateł.
- Stan HUD aktualizuje się po zdobyciu i użyciu, na dotyku aktywny przycisk z indeksem ładowania. Nazwy i opis każdej klasy dostępne w wyborze klasy. Nie zmieniaj działania ataku/homingu/klas bazowych ani osłony krawędzi. Ograniczony ruch respektowany.
- [ ] Test reguł czerwony: niepełna moc, cap, wyczerpanie, unikatowe klasy, reset, invalid.
- [ ] Reguły i test .NET zielony.
- [ ] Runtime: jedno wspólne wejście dla U i dotyku, sześć efektów; w native smoke test użycia każdej klasy, rzeczywiste HP/pula/relikty, fizyczny klejnot pojedynczo, restart, blokada pauzy. 43 ujęcia łącznie.
- [ ] CI, draft PR zależny od #26. Nie scalać ani nie oznaczać APK gotowym bez testu Unity i poprzedniego podpisu.
