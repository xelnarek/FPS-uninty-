# 1.22.0 — kolizje postaci i pocisków
Użytkownik chce ograniczyć przenikanie bohatera, wrogów i pocisków. Własne magiczne salwy nie niszczą się nawzajem; zachowujemy celowe przebicie lancy i specjalny efekt sierpa. Zamiast nowych dynamicznych rigidbody i kosztownej siatki kolizji na każdym modelu, do istniejącej kapsuły postaci i trigger hitboxów dodajemy ograniczone obrysy sferyczne/segmentowe.
- [x] Test RED/GREEN ciągłego sweepu kapsuły/sfer, wysokości i przenikania/rozsuwania.
- [x] Dwie iteracje przesuwania bohatera, trzy ograniczone przebiegi separacji wrogów; przy granicy korekta kontrolera, istniejące obrażenia i ochrona.
- [x] Najwcześniejszy kontakt przeciwnych pocisków w ruchu, bez dodatkowych nagród i bez zniszczenia własnej salwy.
- [ ] Po zaliczeniu 1.21.0 scalić bazę bez konfliktów, native QA (w tym poprzednie testy oraz 49-solid-bodies); obejrzeć prawdziwy obraz gry. Profil 1.20.x i identyfikatory wrogów pozostają niezmienione.
