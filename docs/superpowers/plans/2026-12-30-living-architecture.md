# Żywa katedra (1.18.0)

**Cel:** organiczne, pulsujące naczynia oplatają 12 kamiennych filarów po zewnętrznej stronie areny.
**Architektura:** jeden proceduralny mesh z rozgałęzionymi rurkami, jeden prosty nieoświetlający shader, subtelna fala emisji i oddechu powiązana z czasem i poczytalnością. Tryby niskiej jakości i ograniczonego ruchu zamrażają efekt. Bez nowych lamp, fizyki, wrogów, RNG i zmian obrysu areny.
**Kroki:**
- [x] Reguły budżetu, bezpiecznego zasięgu, tempa i intensywności; testy RED/GREEN.
- [x] Proceduralna geometria, pojedynczy renderer, shader, integracja z runtime i natywne testy widoczności/bezpieczeństwa/trybu statycznego.
- [ ] Stosowana gałąź po 1.17 (bez konfliktu z diagnostyką), po pozytywnych testach 1.17: scalić bazę i zbudować 1.18 na dokładnym drzewie; nie uruchamiać jednocześnie drugiego runnera.
