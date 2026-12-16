# AV • předpisy na listu

Knihovna nabízí návrhy textů. Žádná třída, tvrdost, tolerance ani jakost není vybraná automaticky. Před vydáním ověř použitelnost normy, její smluvenou edici, české převzetí a úplnost specifikace. Katalog není plný text norem. Zdroje níže jsou podklady pro výběr témat.

## Tři příklady

1. Na kartě Předpisy vyber Hrany a drsnost a položku Odjehlení. Přidej ji do výběru. U položky Drsnost Ra doplň plochy a hodnotu. Na kartě Výběr zkontroluj pořadí a klikni na Použít. Na plochy doplň v SOLIDWORKSu značky textury.
2. U svařence vyber Značky, Postup, Kvalitu a Kontrolu podle projektu. Doplň označení WPS a rozsah kontroly. Značky svarů se šipkami a rozměry vlož přímo do příslušných pohledů.
3. Pro výpalek zvol jednu metodu řezání, specifikuj hrany a případně vazbu na rozvin. U lakování urči odstín, přípravu, systém a maskování. Nezapisuj protichůdné metody jen proto, že jsou v nabídce.

Tlačítko Použít vloží běžnou poznámku na aktuální list. Ruční přesun se při příštím použití vrátí nad razítko. Do spravované poznámky nevkládej pomocí editoru SOLIDWORKSu propojené hodnoty, obrázky ani zvláštní formátování. Při aktualizaci se zapisuje prostý text. Před úpravou nového listu klikni na Načíst. Při změně listu se nevložený výběr nepřenese. Zkontroluj, zda se blok vejde mezi pohledy, včetně při tisku.

## Podklady k tématům

- Rozměry a geometrie. [ISO 2768:2026](https://committee.iso.org/en/sites/isoorg/contents/data/standard/08/57/85741.html), [ISO 22081](https://www.iso.org/standard/72514.html) a [ISO 1101](https://www.iso.org/standard/66777.html). Historická volba m je v katalogu výslovně označena starší edicí. Původní třídu K automaticky nepřipojuj.
- Hrany a povrchy. [ISO 13715](https://www.iso.org/standard/61328.html) pro neurčené hrany a [ISO 21920-1](https://www.iso.org/standard/72196.html) pro označení profilové textury. Místní značky vyžadují volbu plochy. Původní obrázek −0,3 je uložen v samostatném místním výkresu Poznamky/Prava strana.SLDDRW mimo distribuci.
- Plech a řezání. [ISO 9013](https://www.iso.org/standard/60321.html) pro tepelné řezy v příslušném rozsahu. Údaje o ohybech ověř s dílnou.
- Svařence. [ISO 2553](https://www.iso.org/standard/72740.html) pro značky, [ISO 4063](https://www.iso.org/standard/75108.html) pro čísla metod, [ISO 5817](https://www.iso.org/standard/80209.html) pro stupně kvality v rozsahu normy, [ISO 13920](https://www.iso.org/standard/86032.html) pro tolerance a [ISO 17637](https://www.iso.org/standard/67259.html) pro vizuální kontrolu.
- Tepelné zpracování železných součástí. [ISO 15787](https://www.iso.org/standard/56851.html) pro předepisování konečného stavu.
- Povlaky. [ISO 12944-5](https://www.iso.org/standard/12944-5) pro ochranné nátěrové systémy a [ISO 1461](https://www.iso.org/standard/81435.html) pro žárové zinkování.
- Odlitky. [ISO 8062-3](https://www.iso.org/standard/77952.html) pro tolerance a přídavky.

## Údržba

Soubor Panel/Predpisy.txt má čtyři sloupce oddělené svislítkem. Oblast, název, vlastní text a pomůcka. Používej UTF-8. Parametry v hranatých závorkách se před vložením musí nahradit. Nové položky se načtou po novém spuštění panelu. Pro rozšíření není potřeba měnit šablony. AV Tools se načítá jako doplněk při startu SOLIDWORKSu. Panel.cmd otevře jeho panel v právě spuštěné relaci.
