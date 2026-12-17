using System;
using System.Globalization;
using System.Text.RegularExpressions;

public class Recipe
{
    public string Category, Name, Hint, Pattern, Icon;
    public string[] Fields;

    private Func<string[], string> extraCheck;

    private static Recipe Create(string category, string name, string icon, string hint, string pattern,
                                 Func<string[], string> extraCheck, params string[] fields)
    {
        return new Recipe {
            Category = category, Name = name, Icon = icon, Hint = hint,
            Pattern = pattern, Fields = fields, extraCheck = extraCheck
        };
    }

    private static bool TryNumber(string value, out decimal number)
    {
        number = 0m;
        if (!Regex.IsMatch(value, @"^[+-]?[0-9]+(?:[.,][0-9]+)?$")) return false;
        return decimal.TryParse(value.Replace(',', '.'), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                                CultureInfo.InvariantCulture, out number);
    }

    private static decimal Number(string value)
    {
        decimal result;
        TryNumber(value, out result);
        return result;
    }

    private static Func<string[], string> Ordered(int lower, int upper, string quantity)
    {
        return values => Number(values[lower]) > Number(values[upper])
            ? "Dolní mez pro „" + quantity + "“ musí být menší nebo rovna horní." : null;
    }

    private static Func<string[], string> Integer(int index, int lower, int upper, string label)
    {
        return values => {
            var value = Number(values[index]);
            return value != decimal.Truncate(value) || value < lower || value > upper
                ? label + " musí být celé číslo v rozsahu " + lower + " až " + upper + "." : null;
        };
    }

    private static Func<string[], string> Format(int index, string expression, string message)
    {
        return values => Regex.IsMatch(values[index], expression, RegexOptions.CultureInvariant) ? null : message;
    }

    private static Func<string[], string> Both(params Func<string[], string>[] checks)
    {
        return values => {
            foreach (var check in checks)
            {
                string error = check(values);
                if (error != null) return error;
            }
            return null;
        };
    }

    public string Validate(string[] values)
    {
        if (values == null || Fields == null || values.Length != Fields.Length)
            return "Počet hodnot neodpovídá formuláři.";

        var normalized = new string[values.Length];
        for (int i = 0; i < Fields.Length; i++)
        {
            string[] field = Fields[i].Split('|');
            string label = field[0];
            string unit = field[1];
            string options = field.Length > 2 ? field[2] : "";
            string value = (values[i] ?? "").Trim();
            normalized[i] = value;
            if (value.Length == 0 && unit=="volitelně") continue;
              if (value.Length == 0) return "Doplňte pole „" + label + "“.";
            foreach (char character in values[i])
                if (char.IsControl(character)) return "Pole „" + label + "“ musí být na jednom řádku.";

            if (options.Length != 0)
            {
                if (Array.IndexOf(options.Split(';'), value) < 0)
                    return "Vyberte platnou možnost pro „" + label + "“.";
                continue;
            }

            if (unit == "text" || unit=="volitelně") continue;

            decimal number;
            if (!TryNumber(value, out number))
                return "Pole „" + label + "“ vyžaduje číslo, například 0,25.";
            if (unit == "± mm")
            {
                if (number == 0m) return "Odchylka „" + label + "“ nesmí být nulová.";
            }
            else if (number <= 0m)
                return "Hodnota „" + label + "“ musí být kladná.";
        }

        return extraCheck == null ? null : extraCheck(normalized);
    }

    private static string CutQuality(string[] values)
    {
        // ISO 9013 ranges in millimetres. Method and actual thickness determine applicability.
        decimal thickness = Number(values[1]);
        decimal min = values[0] == "Kyslíkový plamen" ? 3m : 0.5m;
        decimal max = values[0] == "Kyslíkový plamen" ? 300m : values[0] == "Plazma" ? 150m : 32m;
        if (thickness < min || thickness > max)
            return "Tloušťka leží mimo rozsah zvolené metody podle ISO 9013.";
        return null;
    }

    static string ValidateWeld(string[] v){
        if(v[0]=="Koutový" && !Regex.IsMatch(v[2],@"^[az][0-9]+([.,][0-9]+)?$"))
            return "U koutového svaru zadej například a3 nebo z5.";
        if(v[0]!="Koutový"&&Regex.IsMatch(v[2],@"^[az]"))return "U tohoto typu svaru zadej číselný rozměr bez a nebo z.";
        if(v[2]!="" && (!Regex.IsMatch(v[2],@"^[azs]?[0-9]+([.,][0-9]+)?$")||!Regex.IsMatch(v[2],@"[1-9]")))
            return "Zkontroluj rozměr svaru.";
        if(v[3]!=""&&!AVPanel.NativeWeldLengthValid(v[3]))return "Zadej délku, např. 40 nebo 3x20(15).";
        if(v[7]=="Ano"&&(v[1]!="Oboustranně"||!v[3].Contains("(")))return "Střídání vyžaduje oboustranný přerušovaný svar.";
        return v[4].Length>20?"Zkrať popis procesu na 20 znaků.":null;
    }
    static string ValidateGtol(string[] v){
        bool form=Array.IndexOf(new[]{"Přímost","Rovinnost","Kruhovitost","Válcovitost"},v[0])>=0;
        if(form&&v[4]+v[5]+v[6]!="")return "Tolerance tvaru se zadává bez základen.";
        if((v[0]=="Kolmost"||v[0]=="Sklon"||v[0]=="Rovnoběžnost"||v[0].Contains("házení")||v[0]=="Souosost"||v[0]=="Souměrnost")&&v[4]=="")
            return "Urči primární základnu.";
        if(v[2]=="⌀"&&Array.IndexOf(new[]{"Přímost","Poloha","Kolmost","Sklon","Rovnoběžnost","Souosost"},v[0])<0)
            return "U této charakteristiky použij pole bez ⌀.";
        if(v[3]!="Bez"&&Array.IndexOf(new[]{"Přímost","Poloha","Kolmost","Sklon","Rovnoběžnost","Souosost","Souměrnost"},v[0])<0)
            return "Zvol bez modifikátoru. M a L vyžadují vhodný prvek velikosti.";
        for(int i=4;i<=6;i++){
            if(v[i]=="")continue;
            if(!Regex.IsMatch(v[i],@"^[A-Z]{1,2}(-[A-Z]{1,2})?$")||i>4&&v[i-1]=="")return "Základny vyplň postupně velkými písmeny.";
            for(int j=4;j<i;j++)if(v[j]==v[i])return "Základna je uvedena vícekrát.";
        }
        return null;
    }
    public static Recipe[] All()
    {
        return new[] {
            Create("Tepelné zpracování", "Kalení a popouštění", "heat",
                "Zvolte ověřené meze v HRC. Uveďte zkušební místa a stav dílu. Plochy vymezte v pohledech.",
                "Kalit a popustit na {0} až {1} HRC. Tvrdost ověřit v místech {2}.",
                Both(Ordered(0, 1, "tvrdost"), values => Number(values[0]) < 20m || Number(values[1]) > 70m
                    ? "Pro tento formulář zadejte HRC v rozsahu 20 až 70." : null),
                "Dolní mez|HRC|", "Horní mez|HRC|", "Zkušební místa|text|"),
            Create("Tepelné zpracování", "Cementace a kalení", "heat",
                "Vymezte cementované plochy, rozhodnou mez tvrdosti pro CHD a měřicí podmínky. Ve výkresu označte dotčené plochy.",
                "Plochy {0} cementovat a kalit. CHD {1} až {2} mm, kritérium a postup měření {3}.",
                Ordered(1, 2, "CHD"),
                "Cementované plochy|text|", "Dolní mez CHD|mm|", "Horní mez CHD|mm|", "Kritérium a měřicí postup|text|"),
            Create("Tepelné zpracování", "Nitridace", "heat",
                "Určete měřicí podmínky NHD a povrchovou tvrdost včetně metody a zatížení. Chráněné plochy zakreslete.",
                "Plochy {0} nitridovat. NHD {1} až {2} mm. Požadavky na tvrdost a kontrolu {3}.",
                Ordered(1, 2, "NHD"),
                "Nitridované plochy|text|", "Dolní mez NHD|mm|", "Horní mez NHD|mm|", "Tvrdost a kontrola|text|"),
            Create("Tepelné zpracování", "Indukční kalení", "heat",
                "V detailu vyznačte začátek a konec pásma, přechody, požadovanou tvrdost i zkušební místa.",
                "Indukčně kalit dle detailu {0}. SHD {1} až {2} mm. Kritérium a postup měření {3}.",
                Ordered(1, 2, "SHD"),
                "Detail|text|", "Dolní mez SHD|mm|", "Horní mez SHD|mm|", "Kritérium a měřicí postup|text|"),
            Create("Plech", "Výpalek z plechu", "cut",
                "Specifikaci materiálu, tloušťku a počet ověřte proti modelu a kusovníku. Výrobní geometrii nese výkres nebo rozvin.",
                "Výpalek z plechu {0}, tloušťka {1} mm, počet {2} ks. Metoda řezání: {3}.",
                Integer(2, 1, int.MaxValue, "Počet kusů"),
                "Označení materiálu|text|", "Tloušťka|mm|", "Počet|ks|", "Metoda řezání|text|Laser;Plazma;Kyslíkový plamen;Vodní paprsek"),
            Create("Plech", "Jakost tepelného řezu", "cut",
                "Pro zvolený proces, tloušťku a řez určete třídu u a Rz5. Požadavek vyznačte u příslušného řezu nebo odkazem v pohledu. Rozměrový požadavek stanovte zvlášť.",
                "Tepelné řezy {2} dle ISO 9013:2017 včetně Amd 1:2024. Proces: {0}, tloušťka {1} mm. Rozsah u {3}, rozsah Rz5 {4}.",
                CutQuality,
                "Metoda|text|Kyslíkový plamen;Plazma;Laser", "Tloušťka|mm|", "Identifikace řezů|text|",
                "Rozsah u|text|1;2;3;4;5", "Rozsah Rz5|text|1;2;3;4"),
            Create("Plech", "Kód jakosti ISO 9013", "cut",
                "Ověřte rozsah použití dle ISO 9013 včetně Amd 1:2024. U laseru potvrďte rozměrové podmínky s dodavatelem. Značku doplňte do pohledu.",
                "ISO 9013-{2}{3}{4}", CutQuality,
                "Metoda|text|Kyslíkový plamen;Plazma;Laser", "Tloušťka|mm|",
                "Kolmost nebo úhel řezu u|text|1;2;3;4;5", "Struktura povrchu Rz5|text|1;2;3;4", "Rozměrová třída|text|1;2"),
            Create("Svařence", "Značka svaru", "weld",
                "Vyber jednu hranu spoje v pohledu. Systém A. U koutového svaru a označuje účinnou výšku a z délku odvěsny. Ověř stranu a systém značení v dokumentu. Pro systém B otevři nativní příkaz. Prázdná délka se nevypisuje.",
                "{0}  {2}  {3}  •  {1}  {4}", ValidateWeld,
                "Typ svaru|text|Koutový;Tupý I;Tupý V;Tupý V s podložkou;Tupý U;Tupý J;Jednostranně zkosený;Bodový;Švový;Děrový;Zkosený s podložkou;Zpětný;Tupý;Bodový vystředěný;Švový vystředěný",
                "Umístění|text|Na straně šipky;Na opačné straně;Oboustranně",
                "Rozměr|volitelně|","Délka nebo úseky|volitelně|","Proces / WPS|volitelně|",
                "Po obvodu|text|Ne;Ano","Montážní svar|text|Ne;Ano","Střídavé úseky|text|Ne;Ano"),
            Create("Svařence", "Metoda svařování", "weld",
                "Číslo označuje proces podle ISO 4063. MIG používá inertní plyn, MAG aktivní. Geometrii spoje a požadavky WPS doplňte zvlášť.",
                "Metoda svařování dle ISO 4063:2023 – {0}.", null,
                "Proces|text|111 – Ručně obalenou elektrodou;121 – Pod tavidlem, drát;131 – MIG, plný drát;135 – MAG, plný drát;136 – MAG, tavidlová náplň;138 – MAG, kovová náplň;141 – TIG, plný přídavný materiál;21 – Odporové bodové;311 – Kyslíko-acetylenové"),
            Create("Svařence", "Obecné tolerance svařence", "weld",
                "Třídy volte samostatně pro délky a úhly a pro přímost, rovinnost a rovnoběžnost. Vymezte výrobní stav. Místní tolerance ponechte v pohledech.",
                "Všeobecné tolerance svařence dle ISO 13920:2023, třídy {0}{1}, pro stav {2}.",
                null,
                "Délky a úhly|text|A;B;C;D", "Geometrie|text|E;F;G;H", "Výrobní stav a rozsah|text|"),
            Create("Svařence", "Značky svarů a WPS", "weld",
                "Do pohledů vložte skutečné značky ISO 2553. Zkontrolujte stranu šipky, rozměr a nebo z, délku, počet a mezery přerušovaného svaru. WPS musí odpovídat spoji.",
                "Výkresové značky svarů dle ISO 2553:2019, systém {0}. Svary {1} provést dle WPS {2}.",
                null,
                "Systém značek|text|A;B", "Identifikace svarů|text|", "Označení WPS a revize|text|"),
            Create("Svařence", "Kvalita a vizuální kontrola", "weld",
                "Ověřte materiál a postup v rozsahu normy. Kritické svary a odlišné požadavky vyznačte v příslušném pohledu.",
                "Svary {0}, stupeň kvality {1} dle {2}. Vizuální kontrola dle ISO 17637:2016 v rozsahu {3}.",
                null,
                "Identifikace svarů|text|", "Stupeň kvality|text|B;C;D",
                "Norma kvality|text|ISO 5817:2023;ISO 10042:2018", "Rozsah vizuální kontroly|text|"),
            Create("Hrany a drsnost", "Drsnost na listu", "surface",
                "První hodnota platí obecně. Odlišné požadavky uveď i u ploch v pohledech. Do závorky lze dát jejich přehled nebo prázdnou značku. Závorky okolo celé značky jsou zachovány pro starší sady.",
                "{0} {1} µm", AVPanel.ValidateFinish,
                "Hlavní parametr|text|Ra;Rz","Hodnota|µm|","Uspořádání|text|Jen hlavní značka;Výjimky v závorce;Prázdná značka v závorce;Celá značka v závorce","Výjimky|volitelně|","Úběr|volitelně|"),
            Create("Hrany a drsnost", "Hrany neurčitého tvaru", "edge",
                "U místní značky vyber hranu nebo vrchol v pohledu. Mínus označuje úbytek materiálu, plus přesah. Pro přesné sražení úhlem a rozměrem použij kótu zkosení.",
                "{1}{2} mm  •  {0}", v=>AVPanel.ValidateEdgeMark(v[1],v[2]),
                "Platnost|text|Vybraná hrana;Obecně na listu","Směr|text|-;+;±","Mez odchylky|mm|"),
            Create("Hrany a drsnost", "Drsnost u hrany", "surface",
                "Vyber jednu hranu v pohledu. Značka se váže na výběr. Další parametry upravíš v SOLIDWORKSu.",
                "{0} {1} µm", v=>Regex.IsMatch(v[2], "^[012]$")?null:"Vyber způsob výroby.","Parametr|text|Ra;Rz","Hodnota|µm|","Úběr|volitelně|"),
            Create("Hrany a drsnost", "Přechodová hrana", "edge",
                "ISO 21204 rozlišuje tvar a variantu předpisu. Vložte grafickou značku, nominální geometrii a podle varianty také toleranci a meze.",
                "Přechodové hrany {0} dle předpisu ISO 21204:2020 v detailu {1}.",
                null,
                "Identifikace hran|text|", "Detail s grafickým předpisem|text|"),
            Create("Hrany a drsnost", "Textura povrchu Ra nebo Rz", "surface",
                "Vložte značku textury podle ISO 21920-1. Parametr a mez zvolte podle funkce. Podmínky měření, směr stop, úběr a výjimky podle potřeby.",
                "Plochy {0}: {1} {2} µm, podle značky a podmínek uvedených v detailu {3}.",
                null,
                "Plochy|text|", "Parametr|text|Ra;Rz", "Hodnota|µm|", "Detail se značkou|text|"),
            Create("Geometrie", "Geometrická tolerance", "gps",
                "Základny vyplň v pořadí od primární. U tolerancí tvaru se základny nezadávají. Pro vazbu vyber prvek v pohledu. Volný rámeček musíš přiřadit k prvku nebo vymezit jeho platnost.",
                "{0}  {1}  {2}  {3}  {4}  {5}  {6}", ValidateGtol,
                "Charakteristika|text|Přímost;Rovinnost;Kruhovitost;Válcovitost;Profil čáry;Profil plochy;Rovnoběžnost;Kolmost;Sklon;Poloha;Souosost;Souměrnost;Kruhové házení;Celkové házení",
                "Tolerance|mm|","Toleranční pole|text|Bez ⌀;⌀","Modifikátor|text|Bez;M;L",
                "Základna 1|volitelně|","Základna 2|volitelně|","Základna 3|volitelně|","Vložení|text|Na vybraný prvek;Volný rámeček"),
            Create("Geometrie", "Značka základny", "gps",
                "Vyber hranu nebo vhodnou kótu v pohledu. Písmeno musí souhlasit s odkazem v tolerančním rámečku.",
                "{0}",Format(0,@"^[A-Z]{1,2}$","Zadej jedno nebo dvě velká písmena."),"Označení základny|text|"),
            Create("Obecné", "Rozměrové tolerance ISO 2768:2026", "gps",
                "Příklady tříd z dostupných podkladů jsou f, m, c a v. Zvolenou třídu ověř v platném úplném znění normy podle funkce a tabulky mezí. Rozsah normy zahrnuje jednotlivě netolerované délkové rozměry velikosti od 0,5 do 4 000 mm a úhlové rozměry velikosti. Vzdálenosti os, polohu, tvar, sražení a zaoblení řeš samostatně. Ověř vydání sjednané pro zakázku a aktuální české převzetí.",
                "Všeobecné tolerance lineárních a úhlových rozměrů velikosti dle ISO 2768:2026, třída {0}, rozsah {1}.",
                null,
                "Třída dle ISO 2768:2026|text|", "Rozsah rozměrů velikosti a výjimky|text|"),
            Create("Obecné", "Historické tolerance ISO 2768-1:1989", "gps",
                "Použijte jen při smluvně určeném historickém vydání. Třídy f, m, c a v patří k tomuto vydání. Geometrickou třídu automaticky nepřipojujte.",
                "Všeobecné rozměrové tolerance dle ISO 2768-1:1989, třída {0}, rozsah {1}.",
                null,
                "Historická třída|text|f;m;c;v", "Rozsah a výjimky|text|"),
            Create("Obecné", "Obecný profil ISO 22081", "gps",
                "Obecnou geometrii předepište skutečným tolerančním rámečkem profilu povrchu. Ověřte soustavu základen, potřebné stupně volnosti a výjimky. U kombinace stanovte samostatný rozsah rozměrové specifikace.",
                "Obecná geometrická specifikace dle ISO 22081:2021 pro {0}, viz toleranční rámeček {1}.",
                null,
                "Rozsah a výjimky|text|", "Odkaz na toleranční rámeček|text|"),
            Create("Povrchy", "Práškový lak", "coat",
                "Ověřte odstín ve vzorníku RAL Classic. Tloušťku, lesk, strukturu a předúpravu určete podle provozní funkce. Hranice maskování vyznačte v pohledu.",
                "Plochy {0} práškově lakovat odstínem RAL {1}, suchá vrstva {2} až {3} µm. Povrch a předúprava dle {4}.",
                Both(Format(1, @"^[1-9][0-9]{3}$", "Odstín RAL Classic zadejte jako čtyři číslice s nenulovým začátkem."),
                     Ordered(2, 3, "tloušťka vrstvy")),
                "Lakované plochy|text|", "RAL Classic|text|", "Dolní mez tloušťky|µm|",
                "Horní mez tloušťky|µm|", "Specifikace povrchu a předúpravy|text|"),
            Create("Povrchy", "Ochranný nátěrový systém", "coat",
                "Určete skutečný nátěrový systém, prostředí, očekávanou trvanlivost a přípravu. Způsob měření tloušťky stanovte samostatně.",
                "Plochy {0} chránit nátěrovým systémem {1}, prostředí {2}, NDFT {3} µm.",
                null,
                "Plochy|text|", "Specifikace systému|text|", "Kategorie prostředí|text|", "Jmenovitá tloušťka NDFT|µm|"),
            Create("Obrábění", "Značka z knihovny SW", "thread",
                "SOLIDWORKS vykreslí symbol ze své knihovny. Pro automaticky aktualizovaný rozměr díry použij Další značky SOLIDWORKS → Popis díry. Zde zadáváš vlastní popis.",
                "{0}  {1}",v=>v[1].Length>16?"Zkrať popis na 16 znaků.":null,
                "Značka|text|Průměr;Hloubka;Válcové zahloubení;Kuželové zahloubení;Sférický průměr;Čtverec;Plus/minus;Kuželovitost;Sklon;Obalová podmínka;Maximum materiálu;Minimum materiálu;Volný stav;Spojitý prvek",
                "Hodnota nebo popis|volitelně|","Umístění|text|Vybraný prvek;Volně na listu"),
            Create("Obrábění", "Metrický slepý závit", "thread",
                "Použijte platnou kombinaci jmenovitého průměru, stoupání a třídy tolerance. Ve výkresu vytvořte skutečnou kótu závitu s vymezením hloubky. Ověřte prostor pro výběh, dno a nástroj.",
                "Otvory {0}: závit M{1} × {2} – {3}, délka plného profilu {4} mm. Hloubka předvrtání {5} mm.",
                Both(Format(3, @"^[0-9]+[A-Z](?:[0-9]+[A-Z])?$", "Pro vnitřní závit zadejte třídu s velkým písmenem, například 6H."),
                     values => Number(values[5]) <= Number(values[4]) ? "Předvrtání musí být hlubší než plný profil závitu." : null),
                "Označení otvorů|text|", "Jmenovitý průměr|mm|", "Stoupání|mm|",
                "Třída vnitřního závitu|text|", "Délka plného profilu|mm|", "Hloubka předvrtání|mm|"),
            Create("Odlitky", "Obecné tolerance odlitku", "cast",
                "DCTG a GCTG volte podle výrobní technologie. Ověřte přípustné stupně a zvlášť toleranci tloušťky stěny. Základny a místní výjimky označte v pohledech.",
                "Odlitek dle ISO 8062-3:2023, DCTG {0}, GCTG {1}. Rozsah a výjimky: {2}.",
                Both(Integer(0, 1, 15, "DCTG"), Integer(1, 2, 8, "GCTG")),
                "Rozměrový stupeň DCTG|číslo|", "Geometrický stupeň GCTG|číslo|", "Rozsah a výjimky|text|"),
            Create("Odlitky", "Přídavek na obrábění odlitku", "cast",
                "Ověřte vazbu RMA na stupeň RMAG a skutečnou geometrii. Uveďte přídavek na plochu a označte jednotlivé plochy nebo obecný rozsah v pohledu.",
                "Obráběné plochy odlitku {0}: ISO 8062-3:2023, RMAG {1}, RMA {2} mm na plochu.",
                null,
                "Obráběné plochy|text|", "Stupeň RMAG|text|A;B;C;D;E;F;G;H;J;K",
                "Přídavek na plochu|mm|")
        };
    }
}
