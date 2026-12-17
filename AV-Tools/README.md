# AV Tools 3.2.0

V Generátoru vyber oblast a potom předpis. Pod grafickými formuláři jsou i položky s označením „Text ·“. Hranaté závorky lze vyplnit tlačítkem Doplnit údaje. V lupě filtruj podle oblasti nebo hvězdičky. Hvězdička označuje jednu položku, na kartě Oblíbené se ukládají celé sady.

Otazník vedle názvu kategorie nebo F1 otevře společný přehled se schématem, vysvětlením a příkladem. V razítku ho najdeš u nadpisu Údaje z výkresu. Esc okno zavře. Příklady slouží k vysvětlení, konkrétní hodnoty stanov podle funkce dílu a požadavků zakázky.

## Výkres

- Lupa v Generátoru (Ctrl+F) hledá i bez diakritiky ve formulářích a textovém katalogu. Po najetí na pole se zobrazí stručná rada.
- Disketa uloží výchozí parametry předpisu i jeho volbu při startu. Šipka vrátí uložené parametry aktuálního předpisu. Ω otevře nabídku značek SOLIDWORKSu.
- **Do výběru** připraví položku, **Přidat ihned** vloží samostatný text na list. Samostatnou poznámku pak upravíš přímo ve výkresu. Pro nativní značky jsou dostupné odpovídající příkazy umístění.
- V Oblíbených ulož celý výběr pod jménem. Kliknutím na sadu nahradíš výběr, šipkou Zpět ve Výběru změnu vrátíš.
- V Razítku můžeš druh dokumentu i toleranci vybrat nebo napsat. Volbu normy ověř podle zadání zakázky.
- STOP zastaví průběžné nástroje AV Tools a umisťování značky.

## Nastavení a přenos

Ozubené kolečko otevře předvolby. Nastav přechod do Výběru, velikost písmen a výchozí údaje razítka a volby ulož. Nový výkres začíná s běžným písmem, uložený výkres si pamatuje vlastní volbu.
Před přesunem na jiné PC nejprve ulož změny a pak použij Export. Na cílovém počítači po instalaci vyber Import, otevři soubor .avsettings a restartuj SOLIDWORKS. Stejnojmenné předvolby se přepíšou. Před importem si můžeš exportovat zálohu. Přenesou se také nastavení navigace včetně směru kolečka v SOLIDWORKSu. Rozpracované výkresy, jejich neuložené výběry a rozmístění ikon SOLIDWORKSu přenes samostatně.

## Modelování a Výkres

Při aktivaci dílu nebo sestavy se vybere Modelování, při aktivaci výkresu Výkres. Karty lze kdykoliv přepnout ručně. Ozubené kolečko otevře nastavení doplňku a druhé kliknutí vrátí předchozí kartu.

## Rychlé vazby na kartě Skica

V otevřené skice rozbal zelené tlačítko **Vazby ve skici**. Vyber vazbu a režim práce, potom klikej na entity. Pro vodorovnou čáru zvol Vodorovně a Samostatně. Pro dvojice pokračuj po dvou výběrech. Zastavit ukončí režim. V panelu Modelování → Návod najdeš postup pro přidání ikon.

Na novém počítači nastav zvlášť díl a sestavu. Aktivuj kartu Skica, klikni pravým do prázdného místa v horním pásu a vyber Vlastní úpravy → Příkazy → Všechny panely nástrojů. Přetáhni zelenou rozbalovací skupinu AV Vazby skici na konec karty Skica a potvrď OK. Rozložení je součástí uživatelského profilu SOLIDWORKSu, instalátor ho nepřepisuje.

## Navigace a ovládání myši

Pod **ozubeným kolečkem** nastavíš posun pravým tlačítkem v aktivní grafické ploše součásti, sestavy nebo výkresu. Klik s pohybem pod zvolenou tolerancí otevře kontextovou nabídku. Jakmile pohyb dosáhne tolerance, jde o tažení po celou dobu stisku. Shift + pravé tlačítko a ostatní kombinace zůstávají k dispozici jako původní ovládání SOLIDWORKSu.

- Citlivost 25–300 % (100 % odpovídá pohybu kurzoru).
- Tolerance kliku 1–20 pixelů, výchozí 2 px.
- Vypnutí modulu a návrat k výchozím hodnotám AV.
- Inverze kolečka je nativní globální volba SOLIDWORKSu, mění se pouze při použití jejího přepínače. Samotné obnovení posunu AV ji nemění.

Nastavení posunu se ukládá do `%LOCALAPPDATA%/AV-SW/navigation.ini`. Při první aktivaci převezme vypnutý stav původního AV Pan. Instalátor vypne automatické načítání původních verzí AV Pan. Pokud je některá z nich stále aktivní, navigace v AV Tools čeká na její deaktivaci. Pro přechod použij instalaci při zavřeném SOLIDWORKSu nebo odpoj původní samostatný doplněk v nabídce Doplňky.

## Modelování

Původní funkce S4Ai jsou součástí jednoho panelu AV Tools. Starý doplněk k nim nepotřebuješ.

- **Barvy** umožňují barevně odlišit tělesa a díly sestavy. Před spuštěním zkontroluj rozsah výběru a zda měníš vzhled v sestavě nebo v dílu.
- **Štětec** obarví vybrané plochy nebo součásti podle nastaveného cíle. Po dokončení režim vypni.
- **Návod** ukazuje, jak na kartu Skica přidat vazby a režimy výběru. Nejdřív otevři skicu k úpravám. Přepnutím dokumentu zastavíš štětec i vazby.
- **Prvky** spravují viditelnost geometrie a součástí. Před hromadnou změnou zkontroluj filtr.
- **Nástroje** počítají plochu pro lakování a orientační spotřebu podle zadané vydatnosti. Zápis vlastnosti upravuje aktivní dokument. Zavření ostatních oken vyžaduje potvrzení.

Modelování čte původní nastavení z `%APPDATA%\S4AiAddIn\settings.txt`, dokud nemá vlastní soubor `%APPDATA%\AV-Tools\modeling.txt`. Do původního souboru nezapisuje.

## Export PDF

Tlačítko **Export PDF** vedle názvu výkresu uloží všechny listy do jednoho PDF vedle výkresu. Název vychází z čísla výkresu a revize. **Shift + kliknutí** otevře volbu cíle. U rozpracovaného výkresu bez cesty nebo při shodě jmen se cílová cesta vybírá vždy.

Export vynechá rozpoznaný český školní nápis v patičce SOLIDWORKSu 2026. Používej pouze pro výstupy, kde to dovolují podmínky licence. Původní výkres a standardní Uložit jako zůstávají beze změny. Vyžaduje místní Python 3.13 v %LOCALAPPDATA%\Programs\Python\Python313 s PyMuPDF. Nepodporované rozložení rozpoznaného textu zastaví export. Kontrola porovnává příkazy stránky, pozice ostatního textu a rozměry listů.

## Razítko AV 04 · varianta 02

V šabloně **AV - Zvol format** vyber formát **AV Standard** (A4 na výšku i na šířku, A3 až A0). Pro starší výkresy zůstává původní razítko. Při ruční změně formátu znovu načti list do panelu. Nové razítko má 180 × 58 mm a počítá s jednotkami mm, hmotností v kg a evropským promítáním. Při změně jednotek nebo promítání uprav také formát listu.

Na kartě **Razítko** vyplň projekt, číslo nadřazené sestavy a počet kusů na jednu sestavu. Údaje z vlastností výkresu jsou společné pro jeho listy. Měřítko a číslo listu se mění podle listu. Materiál a hmotnost používají vlastnosti AV odkazovaného modelu. Datum vydání je dynamické datum SOLIDWORKSu, před archivací ho ve vlastnostech nahraď pevným datem. Schválení a tolerance jsou záměrně prázdné. Běžnou rozměrovou toleranci s plným rozsahem přenese generátor do razítka, vlastní rozsah ponechá u předpisů.


Doplněk pro desktopový SOLIDWORKS x64 na Windows. Na kartě AV Tools ve výkresu zvol **Otevřít AV Tools** nebo klikni na zelenou ikonu AV vpravo. Při změně listu se panel obnoví. Pokud jsou údaje rozepsané, přepni se zpět a použij je nebo ručně načti nový list a koncept zahoď.

## Instalace na jeden počítač

1. Rozbal celou složku na stálé zapisovatelné místo. U staženého ZIPu před rozbalením ověř původ a případné blokování Windows. Potřebuješ klasický Windows PowerShell 5.1 x64 a .NET Framework 4.x.
2. **Instalovat.cmd** registruje samotný doplněk. Spusť při zavřeném SOLIDWORKSu. Při první instalaci Windows vyžádají souhlas správce pro položku v seznamu doplňků. Automatický start a COM jsou pro současného uživatele. Nepouštěj celý instalátor jako jiný uživatel.
3. **Start.cmd** je alternativa ve kompletním balíku pro verzi 2026. Spouští se při otevřeném SOLIDWORKSu 2026. Připojí i šablony, formáty a knihovny, změní cesty v nastavení a otevře doplněk. Předem ulož práci. Záloha nastavení je v %LOCALAPPDATA%\AV-SW\Setup.
4. V nabídce Nástroje → Doplňky najdeš AV Tools. Zde se dá vypnout automatické načítání. Panel.cmd jen otevře doplněk v jedné běžící instanci.

## Rozsah

Ověřeno načtení do běžícího SOLIDWORKSu 2026 SP5.2. DLL má vložená rozhraní COM. Cílem je více verzí od 2015 x64, starší vydání a souběh více verzí nejsou otestované. Na jiných verzích použij samotný doplněk a vlastní kompatibilní dokumenty. Při více instalacích sdílejí verze jednu registraci. Šablony kompletního balíku vznikly ve studentské edici 2026.

Razítko vyžaduje formát s vlastnostmi AV. Jiné výkresy používají jen poznámky. Před vložením ověř hodnoty a po vložení polohu textu. Viz [knihovna předpisů](Docs/Predpisy.md). Výchozí autor se dá změnit v panelu. Doplněk sám dokumenty neukládá.

## Výkresové normy ČSN/ISO

Vpravo nahoře otevři **ČSN/ISO**. Kontrola porovná rozměrové jednotky, styl a tloušťky vybraných čar, kótování, velikost písma a další podporované vlastnosti s profilem AV ČSN ISO 2026.

- **Opravit zaškrtnuté** upraví vybrané vlastnosti. Poté znovu načte jejich hodnoty a zobrazí zbývající odchylky.
- **Použít celý profil AV** načte soubor `Standards/AV ČSN ISO 2026.sldstd` a použije vybrané vlastnosti dokumentu.
- **Importovat / Exportovat .sldstd** přenese standard SOLIDWORKS. Před importem a před ručními opravami se uloží záloha standardu do `%LOCALAPPDATA%/AV Tools/Zálohy norem`.
- Volitelná automatika se spouští při vytvoření nového výkresu. Je ve výchozím stavu vypnutá. Existující výkresy při pouhé aktivaci neupravuje.

Ověř promítání, značky a existující individuální kóty a popisy. Změny standardu ani kontrola vlastností nepotvrzují úplnou normovou shodu výkresu. Zkontroluj všechny listy a výstup v měřítku 1:1.

## Údržba

Před přesunem kompletního balíku nejdřív spusť Obnovit.cmd s původním otevřeným SOLIDWORKSem, pokud jsi použil Start.cmd. Zavři SOLIDWORKS, spusť Odinstalovat.cmd a až pak složku přesuň. Odinstalace odregistruje plugin včetně společné položky v seznamu doplňků. Soubory a výkresy zachová. Na novém místě opakuj instalaci.

V repozitáři jsou zdroje samotného doplňku. Pokud DLL chybí, instalátor ji sestaví proti lokální instalaci. Ruční sestavení po změně zdrojů a ověření registrace ve Windows PowerShellu ze složky doplňku

    .\Panel\Plugin.ps1 Build
    .\Panel\Plugin.ps1 Install
    .\Panel\Plugin.ps1 Check

Build vyžaduje zavřený SOLIDWORKS a lokální knihovny sldworks a swpublished. Konkrétní složku lze zvolit pomocí -SwDir. Chyby připojení zapisuje Panel\AV-Tools.log. Při změně verze DLL vždy zopakuj instalaci.

