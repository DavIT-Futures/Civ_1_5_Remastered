<div align="center">

# Civ 1.5 Remastered

<p align="center">
  <a href="#jak-zagrać">
    <img src="https://img.shields.io/badge/Windows-0078D6?style=for-the-badge&logo=windows&logoColor=white" alt="Windows" />
    <img src="https://img.shields.io/badge/Linux-FCC624?style=for-the-badge&logo=linux&logoColor=black" alt="Linux" />
    <img src="https://img.shields.io/badge/macOS-000000?style=for-the-badge&logo=apple&logoColor=white" alt="macOS" />
    <img src="https://img.shields.io/badge/100%25_Natywnie-Zero_DOSBoxa-2ea44f?style=for-the-badge" alt="Zero DOSBoxa" />
  </a>
</p>

### 🌐 Oficjalna strona projektu: <br/> [https://davit-futures.github.io/Civ_1_5_Remastered/pl/](https://davit-futures.github.io/Civ_1_5_Remastered/pl/)

<br/>

<a href="https://davit-futures.github.io/Civ_1_5_Remastered/pl/">
  <img src="website/public/screens/civ1-title.png" alt="Ekran tytułowy Sid Meier's Civilization (1991)" width="700" />
</a>

<p>
  <a href="README.md">English</a> | <strong>Polski</strong>
</p>

<p>
  <a href="https://github.com/DavIT-Futures/Civ_1_5_Remastered/actions/workflows/release.yml"><img src="https://github.com/DavIT-Futures/Civ_1_5_Remastered/actions/workflows/release.yml/badge.svg" alt="Build & Release" /></a>
  <a href="https://davit-futures.github.io/Civ_1_5_Remastered/pl/"><img src="https://github.com/DavIT-Futures/Civ_1_5_Remastered/actions/workflows/website.yml/badge.svg" alt="Website" /></a>
  <a href="https://github.com/DavIT-Futures/Civ_1_5_Remastered/releases/latest"><img src="https://img.shields.io/github/v/release/DavIT-Futures/Civ_1_5_Remastered?logo=github&color=347d39" alt="GitHub Release" /></a>
  <a href="#jak-zagrać"><img src="https://img.shields.io/badge/Platformy-Windows%20%7C%20Linux%20%7C%20macOS-blue?logo=linux&logoColor=white" alt="Windows | Linux | macOS" /></a>
  <a href="#jak-zagrać"><img src="https://img.shields.io/badge/DOSBox-Zbędny-brightgreen" alt="DOSBox zbędny" /></a>
  <a href="https://dotnet.microsoft.com/"><img src="https://img.shields.io/badge/.NET-10.0-512bd4?logo=dotnet" alt=".NET 10" /></a>
  <a href="https://avaloniaui.net/"><img src="https://img.shields.io/badge/Avalonia-12.1-8b5cf6?logo=avaloniaui" alt="Avalonia UI" /></a>
  <a href="https://davit-futures.github.io/Civ_1_5_Remastered/pl/"><img src="https://img.shields.io/badge/Website-Astro_5-bc52ee?logo=astro" alt="Website Astro" /></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-blue.svg" alt="License: MIT" /></a>
</p>

</div>

> [!TIP]
> **🚀 Pełna natywna wieloplatformowość — Windows, Linux i macOS:**
> Civ 1.5 Remastered działa w 100% natywnie na systemach **Windows, Linux oraz macOS** (zarówno Apple Silicon ARM64, jak i Intel x64).
> Samodzielne, gotowe paczki bez zewnętrznych zależności — **bez DOSBoxa, bez Wine, bez maszyn wirtualnych i bez instalacji środowiska .NET!** Po prostu rozpakuj i graj.

![Rozpakowane wydanie z folderem CIVILIZATION obok pliku wykonywalnego gry](website/public/screens/game-folder.png)

**Aby zagrać:** rozpakuj [najnowsze wydanie](https://github.com/DavIT-Futures/Civ_1_5_Remastered/releases) dla swojego systemu (Windows, Linux lub macOS), umieść folder
`CIVILIZATION` obok `Civ_1_5_Remastered.Desktop.exe` (lub `Civ_1_5_Remastered.Desktop` na Linux/macOS) i uruchom grę. Folder `CIVILIZATION` to oryginalna
gra Civilization 1 dla DOS z 1991 roku. Nie jest częścią tego projektu, ale można ją łatwo znaleźć w sieci, na przykład na
Internet Archive: [wyszukaj "CIVILIZATION.zip Civilization 1991 DOS"](https://www.google.com/search?q=CIVILIZATION.zip+Civilization+1991+DOS+archive.org).

**Zero DOSBoksa i bez instalacji:** po prostu skopiuj folder z oryginalną grą obok programu, jak na zrzucie ekranu powyżej. Działa w pełni natywnie na PC, Steam Decku, stacjach roboczych Linux i MacBookach.

## Co nowego

<div align="center">

<p>
  <a href="#jak-zagrać"><img src="https://img.shields.io/badge/Windows_x64-0078D6?style=for-the-badge&logo=windows&logoColor=white" alt="Windows" /></a>
  <a href="#jak-zagrać"><img src="https://img.shields.io/badge/Linux_x64-FCC624?style=for-the-badge&logo=linux&logoColor=black" alt="Linux" /></a>
  <a href="#jak-zagrać"><img src="https://img.shields.io/badge/macOS_Apple_Silicon-000000?style=for-the-badge&logo=apple&logoColor=white" alt="macOS ARM64" /></a>
  <a href="#jak-zagrać"><img src="https://img.shields.io/badge/macOS_Intel-333333?style=for-the-badge&logo=apple&logoColor=white" alt="macOS x64" /></a>
  <a href="#jak-zagrać"><img src="https://img.shields.io/badge/Zero_DOSBoxa-100%25_Natywnie-2ea44f?style=for-the-badge" alt="Zero DOSBoxa" /></a>
</p>

**🚀 Pełna natywna wieloplatformowość:** Civ 1.5 Remastered działa w 100% natywnie na systemach Windows, Linux oraz macOS (Apple Silicon i Intel) bez emulatora DOSBox, Wine czy maszyn wirtualnych!

</div>

Remaster w C# gry Civilization (1991) z DOS. Oryginalny plik `CIV.EXE` został przetłumaczony funkcja po funkcji na C#, dzięki czemu gra zachowuje pełen retro klimat, eliminując błędy i wprowadzając współczesne usprawnienia:

<table>
  <tr>
    <td align="center" width="50%">
      <a href="https://davit-futures.github.io/Civ_1_5_Remastered/pl/whats-new/#dlc-poland-japan">
        <img src="website/public/screens/dlc-leaders.png" alt="DLC: Polska i Japonia" />
        <br />
        <strong>Two New Civs: Polska i Japonia</strong>
      </a>
    </td>
    <td align="center" width="50%">
      <a href="https://davit-futures.github.io/Civ_1_5_Remastered/pl/whats-new/#unit-health">
        <img src="website/public/screens/unit-health-zoom.png" alt="Paski zdrowia i walka" />
        <br />
        <strong>Paski zdrowia i walka</strong>
      </a>
    </td>
  </tr>
  <tr>
    <td align="center" width="50%">
      <a href="https://davit-futures.github.io/Civ_1_5_Remastered/pl/whats-new/#city-projects">
        <img src="website/public/screens/city-resources-badges.png" alt="Projekty miejskie i surowce" />
        <br />
        <strong>Projekty miejskie i surowce</strong>
      </a>
    </td>
    <td align="center" width="50%">
      <a href="https://davit-futures.github.io/Civ_1_5_Remastered/pl/sound/">
        <img src="website/public/screens/sound-mode-select.png" alt="Osiem autentycznych trybów dźwięku" />
        <br />
        <strong>Osiem autentycznych trybów dźwięku</strong>
      </a>
    </td>
  </tr>
  <tr>
    <td align="center" width="50%">
      <a href="https://davit-futures.github.io/Civ_1_5_Remastered/pl/whats-new/#load-game">
        <img src="website/public/screens/load-game.png" alt="Wczytaj grę w menu" />
        <br />
        <strong>Wczytaj grę w menu</strong>
      </a>
    </td>
    <td align="center" width="50%">
      <a href="https://davit-futures.github.io/Civ_1_5_Remastered/pl/whats-new/#saves">
        <img src="website/public/screens/saves.png" alt="Dwadzieścia slotów zapisu i autozapisy" />
        <br />
        <strong>Dwadzieścia slotów zapisu i autozapisy</strong>
      </a>
    </td>
  </tr>
</table>

👉 **[Zobacz pełną listę zmian na stronie Co nowego](https://davit-futures.github.io/Civ_1_5_Remastered/pl/whats-new/)** • **[Architektura dźwięku i sterowniki audio](https://davit-futures.github.io/Civ_1_5_Remastered/pl/sound/)** • **[Dokumentacja projektu](https://davit-futures.github.io/Civ_1_5_Remastered/pl/)**

## Jak zagrać

1. **Pobierz najnowszą wersję** dla swojego systemu operacyjnego:
   - [🪟 Windows (zip)](https://github.com/DavIT-Futures/Civ_1_5_Remastered/releases/latest/download/Civ_1_5_Remastered-win-x64.zip)
   - [🐧 Linux (tar.gz)](https://github.com/DavIT-Futures/Civ_1_5_Remastered/releases/latest/download/Civ_1_5_Remastered-linux-x64.tar.gz)
   - [🍏 macOS Apple Silicon (tar.gz)](https://github.com/DavIT-Futures/Civ_1_5_Remastered/releases/latest/download/Civ_1_5_Remastered-macos-arm64.tar.gz)
   - [🍏 macOS Intel (tar.gz)](https://github.com/DavIT-Futures/Civ_1_5_Remastered/releases/latest/download/Civ_1_5_Remastered-macos-x64.tar.gz)

   *(lub odwiedź [stronę Pobierz](https://davit-futures.github.io/Civ_1_5_Remastered/pl/download/) albo [Wydania GitHub](https://github.com/DavIT-Futures/Civ_1_5_Remastered/releases))*
2. Umieść pliki Civilization 1 dla DOS w folderze o nazwie `CIVILIZATION` obok `Civ_1_5_Remastered.Desktop.exe` (lub `Civ_1_5_Remastered.Desktop` na Linux/macOS).
   Pliki gry nie są częścią tego repozytorium; kopię znajdziesz np. wyszukując
   [CIVILIZATION.zip Civilization 1991 DOS](https://www.google.com/search?q=CIVILIZATION.zip+Civilization+1991+DOS+archive.org).
   Obsługiwane jest tylko jedno wydanie `CIV.EXE`: **302 982 bajty**, SHA-256
   `31e35b01f4d00df81685dfcb81e6de196a3876bd2afff6e39cbbfd964f5852ad`. Przy innym wydaniu gra zamiast startu
   pokaże, jakiego pliku potrzebuje (starsze wersje kończyły się błędem "Source array was not long enough").
3. Uruchom `Civ_1_5_Remastered.Desktop.exe` (lub `./Civ_1_5_Remastered.Desktop` na Linux/macOS).

## FAQ

**Jakiego `CIV.EXE` potrzebuję?**
Obsługiwane jest tylko jedno wydanie oryginalnej gry: `CIV.EXE` o rozmiarze **302 982 bajty**, SHA-256 `31e35b01f4d00df81685dfcb81e6de196a3876bd2afff6e39cbbfd964f5852ad`.
Sprawdzisz to poleceniem `certutil -hashfile CIV.EXE SHA256` (Windows), `sha256sum CIV.EXE` (Linux) lub `shasum -a 256 CIV.EXE` (macOS).

**Jaka to wersja i skąd ją wziąć?**
Według [listy rozmiarów `CIV.EXE` na CivFanatics](https://forums.civfanatics.com/threads/civ-dos-version-differences.147869/) 302 982 bajty mają łatki DOS **474.03 i 474.04** (474.01 i 474.05 nie działają; teksty w grze w każdej łatce podają 474.01). Żaden sklep cyfrowy nie sprzedaje dziś Civilization 1 (nie ma jej na Steamie, a na GOG jest tylko [życzeniem na Dreamliście](https://www.gog.com/dreamlist/game/sid-meier-s-civilization)). Legalna droga to używany oryginał na dyskietkach: [Allegro](https://allegro.pl/listing?string=civilization%20microprose%20dos), [eBay](https://www.ebay.com/sch/i.html?_nkw=Sid+Meier%27s+Civilization+MS-DOS+1991) albo sklep z grami retro; szukaj *Civilization MicroProse DOS dyskietki* lub *Civilization DOS 474.04*. Rozmiar sprawdzisz poleceniem `(Get-Item CIV.EXE).Length` (PowerShell), `stat -c %s CIV.EXE` (Linux) lub `stat -f %z CIV.EXE` (macOS). Więcej na [stronie FAQ](https://davit-futures.github.io/Civ_1_5_Remastered/pl/faq/#where-to-get).

**Gra kończy się błędem „Source array was not long enough”.**
Twój `CIV.EXE` to inne wydanie. Kopie z różnych stron to często różne wydania, więc inne źródło pomoże tylko wtedy, gdy jego `CIV.EXE` ma rozmiar i SHA-256 podane wyżej. Od wersji 1.9.0 gra zamiast awarii pokazuje tę informację.

**Czy potrzebuję DOSBoxa?**
Nie. Program jest samodzielny; wystarczy położyć obok niego folder oryginalnej gry o nazwie `CIVILIZATION`. Na Linux i macOS nazwy plików muszą być pisane wielkimi literami.

**Nie ma muzyki.**
W folderze `CIVILIZATION` muszą być sterowniki dźwięku `ASOUND.CVL`, `ISOUND.CVL`, `NSOUND.CVL`, `RSOUND.CVL` i `TSOUND.CVL`.

**Czy mogę używać starych zapisów gry?**
Tak. Zapisy to oryginalne pliki `CIVIL0.SVE` – `CIVIL19.SVE`, a gra DOS nadal je wczyta.

Więcej odpowiedzi: **[strona FAQ](https://davit-futures.github.io/Civ_1_5_Remastered/pl/faq/)**.

## Nota prawna

Civ 1.5 Remastered to nieoficjalny projekt fanowski. Nie jest w żaden sposób powiązany z firmami MicroProse, Firaxis Games ani Take-Two Interactive, ani przez nie zatwierdzony. Civilization jest zastrzeżonym znakiem towarowym odpowiednich właścicieli. Repozytorium nie zawiera żadnych plików oryginalnej gry. Kod projektu udostępniony jest na licencji MIT, patrz `LICENSE`.
