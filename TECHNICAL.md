# REAL GAS SYSTEM — technical documentation

## 1. Audit of the real environment

The audit was performed against the installed game, not against assumptions.

| Item | Finding |
|---|---|
| Game | Combustor (Steam app 5047230), `EngineSimulator.exe` |
| Build | 26701522 |
| Engine | Unity 6000.3.2f1, IL2CPP |
| Loader | MelonLoader 0.7.4-ci (0.7.3+ supported) |
| Game assembly | `MelonLoader\Il2CppAssemblies\Assembly-CSharp.dll` |
| Namespace | `Il2CppGasSim` (game namespace `GasSim`) |
| UI | IMGUI, native skin in `Il2CppGasSim.SimSkin` |
| Font | LiberationSans (subscripts, µ, °, ³, · available) |
| Accent | `SimSkin.Accent` = RGB(0.98, 0.72, 0.18), warm gold |
| Ink | `SimSkin.Ink` = near-white |
| HUD | `GasSimHud.OnGUI`, per-component panels, Codex, Inspector |
| Gas solver | `GasSimulation` + `GasGrid` continuum grid |
| Gas content | `Content/chemicals.csv`, format 9 (sandbox only) |
| Existing context menu | **None.** The game uses right-click to remove parts. |
| Native species | 29 built-in sandbox gases (Air, Fuel, Oxidizer, …) |

The game has no tank or pipe components. The continuum grid is the pipe and
volume; injectors, valves, filters, one-way gates, turbines, pistons and igniters
are the components. The mod integrates with those and does not create duplicates.

Because no dedicated context menu existed, the mod adds a small native-styled
context menu on right-click. It keeps a **Remove component** row so the original
right-click removal remains available. The game's own panels, Codex and solver
are not replaced.

## 2. Architecture

```
RealGasSystem/
  RealGasSystemMod.cs          Harmony patches, reference caching, input blocking
  Data/
    SubstanceDefinition.cs     Scientific record model
    GasDatabase.cs             Offline catalogue + search + dry-air model
    GasData.Generated.cs       Generated from NIST data
    chemicals-rgs.csv          Generated sandbox content block
  Science/
    ThermodynamicModel.cs      Peng-Robinson, Shomate Cp, transport, mixtures
    GasState.cs                Reads GasGrid cells/components into snapshots
  Game/
    GasComponentIntegration.cs Content augmentation, target detection, species mapping
  UI/
    NativeUi.cs                Native skin adapter, localisation, helpers
    GasContextMenu.cs          Right-click menu
    GasInformationPanel.cs     Information panel
    SubstanceLibraryUI.cs      + GAS library
  Validation/
    GasDataValidator.cs        Startup data sanity check
  SelfTest.cs                  Headless runtime checks (RGS_SELFTEST only)
```

The mod only reads public game state and calls public device methods. It does not
patch `GasGrid.Step`, the solver, reactions or save files.

## 3. Native content integration

Combustor reads sandbox gases from:

```
%USERPROFILE%\AppData\LocalLow\DefaultCompany\EngineSimulator\Content\chemicals.csv
```

The first 29 rows are addressed by position by the built-in demos and missions.
The mod never moves or edits them. It appends a marked block of 30 scientific
gases after them, then calls `SimContent.Reload()`.

- A one-time backup is written as `chemicals.csv.rgs-backup`.
- A 63-species guard prevents appending if the player already has too many
  custom gases (the game uses a 64-bit active mask).
- If the content file does not exist yet, the mod creates it from
  `SimContent.WriteSpeciesCsv(SimContent.Species)` and then appends the block.
- The block is also embedded in the DLL as a fallback for single-file installs.

The scientific species become ordinary `SpeciesDef` entries. Their game-solver
values are scaled to Combustor's Air-relative units:

- `molarMass` = real molar mass / 28.97
- `heatCapacity` = real molar heat capacity / 29.10
- `diffusivity` = sqrt(28.97 / real molar mass) × 0.6, clamped 0.08–2.0

These are simulation parameters, not the values shown in the scientific panel.
The panel always shows the real SI values.

## 4. Scientific data

### Sources

- NIST Chemistry WebBook, SRD 69:
  - Gas-phase Shomate heat capacities.
  - Phase-change and critical data.
- NIST Thermophysical Properties of Fluid Systems:
  - Isothermal data at 298.15 K and 101.325 kPa.
  - A second isothermal point at 400 K, used to fit the temperature dependence.
- Dry air: standard reference model mixture (ISO 2533 / NIST air properties).
- A small number of critical constants for substances without a NIST fluid EOS
  page are from standard reference data and are explicitly marked in the notes.

### Reference conditions

- Standard: 298.15 K, 101.325 kPa.
- Water vapour: 298.15 K, 3.169 kPa (saturated vapour).
- Reference density, Cp, Cv, viscosity and thermal conductivity are stored at
  those conditions.

### Dynamic models

- **Heat capacity**: NIST Shomate equation
  `Cp = A + B·t + C·t² + D·t³ + E/t²`, `t = T/1000`.
  Ethane, propane and n-butane use their NIST tabulated Cp curves with linear
  interpolation.
- **Density / compressibility**: Peng-Robinson EOS, gas root.
- **Viscosity and thermal conductivity**: power-law fit between the NIST values
  at 298.15 K and 400 K:
  `µ(T) = µ298 · (T/298.15)^n`.
  This is an approximation, not a reference multiparameter equation.
- **Mixtures**: mole-weighted molar mass and Cp; Wilke mixing rule for viscosity;
  mole-weighted conductivity; Kay pseudo-critical constants for Peng-Robinson.
- **Pressure estimate**: the game's pressure is a simulation quantity. The panel
  converts it to an absolute estimate by assuming the sandbox ambient
  (amount 1, 300 K) is 1 atm. The conversion is labelled as an estimate.
- **Phase**: gas / supercritical / liquid-not-modelled, based on the critical
  point and normal boiling point. Combustor does not condense gas; the panel
  states this.

### Missing data

NO, NO₂, C₂H₂, Cl₂, O₃, HCl, HF and N₂O₄ have no NIST fluid EOS page. Their
thermodynamic data and critical T are present; viscosity and thermal conductivity
are shown as `-`. The UI never substitutes invented values.

## 5. UI integration

- `GasSimHud.OnGUI` postfix draws the context menu, Information panel and
  Substance Library.
- `GasSimHud.DrawInjectorPanel` postfix adds the native **+ GAS** button.
- `GasSimInput.Update` prefix blocks world input while a mod panel is open and
  detects right-clicks on compatible components.
- `GasSimHud.BlocksPointer` / `OverPanel` postfixes report the mod panels as
  native panels.
- All styles are copied from `SimSkin` after the game has built them:
  `Panel`, `Label`, `Title`, `Dim`, `Button`, `TextField`, `ListItem`, `Card`.
  Colours use `SimSkin.Accent` and `SimSkin.Ink`.
- Formulas use Unicode subscripts only when the native font reports the glyphs
  (`Font.HasCharacter`). LiberationSans does, so the UI shows O₂, CO₂, CH₄, etc.
- The UI is bilingual: English and Spanish, following `L.Language`.

## 6. Performance and reliability

- Static database and generated table; no per-frame file or network access.
- Content setup retries at most every 2 s and stops after success.
- Live snapshots refresh at 6.7 Hz while a panel is open.
- Styles are cached per HUD instance.
- Every reader and UI entry point is wrapped against invalid/null game state.
- Panels close on scene change; Harmony patches are removed on deinitialisation;
  the 1×1 UI texture is destroyed on unload.
- The mod does not modify the game's solver, reactions, saves or share codes.

## 7. Unsupported / intentionally not implemented

- Operational fuel-oxidizer recipes, ignition, combustion and detonation.
- Condensation, boiling and multiphase flow inside the grid.
- Separate tanks and pipes (the game has no such parts).
- Real multiparameter transport equations (NIST REFPROP-style); a documented
  power-law fit is used instead.
- Full composition-dependent mixture critical loci (Kay's rule is used).
