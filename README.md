# REAL GAS SYSTEM — Combustor mod

REAL GAS SYSTEM adds a scientific gas and substance layer to **Combustor**. It is
designed as a native feature: the information panel and the substance library use
Combustor's own IMGUI skin, fonts, colours, buttons and layout rules.

There is no external window, browser or separate application.

## What it adds

- **Right-click context menu** on gas components and gas cells.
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

The mod is **non-reactive**. It does not add ignition, combustion, detonation or
fuel-oxidizer recipes. It does not replace Combustor's reactions or its solver.

## Using it

1. Place or select an injector.
2. The native injector panel now has a **+ GAS** button at the bottom.
3. Pick a substance, search by name or formula, then press **+ ADD TO INJECTOR**.
4. Right-click an injector, valve, filter, gate, turbine, piston, igniter or a
   gas cell and choose **Information** to inspect the live state and the
   scientific record.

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
- The mod is non-reactive by design.

## License

MIT. See `LICENSE`.
