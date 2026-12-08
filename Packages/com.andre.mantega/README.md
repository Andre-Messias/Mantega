# Mantega

Modular collection of reusable utilities and tools for **Unity 6** (`6000.0+`).

## Installation (Unity Package Manager)

1. Open **Window → Package Manager** in Unity.
2. Click **+** → **Install package from git URL...**
3. Enter:

```text
https://github.com/Andre-Messias/Mantega.git?path=/Packages/com.andre.mantega
```

## Modules

- **`Mantega.Core`**: Managed component lifecycle (`LifecycleBehaviour`), reactive primitives (`Syncable<T>`, `Promise` / `Promise<T>`), Inspector attributes (`[CallOnChange]`), diagnostics (`Log`, `Validations`), `ControlledInt`, and reflection helpers.
- **`Mantega.Geometry`**: 2D `LineSegment` geometry and `LineRenderer` conversion extensions.
- **`Mantega.Drawer`**: Interactive `LineRenderer` drawing (`DrawingController`, `DrawingInputHandler`) and pixel-level `Texture2D` rasterization (`TextureDrawer`, `StyledLine`).
- **`Mantega.AI`**:
  - `$P` Point-Cloud Recognizer (`PDollar`).
  - `SiameseRuneMatcher`: ONNX similarity inference powered by Unity Inference Engine (`com.unity.ai.inference`). Provide your own compatible `1×1×105×105` ONNX `ModelAsset` (inputs `input_a`, `input_b`; output `similarity_score`) in the Inspector.
- **`Mantega.RuneSystem`**: Rune data assets (`Rune`, `RuneType`, `RuneSet`, `RuneRegistry`), normalization (`RuneProcessor`), baking (`RuneGenerator`), and matching (`RuneMatcher`).
- **`Mantega.Stats`**: Extensible polymorphic stat system (`Stat`, `StatObject`, `StatType`, `ControlledInt`, `Primitive`).

## Samples

Optional example scenes are available under the **Samples** tab in the Package Manager after installing Mantega:

- **Core Examples** — `LifecycleBehaviour`, `Syncable<T>`, and `Promise`.
- **Drawer Examples** — `DrawingController` and `TextureDrawer`.
- **AI Examples** — `PDollar` and `SiameseRuneMatcher` (requires assigning an external ONNX `ModelAsset`).
- **RuneSystem Examples** — `RuneGenerator`, `RuneMatcher`, and sample Rune assets.
- **Stats Examples** — `Stat`, `StatObject`, `ControlledInt`, and `Primitive`.

## License

MIT License — see [LICENSE.md](./LICENSE.md).
