# AV Tools 1.0.0

Doplněk pro desktopový SOLIDWORKS x64 na Windows. Na kartě AV Tools ve výkresu zvol **Otevřít AV Tools** nebo klikni na zelenou ikonu AV vpravo. Při změně listu se panel obnoví. Pokud jsou údaje rozepsané, přepni se zpět a použij je nebo ručně načti nový list a koncept zahoď.

## Instalace na jeden počítač

1. Rozbal celou složku na stálé zapisovatelné místo. U staženého ZIPu před rozbalením ověř původ a případné blokování Windows. Potřebuješ klasický Windows PowerShell 5.1 x64 a .NET Framework 4.x.
2. **Instalovat.cmd** registruje samotný doplněk. Spusť při zavřeném SOLIDWORKSu. Při první instalaci Windows vyžádají souhlas správce pro položku v seznamu doplňků. Automatický start a COM jsou pro současného uživatele. Nepouštěj celý instalátor jako jiný uživatel.
3. **Start.cmd** je alternativa ve kompletním balíku pro verzi 2026. Spouští se při otevřeném SOLIDWORKSu 2026. Připojí i šablony, formáty a knihovny, změní cesty v nastavení a otevře doplněk. Předem ulož práci. Záloha nastavení je v %LOCALAPPDATA%\AV-SW\Setup.
4. V nabídce Nástroje → Doplňky najdeš AV Tools. Zde se dá vypnout automatické načítání. Panel.cmd jen otevře doplněk v jedné běžící instanci.

## Rozsah

Ověřeno načtení do běžícího SOLIDWORKSu 2026 SP5.2. DLL má vložená rozhraní COM. Cílem je více verzí od 2015 x64, starší vydání a souběh více verzí nejsou otestované. Na jiných verzích použij samotný doplněk a vlastní kompatibilní dokumenty. Při více instalacích sdílejí verze jednu registraci. Šablony kompletního balíku vznikly ve studentské edici 2026.

Razítko vyžaduje formát s vlastnostmi AV. Jiné výkresy používají jen poznámky. Před vložením ověř hodnoty a po vložení polohu textu. Viz [knihovna předpisů](Docs/Predpisy.md). Výchozí autor se dá změnit v panelu. Doplněk sám dokumenty neukládá.

## Údržba

Před přesunem kompletního balíku nejdřív spusť Obnovit.cmd s původním otevřeným SOLIDWORKSem, pokud jsi použil Start.cmd. Zavři SOLIDWORKS, spusť Odinstalovat.cmd a až pak složku přesuň. Odinstalace odregistruje plugin včetně společné položky v seznamu doplňků. Soubory a výkresy zachová. Na novém místě opakuj instalaci.

V repozitáři jsou zdroje samotného doplňku. Pokud DLL chybí, instalátor ji sestaví proti lokální instalaci. Ruční sestavení po změně zdrojů a ověření registrace ve Windows PowerShellu ze složky doplňku

    .\Panel\Plugin.ps1 Build
    .\Panel\Plugin.ps1 Install
    .\Panel\Plugin.ps1 Check

Build vyžaduje zavřený SOLIDWORKS a lokální knihovny sldworks a swpublished. Konkrétní složku lze zvolit pomocí -SwDir. Chyby připojení zapisuje Panel\AV-Tools.log. Při změně verze DLL vždy zopakuj instalaci.
