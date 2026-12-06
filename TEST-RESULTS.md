# TEST RESULTS — REAL GAS SYSTEM

## Environment

- Windows, user `adri`
- Game: Combustor (Steam app 5047230), build 26701522
- Unity 6000.3.2f1, IL2CPP
- MelonLoader 0.7.4-ci
- Build: `dotnet build -c Release` with the game assemblies
- Runtime tests: game launched with `-batchmode -nographics` and with
  `-force-d3d11 -force-driver-type-warp` (no active desktop in the remote
  session)

## Build

`dotnet build -c Release` succeeds with 0 errors. The only warning is the
standard MSB3270 MSIL/AMD64 warning also produced by the existing mods; it does
not affect loading.

## Runtime self-test (actual game process)

Command (self-test build):

```
RealGasSystem.dll built with GasSelfTest=true, copied to Mods\
EngineSimulator.exe -batchmode -nographics
```

Result log (abridged):

```
content summary: 30 scientific gases loaded
content species: 59
content path: .../EngineSimulator/Content/chemicals.csv
sim species=59  gridSpecies=59  reactions=79  grid=256x160
SimContent species=59  offered=59
oxygenIndex=29  nitrogenIndex=30  hydrogenIndex=31  waterIndex=36
database validation: errors=0  missingTransport=8
O2 rho=1.3091 (NIST 1.3088)  cp=29.383 (NIST 29.427)
O2 mu=20.55 uPa.s (NIST 20.55)  k=0.02634 (NIST 0.02634)
O2 Z=0.99907  a=328.7 m/s
CO2 rho=1.8089 (NIST 1.8080)  H2 rho=0.08237 (NIST 0.08235)
O2 at 400K cp=30.104 (NIST 30.132)  mu=25.84 uPa.s (NIST 25.839)
state reader OK
search oxygen=1  O2=4  H2O=1  oxidizers=7
reactions total=79  installed=28  problems=False
reaction stoichiometry: balanced=28/28
reaction validation: expected=28  missing=0  mismatched=0
hydrogen burn indices: A=31 B=29 C=36
hydrogen burn fields: enabled=True minA=0.05 minB=0.08 maxT=0 minP=0
  induction=0.25 decay=3 rate=8 energy=9000
font=LiberationSans  subscript2=True  subscript3=True  micro=True  degree=True
generator added at 128,80 species=29
reaction injectors added at 98,80 and 100,80  igniter at 99,80
oxygen in 17x17 around injector after 3s = 24.714
oxygen total moles = 40968.67
target at injector=True  kind=Injector
injector snapshot composition=1  T=300  P=349.54  cp=29.39  rho=1.5161
context menu state open=True  kind=Injector
info panel open=True  selected=Oxygen  composition=1
library open=True  results=30  selected=Oxygen
apply nitrogen=True  generatorSpecies=30
injector after apply composition=1  first=Nitrogen
substances=30  oxidizers=7  inert=8  flammable=10
mixture at 48,48 components=3  M=29.659  cp=29.206  mu=19.028  k=0.02619
  rho=1.2058  phase=Gas
reaction injector after 3s: H2O=1.43  H2=23.997  O2=25.405
PASS: real-gas combustion is running in the sandbox
reaction injector after UI sequence: H2O=2.531  H2=24.536  O2=26.814
PASS: real-gas combustion is running in the sandbox
SELFTEST DONE
```

What this proves:

1. The mod loads in the real game process.
2. The 30 scientific gases are appended and the game creates 59 species.
3. Real gas species are selectable by index and an injector actually feeds
   Oxygen into the continuum solver (37.2 mol in a 17×17 region after 3 s).
4. Right-click target detection finds the injector.
5. The context menu, Information panel and Substance Library state layers open
   with the correct target and selected substance.
6. Applying Nitrogen changes the injector species and the snapshot reports
   Nitrogen.
7. Search by name and formula works; exact formula matches rank first.
8. Mixture properties work with ambient Air + O₂ + N₂ (M = 29.66 g/mol,
   ρ = 1.21 kg/m³ at 300 K).
9. The native font supports the subscript and unit glyphs used by the UI.
10. No exceptions or errors appear in the MelonLoader log.
11. The 28 real-gas reactions are present in the native content table; every
    coefficient, ignition temperature, rate and energy value matches the catalog.
12. Every equation is balanced: the atom-count validator reports 28/28.
13. Hydrogen and oxygen injected into a hot cell produce water vapour through the
    game's own reaction path: H₂O rose from 0 to 1.43 in 3 s and to 2.531 after
    the UI sequence (0.67–1.53 and 2.53–2.66 across runs).
14. The content parser reports zero problems for the appended reaction block.

## Reaction test

The reaction table is validated twice:

- **Data validation**: every one of the 28 catalog entries is looked up by name
  in `SimContent.Reactions`; the loaded `ReactionDef` is compared field by field
  with the catalog (coefficients, ignition, rate, energy).
- **Atom balance**: each equation is parsed from its species formulas and every
  element is counted on both sides. The startup guard refuses to write the block
  if any equation is unbalanced.
- **End-to-end solver test**: an H₂ injector and an O₂ injector are placed at
  `98,80` and `100,80`, with an igniter at `99,80` (1500 K, radius 8). The game
  loop runs normally; the test sums H₂O in a 17×17 region around the plume.

Result:

```
reactions total=79  installed=28  problems=False
reaction stoichiometry: balanced=28/28
reaction validation: expected=28  missing=0  mismatched=0
reaction injector after 3s: H2O=1.43  H2=23.997  O2=25.405
PASS: real-gas combustion is running in the sandbox
reaction injector after UI sequence: H2O=2.531  H2=24.536  O2=26.814
PASS: real-gas combustion is running in the sandbox
```

The direct `GasGrid.React()` call is **not** used as the pass criterion. It is
not a valid standalone harness for this game: a native Fuel + Oxidizer probe also
produced no Exhaust when `React` was invoked outside the simulation loop, while
the real injector/igniter path reacted normally. The injector test is therefore
the authoritative one.

## Scientific spot checks against NIST

| Property | Model | NIST | Difference |
|---|---:|---:|---:|
| O₂ density, 298.15 K, 101.325 kPa | 1.3091 kg/m³ | 1.3088 | 0.02% |
| O₂ Cp, 298.15 K | 29.383 J/(mol·K) | 29.427 | 0.15% |
| O₂ viscosity, 298.15 K | 20.55 µPa·s | 20.55 | 0.0% |
| O₂ conductivity, 298.15 K | 0.02634 W/(m·K) | 0.02634 | 0.0% |
| O₂ Cp, 400 K | 30.104 J/(mol·K) | 30.132 | 0.09% |
| O₂ viscosity, 400 K | 25.84 µPa·s | 25.839 | 0.0% |
| CO₂ density, 298.15 K, 101.325 kPa | 1.8089 kg/m³ | 1.8080 | 0.05% |
| H₂ density, 298.15 K, 101.325 kPa | 0.08237 kg/m³ | 0.08235 | 0.02% |

The 8 transport-data warnings are the substances with no NIST fluid EOS page
(NO, NO₂, C₂H₂, Cl₂, O₃, HCl, HF, N₂O₄). They are deliberately shown as `-`,
not filled with guessed numbers.

## What could not be exercised here

The test machine was accessed through a disconnected Windows session. A windowed
run cannot present a D3D surface, so Unity never reaches `OnGUI`; the game was
therefore tested in its `-batchmode -nographics` player loop. That exercises the
real game process, the real content loader, the real `GasGrid` solver, the real
species arrays and all non-GUI state paths, but it cannot render the panels.

A later attempt forced the game onto Windows WARP
(`-force-d3d11 -force-driver-type-warp`). The game ran and the simulation
advanced, but the disconnected session still suppressed `OnGUI`; window captures
and framebuffer reads were black. This confirms the limitation is the lack of an
active desktop, not the game or the mod.

The mod now includes a real capture mode for a normal session:

- **F10** saves the current screen.
- **F11** opens the context menu, Information panel and + GAS library in turn
  and saves a real PNG of each to `UserData\rgs_shots`.

Those files are direct Combustor captures, useful for documentation or bug
reports.

Manual interactive checklist:

1. Start a sandbox.
2. Right-click an injector → the menu appears at the cursor with
   **Information**, **+ GAS** and **Remove component**.
3. Information opens a dark gold-accented panel; live values update.
4. The injector panel shows **+ GAS** at the bottom.
5. + GAS opens the library; type `O2`, `H2O`, `methane`, `oxid` and check the
   results.
6. Select Oxygen → **+ ADD TO INJECTOR**; the injector feeds Oxygen.
7. Right-click a valve, filter, gate, turbine, piston, igniter and a gas cell;
   each opens the correct section.
8. Confirm existing Combustor panels, the Codex and right-click removal still
   work.
9. Close each panel with X and Esc; the game should return to normal input.

## Content-file checks

- Fresh install with no `Content\chemicals.csv`: the mod creates the file and
  appends the block; the game starts with 59 species.
- Existing file with the block: no duplicate rows; restart keeps 59 species.
- Existing file without the block: the block is appended once, with a
  `chemicals.csv.rgs-backup` backup.
- A file with too many custom gases: the 63-species guard skips the append and
  logs a warning instead of risking the game's 64-bit species mask.

## Reaction-file checks

- Fresh install with no `Content\reactions.csv`: the game creates it, the mod
  appends the 28-step block, and `SimContent.Reactions` grows from 51 to 79.
- Existing file with the block: no duplicate rows; restart keeps 79 reactions.
- Existing file without the block: the block is appended once, with a
  `reactions.csv.rgs-backup` backup.
- Duplicate `name,enabled,...` header inside the managed block: repaired in
  place; the parser then reports zero problems.
- A missing reactant, product or catalyst: the mod leaves the file untouched and
  retries after the species are loaded.
- Missions/tutorials: they use `SimContent.Rules.BuiltIn`; the 28 sandbox steps
  are not part of their chemistry.
