# REAL GAS SYSTEM — real-gas reactions

The mod adds **28 balanced reactions** to Combustor's sandbox chemistry. They
are ordinary entries in the game's own `reactions.csv` (format 9), so the native
reaction engine runs them and the native **Reactions** view lists them with their
equations and conditions.

The reactions are **sandbox-only**. Missions, tutorials and challenges use
`SimContent.Rules.BuiltIn` and are not affected.

## How the steps are installed

On first launch the mod appends a marked block to:

```
%USERPROFILE%\AppData\LocalLow\DefaultCompany\EngineSimulator\Content\reactions.csv
```

- The existing rows are never moved or rewritten.
- A one-time backup is written as `reactions.csv.rgs-backup`.
- The block is only written after every reactant, product and catalyst has been
  resolved to a loaded species.
- The game's content tables are reloaded with `SimContent.Reload()` and the live
  grid receives the new array.
- If the parser reports a problem, the mod logs it instead of silently claiming
  success.

To remove the chemistry, delete the block that starts with
`# --- REAL GAS SYSTEM REACTIONS` and restore `reactions.csv.rgs-backup`, or set
`enabled` to `false` on the steps you do not want. A sandbox restart is needed
after editing the file by hand.

## The set

Coefficients are stoichiometric. `T ign` is the autoignition floor; `T max` is a
ceiling (`0` = none). `P min` is a compression gate (`0` = none). `Energy` is the
game-scaled heat release; negative values absorb heat. Every equation is
atom-balanced and checked at startup before the block is written.

### Combustion and oxidation

| # | Step | Equation | T ign (K) | T max (K) | P min | Catalyst | Energy | Notes |
|---|---|---|---|---|---|---|---|---|
| 1 | Hydrogen Burn | 2 H₂ + O₂ → 2 H₂O | 858 | - | - | - | 9000 | H₂ autoignition |
| 2 | Methane Burn | CH₄ + 2 O₂ → CO₂ + 2 H₂O | 810 | - | - | - | 11000 | natural gas |
| 3 | Ethane Burn | 2 C₂H₆ + 7 O₂ → 4 CO₂ + 6 H₂O | 745 | - | - | - | 12000 | |
| 4 | Propane Burn | C₃H₈ + 5 O₂ → 3 CO₂ + 4 H₂O | 723 | - | - | - | 12500 | LPG |
| 5 | Butane Burn | 2 C₄H₁₀ + 13 O₂ → 8 CO₂ + 10 H₂O | 678 | - | - | - | 13500 | lowest alkane ignition |
| 6 | Ethylene Burn | C₂H₄ + 3 O₂ → 2 CO₂ + 2 H₂O | 763 | - | - | - | 11500 | |
| 7 | Acetylene Burn | 2 C₂H₂ + 5 O₂ → 4 CO₂ + 2 H₂O | 578 | - | - | - | 14000 | oxy-acetylene |
| 8 | Carbon Monoxide Burn | 2 CO + O₂ → 2 CO₂ | 882 | - | - | - | 5500 | |
| 9 | Ammonia Burn | 4 NH₃ + 3 O₂ → 2 N₂ + 6 H₂O | 924 | - | - | - | 6000 | hard to ignite |
| 10 | Hydrogen Sulfide Burn | 2 H₂S + 3 O₂ → 2 SO₂ + 2 H₂O | 763 | - | - | - | 7500 | SO₂ product |
| 11 | Nitric Oxide Oxidation | 2 NO + O₂ → 2 NO₂ | 0 | 600 | - | - | 3000 | spontaneous; cold-limited |
| 12 | Hydrogen Fluoride Burn | H₂ + F₂ → 2 HF | 0 | - | - | - | 12000 | hypergolic |
| 13 | Fluorine Water Burn | 2 F₂ + 2 H₂O → 4 HF + O₂ | 0 | - | - | - | 6000 | |
| 14 | Hydrogen Chloride Burn | H₂ + Cl₂ → 2 HCl | 600 | - | - | - | 7000 | thermal/light initiation |
| 15 | Ammonia Chlorination | 2 NH₃ + 3 Cl₂ → N₂ + 6 HCl | 0 | - | - | - | 5000 | chloramines possible |
| 16 | Nitrous Oxide Decomposition | 2 N₂O → 2 N₂ + O₂ | 850 | - | - | - | 3500 | |
| 17 | Nitrogen Dioxide Dimerisation | 2 NO₂ → N₂O₄ | 0 | 315 | - | - | 2500 | cold-only equilibrium |

### Catalytic and industrial steps

| # | Step | Equation | T ign (K) | T max (K) | P min | Catalyst | Energy | Notes |
|---|---|---|---|---|---|---|---|---|
| 18 | Steam Methane Reforming | CH₄ + H₂O → CO + 3 H₂ | 900 | 1300 | 500 | Thorite 0.10 | -10000 | endothermic H₂ route |
| 19 | Water Gas Shift | CO + H₂O → CO₂ + H₂ | 450 | 800 | - | Thorite 0.05 | 4000 | second H₂ step |
| 20 | Ammonia Synthesis | N₂ + 3 H₂ → 2 NH₃ | 650 | 800 | 1000 | Thorite 0.10 | 6000 | Haber-Bosch |
| 21 | Carbon Dioxide Methanation | CO₂ + 4 H₂ → CH₄ + 2 H₂O | 600 | 800 | 500 | Thorite 0.10 | 8000 | Sabatier |
| 22 | Ethylene Hydrogenation | C₂H₄ + H₂ → C₂H₆ | 400 | 600 | - | Thorite 0.10 | 4000 | mild |
| 23 | Acetylene Hydrogenation | C₂H₂ + 2 H₂ → C₂H₆ | 400 | 600 | - | Thorite 0.10 | 6000 | selective route |
| 24 | Nitric Oxide Reduction | 4 NH₃ + 6 NO → 5 N₂ + 6 H₂O | 550 | 900 | - | Thorite 0.05 | 7000 | SCR |
| 25 | Carbon Monoxide Reduction | 2 CO + 2 NO → 2 CO₂ + N₂ | 500 | 900 | - | Thorite 0.05 | 6000 | three-way catalyst |
| 26 | Hydrogen Nitrous Oxide | H₂ + N₂O → N₂ + H₂O | 700 | - | - | - | 7000 | N₂O as oxidiser |
| 27 | Carbon Monoxide Nitrous Oxide | CO + N₂O → CO₂ + N₂ | 600 | - | - | - | 6000 | |
| 28 | Reverse Water Gas Shift | CO₂ + H₂ → CO + H₂O | 900 | - | - | Thorite 0.05 | -4000 | endothermic |

## Reading the table in-game

1. Start a sandbox with at least one injector.
2. Open the game's **Reactions** view.
3. Search for `RGS` or for a species name.
4. Each card shows the equation, the temperature/pressure window, the catalyst
   and the heat release.

The mod's **Information** panel also shows a **REAL-GAS REACTIVITY** section for
the species present in the selected cell. A step is highlighted when the cell is
inside its temperature and pressure window and both reactants are present.

## What is real and what is scaled

| Item | Status |
|---|---|
| Balanced stoichiometry | Real |
| Autoignition temperature | Real (NIST/NFPA/DIPPR) |
| Reaction products | Real major products |
| Catalytic windows | Representative industrial ranges |
| Pressure gates | Game design, based on real processes |
| `energyRelease` | Game-scaled, not literal kJ/mol |
| Kinetics (induction/rate) | Representative, not a fitted mechanism |

The set is intentionally finite. It covers the main pathways of the 30 bundled
species; it is not a general reaction-network generator.

## Sources

- **NIST Chemistry WebBook, SRD 69** — formation enthalpies, heat capacities and
  equilibrium data.
- **NFPA 2** — hydrogen autoignition.
- **NFPA 51** — oxy-acetylene.
- **NFPA 54** — methane.
- **NFPA 55** — ammonia.
- **NFPA 58** — propane/butane.
- **DIPPR / AIChE** — autoignition and kinetic compilation values.
- Industrial process windows for steam methane reforming, water gas shift,
  Haber-Bosch, Sabatier methanation and SCR.

## Notes and limitations

- Ozone has no decomposition step because the game's reaction format requires
  two reactants. It remains a strong oxidiser in the database but does not drive
  a separate combustion step yet.
- The reaction file is sandbox-only. Missions and tutorials are scored with the
  built-in chemistry.
- The game's reaction format supports two reactants and two products; a reaction
  with three products is split or omitted rather than approximated silently.
- The energy values are tuned for the game's heat capacity. They are not a
  calorimeter.
