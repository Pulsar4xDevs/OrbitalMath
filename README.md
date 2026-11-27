# Pulsar4X OrbitalMath

Orbital mechanics library used by [Pulsar4X](https://github.com/Pulsar4xDevs/Pulsar4x),
a 4X space strategy game. It has no game dependencies and targets .NET 8.

What's in it:

- `OrbitalMath`: Kepler elements from state vectors and back, anomalies,
  orbital speed and period, intercepts, hyperbolic orbits and SOI capture.
- `LambertSolver`, `HohmannWindow`, `TransferWindows`: impulsive transfers
  and launch windows.
- `Edelbaum`, `LowThrustSpiral`: low-thrust (ion, plasma) delta-v and spiral
  estimates.
- `EllipseMath`, `GeneralMath`, `Angle`, `Distance`, `UniversalConstants`.
- `Vector2`, `Vector3`, `Matrix2d`, `Matrix3d` (allocation-free readonly
  structs), `KeplerElements`.

The namespace is `Pulsar4X.Orbital` (plus `Pulsar4X.Orbital.Helpers` and
`Pulsar4X.Helpers`).

## Building and testing

```sh
dotnet test Pulsar4X.Orbital.Tests/Pulsar4X.Orbital.Tests.csproj
```

`OrbitalMath.slnx` lists both projects for IDEs; the `.slnx` format needs
.NET SDK 9.0.200 or later on the command line. The projects themselves target
.NET 8 and build with SDK 8.

The tests are pure maths tests (NUnit). Tests that need the Pulsar4X game,
entities or datablobs live in the main Pulsar4X repository.

## Using it in Pulsar4X

Pulsar4X includes this repository as a git submodule at
`Pulsar4X/external/OrbitalMath` and references `Pulsar4X.Orbital.csproj`
directly. After cloning Pulsar4X run:

```sh
git submodule update --init --recursive
```

Changes to the library are made here first; Pulsar4X then moves its
submodule pointer to the new commit.

## History

This library was extracted from the main Pulsar4X repository in 2020
(`Pulsar4X/Pulsar4X.OrbitalMath`) and copied here in April 2026. In November
2026 it was brought up to date with Pulsar4X DevBranch 49199d479 by merging
the folder's full history (`git subtree split`), and the in-game copy was
replaced by this repository as a submodule.

## Licence

LGPL-3.0-or-later. See [LICENSE](LICENSE), [COPYING.LESSER](COPYING.LESSER)
and [COPYING](COPYING). Code from before the relicensing was released under
the MIT License and is also available under it; see
[LICENSES/MIT.txt](LICENSES/MIT.txt).

The LGPL-3.0 linking exception also applies
(`LGPL-3.0-or-later WITH LGPL-3.0-linking-exception`): you may ship this
library statically linked or bundled into an application without the LGPL
relinking requirements, as long as you keep to the rest of the LGPL for the
library itself.

For .NET, the copyright holders read static linking as including
single-file publish, NativeAOT, and IL merging or trimming.

## Contributing

Issues and pull requests are welcome. By contributing you agree that your
contribution is licensed under LGPL-3.0-or-later with the linking exception
above.
