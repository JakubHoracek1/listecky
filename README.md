# Lístečky

Nativní aplikace pro Windows (C#, WPF, .NET 10): korková nástěnka s připínacími lístečky.

![Ukázka aplikace](docs/screenshot.png)

## Co umí

- nový lísteček dvojklikem na korek, tlačítkem nebo `Ctrl+N`
- přetahování lístečků za horní okraj
- špendlík: kliknutím lísteček připnete (červený) a nejde posunout
- pět barev, paleta se ukáže po najetí myší
- mazání a obnovení smazaného (`Ctrl+Z`, v rámci jednoho spuštění)
- „Smazat vše“: odstraní všechny lístečky najednou (po potvrzení, nejde vrátit)
- hledání bez ohledu na diakritiku a velikost písmen (`Ctrl+F`)
- automatické ukládání
- rychlost i při stovkách tisíc lístečků: kreslí se jen ty v zobrazené části nástěnky a ty, které
  nejsou celé zakryté jinými (zakryté se přeskočí, drobné proužky zpod hromady také)
- vzhled: dřevěný rám a korek, papír s ohnutým rohem, 3D špendlíky a animace

Textury a ikona vznikají kódem (`Views/Textures.cs`, `tools/make-icon.ps1`). Písmo
[Patrick Hand](https://fonts.google.com/specimen/Patrick+Hand) je přibalené pod licencí
[SIL OFL](src/Listecky/Assets/Fonts/OFL.txt).

## Spuštění

Potřebujete Windows 10/11 a [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
dotnet run --project src/Listecky
dotnet test
```

Data a logy jsou v `%APPDATA%\Listecky`. Jinou složku lze nastavit proměnnou `LISTECKY_DATA_DIR`,
například pro čistou nástěnku při ukázce:

```powershell
$env:LISTECKY_DATA_DIR = "$env:TEMP\listecky-ukazka"
dotnet run --project src/Listecky
```

## Použité knihovny

| Knihovna | K čemu slouží |
|---|---|
| [WPF-UI](https://github.com/lepoco/wpfui) | moderní okno, tlačítka, vyhledávací pole, ikony |
| [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) | MVVM: vlastnosti a příkazy |
| [LiteDB](https://github.com/litedb-org/LiteDB) | vložená databáze v jednom souboru |
| [Microsoft.Extensions.Hosting](https://learn.microsoft.com/dotnet/core/extensions/generic-host) | dependency injection |
| [Serilog](https://serilog.net) | logování do souboru |
| [Microsoft.Xaml.Behaviors](https://github.com/microsoft/XamlBehaviorsWpf) | chování pro tažení a reakce na události |
| [xUnit](https://xunit.net) | jednotkové testy |

## Struktura

```
src/Listecky/
  Models/       data lístečku
  Services/     ukládání (INoteRepository, LiteDB), cesty
  ViewModels/   logika nástěnky a lístečku
  Views/        okno, lísteček, textury
  Behaviors/    přetahování
  Converters/   převody hodnot pro XAML
  Themes/       paleta a styly
  Assets/       písmo a ikona
tests/Listecky.Tests/
```

Logika je ve ViewModelech a k úložišti přistupuje přes rozhraní, takže ji lze testovat bez okna.

## Poznámka k vývoji

Projekt vychází z oficiálních šablon `dotnet new wpf` a `dotnet new xunit`. Při vývoji byl použit
AI asistent (Claude), což je vidět i v historii commitů.
