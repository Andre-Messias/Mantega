# Mantega

Modular library of reusable utilities and tools for **Unity 6** (`6000.0+`).

## Installing via Unity Package Manager (Git URL)

In Unity, open **Window → Package Manager → + → Install package from git URL...** and use:

```text
https://github.com/Andre-Messias/Mantega.git?path=/Packages/com.andre.mantega
```

Optional example scenes can be imported directly from the **Samples** tab in the Package Manager.

## Modules

- **`Core`** (`Mantega.Core`): `LifecycleBehaviour`, `Syncable<T>`, `Promise`, `[CallOnChange]`, `Log`, `Validations`, `ControlledInt`, and `ReflectionUtils`.
- **`Geometry`** (`Mantega.Geometry`): `LineSegment` and `LineRenderer` extensions.
- **`Drawer`** (`Mantega.Drawer`): `DrawingController`, `DrawingInputHandler`, `TextureDrawer`, and `StyledLine`.
- **`AI`** (`Mantega.AI`): `$P` Point-Cloud Recognizer (`PDollar`) and ONNX-based `SiameseRuneMatcher` (Unity Inference Engine).
- **`RuneSystem`** (`Mantega.RuneSystem`): `Rune`, `RuneType`, `RuneSet`, `RuneRegistry`, `RuneProcessor`, `RuneGenerator`, and `RuneMatcher`.
- **`Stats`** (`Mantega.Stats`): Extensible polymorphic attributes (`Stat`, `StatObject`, `StatType`).

See [Packages/com.andre.mantega/README.md](Packages/com.andre.mantega/README.md) for package details.

## License

MIT — see [LICENSE](LICENSE).
