# Elitarne mutacje – 1.13.0

> **For agentic workers:** test-driven-development and executing-plans, verify each stage.

**Goal:** losowy wariant taktyczny normalnego wroga z rozpoznawalnym symbolem, nie dodatkowy spam.
**Architecture:** osobny deterministyczny EliteDeck w ArenaRules.cs, SpawnDirector przy uwalnianiu normalnej kolejki, EnemyBase i istniejące pule. Mutacja nie dotyczy bossów ani przywołanych jednostek.
**Spec:** docs/ROADMAP-2.0.md. Zależne od PR #27, nie modyfikuje go.

- Dopuszczone SkullI, SkullII, Spider, RiftMoth. Od 45 s maksymalnie jedna elita, od 120 s maksymalnie dwie. Szansa 12–28% zależna od czasu i trudności, gwarancja najpóźniej szóstej kwalifikującej się próby. Bez powtórki mutacji bezpośrednio po poprzedniej. RNG osobne, bez zmiany zwykłych fal.
- Pancerna: +65% HP, −8% tempa ruchu, złota bryła. Szalona: +20% HP, +18% tempa, cyjanowe ostrze. Krwawa: +35% HP, +25% obrażeń kontaktowych, czerwony znak. Każda +2 fizyczne klejnoty dopiero po pokonaniu. Pierścień i różne kształty, bez nowych dynamicznych świateł. Początkowa zapowiedź 1,20 s; pełne czyszczenie stanu puli.
- [ ] Test reguł czerwony: deterministyczność, cap, czas, brak elit dla innych rodzajów, pity, rozkład i brak powtórzeń, współczynniki i wartości skrajne.
- [ ] Implementacja i testy .NET green.
- [ ] Test native: rzeczywisty zmutowany model, odporność i bonus klejnotów, cap, odzyskanie obiektu jako normalny, krwawy kontakt z bohaterem, HUD; 44 ujęcia łącznie.
- [ ] Po #27 retarget do Main, Unity/CI i Android, podpis zgodny z wydaniami 1.10.1/1.11.0.
