# REAL GAS SYSTEM — Combustor mod

REAL GAS SYSTEM adds a scientific gas and substance layer to **Combustor**. It is
designed as a native feature: the information panel and the substance library use
Combustor's own IMGUI skin, fonts, colours, buttons and layout rules.

There is no external window, browser or separate application.

## What it adds

- **Right-click context menu** on gas components (injectors, valves, filters,
  one-way gates, turbines, pistons and igniters).
  - Information
  - + GAS
  - Remove component (preserves Combustor's original right-click removal)
- **Native Information panel** with live pressure, temperature, density,
  viscosity, thermal conductivity and composition.
- **+ GAS button** in the native injector panel (and in the context menu).
- **Integrated substance library** with search by name or formula, category
  filters, scientific details and add-to-injector.
- **30 substances** in the bundled database: the 13 requested gases plus CO,
  NO, NO₂, SO₂, H₂S, ethane, propane, n-butane, ethylene, acetylene, chlorine,
  fluorine, ozone, HCl, HF, SF₆ and N₂O₄.
- **Oxidizers as a distinct searchable category** with safety classifications.
- **Real continuum integration**: scientific gases are added to Combustor's own
  `chemicals.csv` content file and become real species in the game's gas solver.
  Injectors can feed them and they flow, mix and conduct heat through the normal
  `GasGrid` solver.
- **28 real-gas reactions** appended to the sandbox `reactions.csv`: combustion,
  fast oxidation, decomposition and catalytic steps. The native reaction engine
  runs them and the native Reactions view lists them.

The mod also adds a **real-gas chemistry layer** to the sandbox. The 30
scientific species are not a static table: 28 balanced reactions use them as
reactants and products. Hydrogen burns in oxygen, methane produces CO₂ and water,
ammonia is synthesised over Thorite, CO shifts with steam, NO oxidises to NO₂,
and so on. The game's own reaction engine runs the steps; the mod only supplies
the data and the native content reload.

The reactions are **sandbox-only**, exactly like Combustor's own
`reactions.csv`. Missions, tutorials and challenges keep the game's built-in
chemistry and are not affected.

## Real chemistry

- **28 balanced steps** with real stoichiometry. Every equation is atom-balanced
  and checked at startup before the block is written.
- **Combustion**: H₂, CH₄, C₂H₆, C₃H₈, C₄H₁₀, C₂H₄, C₂H₂, CO, NH₃ and H₂S.
- **Fast oxidations**: NO → NO₂, H₂ + F₂, F₂ + H₂O, H₂ + Cl₂, NH₃ + Cl₂.
- **Decomposition and equilibrium**: N₂O decomposition and NO₂/N₂O₄
  dimerisation.
- **Catalytic chemistry over Thorite**: steam methane reforming, water gas
  shift, ammonia synthesis, CO₂ methanation, ethylene/acetylene hydrogenation,
  SCR of NO with NH₃, CO + NO, and reverse water gas shift.
- **Real autoignition temperatures** from NIST/NFPA/DIPPR data, not arbitrary
  thresholds.
- **Pressure and temperature windows**: high-pressure steps such as ammonia
  synthesis need compression; cold-only steps such as NO₂ dimerisation stop when
  heated.

Open the game's **Reactions** view to see every step with its equation,
temperature, pressure, catalyst and heat release. The Information panel also
shows a **REAL-GAS REACTIVITY** section for the species in the selected cell.

See `REACTIONS.md` for the full table and sources.

## Using it

1. Place or select an injector.
2. The native injector panel now has a **+ GAS** button at the bottom.
3. Pick a substance, search by name or formula, then press **+ ADD TO INJECTOR**.
4. Right-click an injector, valve, filter, gate, turbine, piston or igniter and
   choose **Information** to inspect the live state and the scientific record.

## Optional screenshot capture

The mod can save real in-game PNGs for documentation or bug reports:

- **F10** captures the current screen.
- **F11** opens the right-click menu, the Information panel and the + GAS
  library in turn and captures each one.

Files are written to:

```
<game>\UserData\rgs_shots\real_menu_*.png
<game>\UserData\rgs_shots\real_info_*.png
<game>\UserData\rgs_shots\real_library_*.png
```

No screenshots are bundled with the mod or the repository.

## Scientific data

Values come from:

- **NIST Chemistry WebBook, SRD 69** — gas-phase Shomate heat capacities and
  phase-change/critical data.
- **NIST Thermophysical Properties of Fluid Systems** — density, Cp, Cv,
  viscosity and thermal conductivity at 298.15 K and 101.325 kPa, plus a second
  point at 400 K used to fit the temperature dependence.
- Standard reference values for dry air (model mixture) and a small number of
  critical constants where NIST has no fluid EOS page. These cases are marked in
  the in-game notes.
- **Reaction data**: NIST Chemistry WebBook thermochemistry; NFPA 2/51/54/55/58
  autoignition temperatures; DIPPR/AIChE cross-checks; representative industrial
  windows for steam reforming, water gas shift, Haber-Bosch, Sabatier and SCR.
  See `REACTIONS.md` for the full table and the scaling caveats.

The database is bundled in the DLL. No internet connection is needed at runtime.

Missing data is shown as `-`; it is never replaced by an invented number.

## Install

See `INSTALL.txt`.

Short version: copy `RealGasSystem.dll` and the `RealGasSystem` folder into the
game's `Mods` folder.

## Compatibility

- Combustor (Steam app 5047230), build 26701522
- Unity 6000.3.2f1
- MelonLoader 0.7.3+ (tested with 0.7.4-ci)

## Limitations

- Combustor has no separate tank or pipe parts. The grid itself is the
  continuum volume and pipe; the mod integrates with the existing injectors,
  valves, filters, one-way gates, turbines, pistons and igniters.
- The game's pressure is a simulation quantity. The Information panel also shows
  an absolute-pressure estimate that assumes the sandbox ambient is 1 atm.
- Some substances have no NIST fluid-property page (NO, NO₂, C₂H₂, Cl₂, O₃, HCl,
  HF, N₂O₄). Their thermodynamic data is present, but viscosity and thermal
  conductivity are shown as unavailable.
- The reaction set is deliberately finite: it covers the 30 bundled species and
  the main combustion, oxidation and catalytic pathways. It is not a general
  reaction-network generator.
- `energyRelease` is expressed in Combustor's solver units, not as a literal
  kJ/mol value. The stoichiometry and ignition temperatures are real; the heat
  release is scaled so the game remains playable.
- Ozone has no decomposition step in the current set because the game's reaction
  format requires two reactants. It is a strong oxidiser in the database but does
  not drive a separate combustion step yet.

## License

MIT. See `LICENSE`.
