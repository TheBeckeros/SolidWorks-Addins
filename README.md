![AV Tools pro SOLIDWORKS](media/av.svg)

<div align="center">

[![Stáhnout ZIP](https://img.shields.io/badge/STÁHNOUT-AV_Tools_3.2.0-007b72?style=for-the-badge)](https://github.com/TheBeckeros/SolidWorks-Addins/releases/download/v3.2.0/AV-Tools-3.2.0.zip)
![Platforma](https://img.shields.io/badge/Windows-x64-185ba2?style=for-the-badge)
![Jazyk](https://img.shields.io/badge/Panel-Česky-b44c16?style=for-the-badge)

**[Instalace na druhém PC](INSTALACE.md) · [Příručka](AV-Tools/README.md) · [Všechna vydání](https://github.com/TheBeckeros/SolidWorks-Addins/releases)**

</div>

AV Tools je český doplněk pro SOLIDWORKS. V dílu nebo sestavě otevře **Modelování**, ve výkresu přepne na **Výkres**. Obě karty můžeš přepínat ručně. Společné tlačítko **STOP** ukončí aktivní nástroj.

## První spuštění

1. [Stáhni AV-Tools-3.2.0.zip](https://github.com/TheBeckeros/SolidWorks-Addins/releases/download/v3.2.0/AV-Tools-3.2.0.zip). Vlastnosti ZIPu → případně Odblokovat → Rozbalit vše.
2. Ulož celou složku **AV-SW** do Dokumentů. Zavři SOLIDWORKS a spusť **Instalovat.cmd**. Potvrď výzvu správce.
3. Otevři SOLIDWORKS → **Nástroje → Doplňky → AV Tools**. Zaškrtni aktivaci i načítání při spuštění.

> [!IMPORTANT]
> Složka musí zůstat na místě. Registrace odkazuje přímo na DLL uvnitř. Pro přenos oblíbených sad a nastavení použij [Export a Import](INSTALACE.md#prenos).

## Jak vypadá panel

| Drsnost povrchu | Řez | Moment |
| :---: | :---: | :---: |
| ![Volba Ra a úběru](media/finish.png) | ![Formulář řezu](media/cut.png) | ![Formulář momentu](media/moment.png) |

Snímky testovacího panelu 3.2.0 bez aktivního výkresu. Kliknutím otevřeš plnou velikost.

## Co doplněk umí

| Oblast | Co můžeš udělat |
| --- | --- |
| 🎨 Barvy a štětec | Odliš tělesa nebo díly sestavy paletou. U štětce zvol, zda měníš plochu, díl nebo vzhled v sestavě. |
| 📐 Skica | Přidávej vazby jednotlivě, po dvojicích, v řetězci nebo k první entitě. Zelenou skupinu lze přidat přímo na kartu Skica. |
| 👁 Prvky a nástroje | Filtruj viditelnost geometrie, spočítej plochu pro lakování a odhadni spotřebu podle vydatnosti. |
| 🖱 Navigace | Tažením pravým tlačítkem posouvej pohled. Nastav citlivost, práh mezi klikem a tažením i směr kolečka. |
| 🔎 Generátor | Hledej přes Ctrl+F i bez diakritiky. Vyplň formulář, zkontroluj náhled a vlož poznámku nebo značku. |
| ⭐ Oblíbené | Hvězdičkou označ jednu položku. Celý výběr ulož jako pojmenovanou sadu pro další výkresy. |
| 📝 Razítko a kontrola | Vyplň údaje pro kompatibilní razítko, načti výkresový standard a zkontroluj vlastnosti dokumentu. |
| 📄 PDF | Exportuj listy do jednoho PDF. Shift + kliknutí umožní zvolit cíl. [Požadavky a omezení](INSTALACE.md#pdf) |

## Vyzkoušej si první předpis

Na kopii výkresu otevři **Výkres → Generátor → Hrany a drsnost → Drsnost na listu**. Vyber Ra, zadej zkušební hodnotu a zvol způsob úběru. Přes **Do výběru** připrav položku do sady. Pro samostatný text použij **Přidat ihned**, pokud ho formulář nabízí.

**F1** nebo **?** otevře vysvětlení s obrázkem. **Esc** ho zavře.

![Nápověda pro předpis povrchu a hran](media/0.png)

Hodnoty v příkladech jsou ilustrativní. Před vydáním výkresu ověř funkci dílu, požadavky zakázky a jednotlivé listy.

## Pro vývojáře

[Zdrojové soubory C#](AV-Tools/Panel) · [Instalační skript](AV-Tools/Panel/Plugin.ps1) · [Testovací programy](AV-Tools/Tests) · [Sestavení a kontrola](INSTALACE.md#build)

Výchozí prostředí je SOLIDWORKS 2026 x64. Kompatibilita starších ročníků a souběh více verzí zůstávají neověřené.
