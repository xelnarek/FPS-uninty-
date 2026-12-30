# Ewolucje form – plan wdrożenia 1.11.0

> **For agentic workers:** REQUIRED SUB-SKILL: use superpowers:executing-plans. Steps use checkbox syntax.

**Goal:** pięć rozpoznawalnych kombinacji darów wpływa na faktyczne magiczne ataki tylko w rozgrywanej próbie.
**Architecture:** reguły w RelicRules.cs i testy .NET; DaggerWeapon używa reguł przy wysyłaniu do istniejącej puli. Orb zachowuje promień nadany w chwili rzutu. HUD pokazuje ewolucję, podpowiedzi i receptury bez zmiany zapisów.
**Tech Stack:** Unity 6 C#, .NET 8, istniejąca pula i UI.
**Spec:** docs/ROADMAP-2.0.md

## Global constraints
Bez nowych zależności, brak sieci, zachować com.xelnarek.emberabyss, podpis i zapisy, wersja 1.11.0/25; merge wyłącznie po CI, Windows smoke i Android.
## Review Focus
- brak darmowej ewolucji z jednego daru, nieodblokowana forma nie jest dostępna wcześniej;
- dwa dary mogą otworzyć różne receptury, bez podwójnego mnożenia;
- restart usuwa wszystkie ewolucje i oznaczenia; homing niezależny;
- liczba pocisków i promień ograniczone; nie trafiać podwójnie bezpośredniego celu orb;
- HUD odświeża się po wyborze daru mimo niezmienionej formy, poprawne etykiety, czytelność na dotyku.

- [ ] Testy receptur: pojedynczy dar, brak, komplet, odwrócona kolejność, reset, invalid mode; count/strength/spread/radius przed i po.
- [ ] Implementacja reguł i powiązanie z wybraną formą, bez dodatkowych obiektów na klatkę.
- [ ] Podpowiedź w arsenale i kafelku daru, nazwy na HUD, panel sigil krótszy opis.
- [ ] Test native: rzeczywisty wybór darów, forma Gwiazdy 6 pocisków, UI, reset, 41 captures.
- [ ] C# rules, diff --check, PR draft; gdy Unity dostępny native Windows i podpisany Android. Dopiero potem merge i paczki APK/ZIP.

## Kolejny krok – pakty (ta sama partia testowa 1.11.0)

Wybór jest dobrowolny w oknie darów po dwóch wcześniej wybranych darach. Trzy osobne karty nie zaburzają losowania podstawowych perków. Jeden pakt zajmuje wybór daru, działa do restartu; nie zapisuje się. Krew: +30% mocy magii, +25% przyjmowanych obrażeń. Szept: +30% tempa ataków, −35% zasięgu magnesu. Cień: +25% ruchu, −20% mocy magii. Siła mnożona w istniejącej puli, przyjmowane obrażenia po trudności i osłonach. Nie zmieniać ochrony areny.

- [ ] Reguły: brak bez oferty, dwie decyzje przed dostępem, po wyborze brak dalszych paktów/normalnego wyboru, przywrócenie na początku kolejnej próby, skrajne obrażenia, jednoznaczne koszty, wszystkie efekty.
- [ ] UI: zakładka paktów, cofnięcie bez utraty daru, klawiatura i dotyk. Koszty obok premii, stały skrót na HUD.
- [ ] Native: faktyczny wybór z panelu po dwóch darach, 43 zamiast 34 obrażeń, wyczyszczenie stanu. Screenshot paktów (42 ujęcia łącznie).
