# Statystyki tempa próby i pomiar klatek (1.17.0)

**Cel:** zebrać dane do uczciwego balansu nagród i klas oraz pokazać stutter, bez zmieniania nagród na ślepo.
**Zakres:** C# / Unity; wyłącznie Ember Abyss, bez sieci, zmian formatu zapisu i dodatkowych zasobów. Istniejące zasady, FPS i HUD zachować.
**Plan:** 
- [x] Reguły: znaczniki pierwszej ewolucji dostępnej dla gracza, pierwszego gotowego Ultimate i pierwszego użycia; reset w nowej próbie; PD po 60/120/180 s (bez fikcyjnych próbek po śmierci); 1024 ostatnie poprawne czasy klatek, p50/p95 i udział klatek ponad budżet; bez alokacji podczas zapisu.
- [x] Testy RED/GREEN w RulesTests: reset, zero, niepoprawne dane, nadrabianie progów, stała pojemność i percentyle.
- [x] GameLoopManager: obserwacja rzeczywistych punktów zdobywania mocy; próbki klatek tylko w grze po rozgrzewce. ArenaHud: opis w panelu pauzy, bez zmiany ekonomii. Test natywny z prawdziwymi wywołaniami i kontrolą panelu.
- [ ] Wersja code31, kompilacje Android/Windows i smoke, potwierdzenie czytelności rzeczywistego ekranu przed scaleniem. Test fizycznego telefonu pozostaje osobnym zadaniem; nie deklarować FPS na Androidzie bez pomiaru.
