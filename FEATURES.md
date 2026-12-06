# FEATURES — implemented and unsupported

## Implemented

### Native interaction

- Right-click context menu on injectors, valves, filters, one-way gates,
  turbines, pistons, igniters and gas cells.
- **Information** opens the native-styled gas panel.
- **+ GAS** opens the substance library.
- **Remove component** preserves the original right-click removal.
- Native **+ GAS** button in the injector panel.
- Input blocking while a panel is open; Esc and X close panels.
- Pointer blocking reported to the game through `BlocksPointer` and `OverPanel`.

### Information panel

- Substance name, chemical formula, CAS, category.
- Molar mass.
- Molecular properties: Cp, Cv, viscosity, thermal conductivity, dipole moment.
- Reference density and reference conditions.
- Critical temperature, critical pressure, critical density, acentric factor,
  normal boiling point.
- Live temperature, simulation pressure, estimated absolute pressure.
- Calculated density, compressibility Z, speed of sound, Mach, velocity, moles.
- Mole-fraction composition for mixtures.
- Physical state and a clear "liquid not modelled" note where relevant.
- Safety classification: GHS codes and NFPA 704.
- Data source, reference conditions, approximations and missing-data notes.
- Component-specific sections for injectors, valves (both sides), filters,
  gates, turbines, pistons and igniters.

### Substance library

- Search by name, formula, key or CAS.
- Exact formula matches rank first (O₂, H₂O, CO₂, CH₄, N₂O…).
- Categories: All, Oxidizers, Inert, Flammable, Compounds, Vapours, Reactive.
- Detailed scientific record for every substance.
- Add to the selected injector.
- Select for the next injector when no injector is targeted.
- Bilingual English/Spanish UI that follows the game language.

### Scientific database

- 30 substances, including all 13 requested gases.
- Oxidizers as a distinct category: O₂, N₂O, NO₂, O₃, F₂, Cl₂, N₂O₄.
- NIST Shomate Cp data, NIST reference density/transport data, critical data.
- Temperature-dependent Cp, viscosity, thermal conductivity.
- Peng-Robinson density and compressibility.
- Wilke mixture viscosity; Kay pseudo-critical mixture.
- Dry-air model mixture for the game's native Air species.
- Explicit `-` for unavailable data; no invented values.
- Offline: everything is compiled into the DLL.

### Game integration

- Scientific gases appended to the game's official sandbox content file.
- Real species in `GasSimulation.Species` and `GasGrid`.
- Injectors can feed scientific gases.
- The normal continuum solver handles flow, pressure, diffusion, conduction and
  mixing; no duplicate solver.
- The game's built-in reactions, missions and tutorials are untouched; the mod
  appends its own steps only to the sandbox chemistry file.
- Content backups for both `chemicals.csv` and `reactions.csv`, with a
  63-species guard.
- **F10** saves a real screenshot; **F11** captures the menu, Information panel
  and library automatically to `UserData\rgs_shots`.

### Real-gas chemistry

- 28 balanced reactions appended to the sandbox `reactions.csv`.
- Combustion of H₂, CH₄, C₂H₆, C₃H₈, C₄H₁₀, C₂H₄, C₂H₂, CO, NH₃ and H₂S.
- Fast oxidations: NO → NO₂, H₂ + F₂, F₂ + H₂O, H₂ + Cl₂, NH₃ + Cl₂.
- N₂O decomposition and NO₂/N₂O₄ dimerisation.
- Catalytic steps over Thorite: steam methane reforming, water gas shift,
  ammonia synthesis, CO₂ methanation, ethylene/acetylene hydrogenation, SCR of
  NO with NH₃, CO + NO and reverse water gas shift.
- Real autoignition temperatures and balanced stoichiometry.
- Atom-balance guard: an unbalanced equation is rejected before it reaches the
  game file.
- Temperature, pressure and catalyst gates from the game's own reaction format.
- Contextual **REAL-GAS REACTIVITY** section in the Information panel.
- All steps visible in the game's native Reactions view.

### Robustness

- Null/invalid-state guards in readers and UI.
- Data validator at startup.
- Cleanup on scene change and mod unload.
- No per-frame file/network access.
- Cached styles and 6.7 Hz live snapshots.

## Unsupported / intentionally out of scope

- A general reaction-network generator or user-authored chemistry editor.
- Condensation/boiling/multiphase transitions in the grid.
- Separate tank and pipe components (the game has none).
- Full NIST REFPROP-style multiparameter transport equations.
- Composition-dependent critical loci beyond Kay's rule.
- Automatic mission/tutorial authoring.
- Runtime internet updates of the database.
- Adding more than the 63-species mask allows; the mod refuses rather than
  corrupting the species array.
- Reaction kinetics fitted to a specific combustor; the windows are
  representative, not a CFD validation model.
