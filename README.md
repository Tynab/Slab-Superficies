# SLAB SUPERFICIES TOOL
Tool to help 西山 team of エマール group calculate superficies of multi スラブ.

## MASK
<p align='center'>
<img src='pic/0.png'></img>
</p>

## HOW IT WORKS
The tool asks for the number of areas, then the width `w` and height `h` of each area.

- **Area (m²):** `S = w × h / 1 000 000`, rounded half up (四捨五入) to one decimal, so `2.25` → `2.3`.
- **Total (m²):** `ΣS` is the sum of the rounded areas, so it always equals the column printed above it.

All maths uses `Decimal`, so inputs such as `1.5` grids never pick up binary rounding noise.

## INPUT RULES
- A value **below 30** is read as a number of 910 mm grids (`2` → 1820 mm, `0.5` → 455 mm). A value of **30 or more** is read as millimetres.
- `1,820` is one thousand eight hundred and twenty. A comma that is not a thousands separator (`1,5`) is refused, not guessed.
- Full-width digits and punctuation (`１８２０`, `２．５`) are accepted.
- Units are not accepted: `3.6m` is refused. Type `3600`.
- The area count must be a whole number from 1 to 100.
- Typing `0` goes back one step: on a height it returns to the width, on the next width it returns to the previous height.

## UPDATES
On start the tool reads the latest version and installer link from `Tynab/Tynab` (`ver/Slab Superficies`, `app/Slab Superficies`). It only accepts an installer that:

1. is an `.msi` under `https://github.com/Tynab/Slab-Superficies/releases/download/<tag>/`, and
2. whose tag matches the announced version.

The SHA-256 of the installer comes from `sha/Slab Superficies` in `Tynab/Tynab` if that file exists, otherwise from the `digest` that GitHub records for the release asset. The installer runs only if the downloaded file matches. When no hash can be found, the tool offers to open the release page instead of installing. A slow or broken network never blocks the calculator; the update window can always be closed (Esc or Alt+F4).

## RELEASING
1. Bump the version in `My Project/AssemblyInfo.vb`, `ApplicationVersion` in the `.vbproj`, `app_ver` in `Resources.resx`, and `ProductVersion` (with a new `ProductCode`) in the setup project.
2. Build the setup project and tag **the commit that contains the version bump** as `v<version>`.
3. Upload `Slab.Superficies.Setup.msi` to that release. GitHub then records its SHA-256 digest.
4. Update `ver/Slab Superficies` and `app/Slab Superficies` (and optionally `sha/Slab Superficies`) in `Tynab/Tynab`.

Note: the tags up to `v22.11.24` sit one commit before their version bump.

## BUILDING
- App: Visual Studio 2022 or `msbuild "Slab Superficies/Slab Superficies.vbproj" /p:Configuration=Release` (.NET Framework 4.8.1).
- Tests: `dotnet test "Slab Superficies.Tests/Slab Superficies.Tests.vbproj"`. The tests also run on .NET 8, so they work on Linux and macOS.
- Images are stored in git as normal binary files (no Git LFS).

## CODE DEMO
```vb
''' <summary>
''' Area in m², rounded half up (四捨五入) to one decimal: 2.25 → 2.3, 2.24 → 2.2.
''' </summary>
Public Function Superficies(w As Decimal, h As Decimal) As Decimal
    Return Math.Round(w * h / 1000000D, 1, MidpointRounding.AwayFromZero)
End Function
```
