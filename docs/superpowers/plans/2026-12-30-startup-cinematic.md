# Filmowe intro uruchomienia (1.14.0)
- Załączony przez autora film 720×1280, 24 kl./s, 10 s; lokalny MP4 H.264/AAC, bez pobierania w grze, zachować kadry i dźwięk.
- Uruchomić raz na start aplikacji przed menu, zachować starszy prolog fabularny i jego ustawienia. Pełny kadr, bez rozciągania na poziomych ekranach, przycisk POMIŃ w safe area. Bez rozpoczęcia rundy, zmiany zapisów lub nakładania audio.
- Awaria dekodera albo brak filmu ma prowadzić do menu, tak samo zakończenie, Escape i pominięcie.
- Test domenowy limitu oczekiwania oraz jednorazowego zamknięcia; smoke native: przygotowanie, rzeczywiste odtwarzanie/klatka, skip, powrót do menu; 45 ujęć. Android rzeczywisty wymaga build i testu urządzenia.

Korekta po native CI: Linux VideoClipImporter nie odczytuje MP4, a Windows WARP bez dekodera D3D11. Te same 240 klatek JPEG 720×1280 (24 fps) w czterech lokalnych paczkach i oryginalny dźwięk OGG; odtwarzanie przez zwykłą teksturę, bez modułu VideoPlayer. Smoke czeka na rzeczywistą klatkę po sekundzie i sprawdza załadowany dźwięk.
