# Ścieżki klasowe – niezależna progresja bohaterska

- Każda z 7 odblokowanych klas posiada osobną ścieżkę 0–420 XP. Punkty uzyskuje wyłącznie w rozliczonej próbie za pokonanych przeciwników (2 XP / cel, +8 XP / boss) i czas aktywnej walki (1 XP / 15 s, maks. 10). Co najmniej 12 s i przynajmniej jedno pokonanie; maks. 100 XP na próbę. Nie ma płatności za samo odczekanie.
- Rangi przy 60 / 180 / 420 XP, jednorazowe premie 18 / 36 / 60 PD do salda (bez zmiany globalnego XP). PD do wydania nadal niezależne od kupionego mistrzostwa broni.
- ULT ładuje dodatkowy 1 punkt co 3, 2 lub 1 zwykłe pokonanie; boss daje dodatkowo odpowiednio 1, 2 lub 3 punkty. Podstawowe 6/30 od zabójstw i 2 od klejnotu zachowane.
- Bankowanie wykorzystuje istniejący jednorazowy RunRewards.Bank, przypisuje nagrodę faktycznemu RunHero, nie zmienia rankingowych identyfikatorów. Maks. 114 dodatkowych PD na klasę; saldo nie rośnie przy ponownym rozliczeniu ani po osiągnięciu 420 XP.
- Pole heroAffinity opcjonalne w starym EMBER1; Repair przywraca brakującą tablicę. Import weryfikuje dokładny rozmiar, wartości, odblokowanie klasy. Nie zmieniono istniejących zapisów, kosztów ani wartości mastery.
- Dossier klasy pokazuje rangę, XP, kolejny próg i premię, przyrost ULT; ekran końcowy pokazuje XP klasy oraz dodatkowe PD.
- Tests/RulesTests.cs: próg czasu, zero idle XP, cap, boss, 7 osobnych klas, jednokrotne bankowanie, PD spend, legacy transfer, korupcja, rank ULT. Wszystkie reguły i kompilacja Unity referencyjna zaliczone. Native smoke rozszerzony o sprawdzanie rzeczywistego dossier (brak dodatkowej liczby zrzutów); pełny natywny build w integracji.
