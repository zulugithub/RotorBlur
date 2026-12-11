# RotorBlur / Unity 6000.5.6 / URP

![](https://github.com/zulugithub/RotorBlur/blob/main/RotorBlur.png?raw=true "Title")
![](https://github.com/zulugithub/RotorBlur/blob/main/sketch.png?raw=true "Title")

## Render Texture Principle

Rotor blur similar to DCS' helicopter rotor blur.

A second camera renders the complex 3D rotor geometry into a “render texture” that is projected onto a simple shell body ("cylinder" / bound mesh) and blurred by a custom shader.

The blur is created with the following steps:
1. A shared capture camera (configured from `Main Camera`) focuses on the rotor and renders only geometry on the capture layer (`RotorCapture`) into a `RenderTexture` (configurable resolution and format, e.g., `512x512` for blades and `256x256` for hub, `ARGBHalf` by default).
2. The main camera renders the bound shell body. The vertex shader passes the rotor's local mesh position to the fragment shader (`TEXCOORD0`).
3. The fragment shader rotates point `P1` by a given amount to `P2`.
4. The fragment shader calculates `P2`'s render-texture sampling position and samples the render texture at that position.
5. The sampled color is weighted by `sigma` (Gaussian distribution) and blended into the main camera's fragment output.

### Depth Reprojection
- The capture camera's near and far clipping planes are dynamically fitted to the rotor/bound bounds (`controlClipping` / `clippingDivisor`) so depth precision is concentrated around the rotor assembly.
- A depth `RenderTexture` (`RenderTextureFormat.Depth`, bound to `_DepthTex`, or bypassed when `bypassDepthTexture` is enabled) is rendered alongside the color texture and projected with the sampling matrices.

## Additional Instancing Principle

In addition to the projected “render texture” bound pass, instancing of the source rotor geometry (`Graphics.RenderMeshInstanced`) is used to populate multi-blade and multi-sample rotational sweeps into the capture render texture.

## Setup & Scene Hierarchy

> **⚠️ IMPORTANT — Player Build Transparency Fix (Shader Stripping):**
> In standalone / XR player builds, Unity strips the transparent `Universal Render Pipeline/Lit` shader variants at build time unless a **Transparent** `Universal Render Pipeline/Lit` material (with GPU Instancing enabled) is referenced in the build. Without it, the runtime-converted rotor and hub materials render **opaque** in compiled builds even though they look correct in the Unity Editor.
>
> **How to fix:**
> - Keep the included **`Mat_RotorSource`** material (`Universal Render Pipeline/Lit`, **Surface Type = Transparent**, **Blend = Alpha**, **Enable GPU Instancing = On**, `_SURFACE_TYPE_TRANSPARENT` enabled) referenced in your build (e.g., assigned to a serialized material slot or scene/prefab reference), **or** assign a Transparent `URP/Lit` material to a renderer in the built scene.
> - Do not leave `Mat_RotorSource` unreferenced in `Assets/`, or Unity's build pipeline will exclude it and strip the required transparent instanced shader variants.

1. **Layer:** Create the `RotorCapture` layer in **Project Settings > Tags and Layers** (or set `captureLayerName` on `RotorBlurController`).
2. **Hierarchy:** Under `Helicopters_Available/<HelicopterName>/Mainrotor_Blur` (or `3D_Mainrotor/Mainrotor_Blur`), provide:
   - `Mainrotor_Blade` and `Mainrotor_Blade_Bound`
   - `Mainrotor_Hub` and `Mainrotor_Hub_Bound`
3. **Mesh Read/Write:** Enable **Read/Write** on the blade bound mesh if runtime bound deformation (`cone_angle_deg`, `blade_angle_deg`, `flap_A_deg`, `flap_B_deg`) is used.
4. **Keep-Alive Transparent Lit Material:** Ensure `Mat_RotorSource` (configured as `Universal Render Pipeline/Lit` with **Surface Type = Transparent** and **GPU Instancing** enabled) is referenced in the build so transparent variants are not stripped.
5. **Capture renderer (rotor shadows):** The capture camera culls scene layers (`shadowCasterLayers`) so their shadow casters and the main light reach the shadow map, but a dedicated URP renderer keeps them out of the capture texture:
   - Create a second **URP Universal Renderer** asset (Forward, **Transparent Receive Shadows** on) and add it to the **Renderer List** of the active URP asset.
   - On that renderer set **Opaque Layer Mask**, **Transparent Layer Mask** and **Prepass Layer Mask** to `RotorCapture` only.
   - Set `captureRendererIndex` on `RotorBlurController` to its index in the Renderer List (default `1`). If it is missing, a warning is logged and the rotor is captured without scene shadows.
   - `shadowCasterLayers` must include the layer of the main directional light. Narrow it to the layers that really shadow the rotor to reduce culling and shadow-map cost.

## Blade & Hub Blur, RPM Fade, and Material Overrides

- **Separate Blade & Hub Sub-Systems:** `RotorBlurController` manages **Blade** and **Hub** independently with their own `RenderTexture` sizes (`bladeTextureSize`, `hubTextureSize`), element counts, sample counts, spread angles, `sigma`, transparency values, and bound sorting orders, applying blade pitch and cone angles only to the blade instances.
- **RPM Fade Curve:** `EvaluateRpmFadedParameters` blends from initial low-RPM values to target values across `rpmFadeStart` → `rpmFadeEnd` using `Helper.Step`, while `BladeTransparency` and `HubTransparency` use a fast-rising quarter-sine curve over `[rpmFadeStart, rpmFadeEnd * transparencyEndFactor]` (`transparencyEndFactor` defaults to `0.25`).
- **Material Overrides:** Source materials are converted at runtime to `Universal Render Pipeline/Lit` (transparent blending with instancing enabled) with independent **Blade** and **Hub** overrides for base color (`#959595`), metallic (`0.98`), smoothness (`0.75`), and transparency, and with specular highlights and environment reflections disabled by default.

## XR Support

Tested with Pimax 8K X / PimaxClient 2.0.5.

## Direct Links

Shader:
https://github.com/zulugithub/RotorBlur/blob/main/RotorBlur/Assets/Bound_Hub_RotationBlurShader.shader

C# script:
https://github.com/zulugithub/RotorBlur/blob/main/RotorBlur/Assets/Scripting/RotorBlurController.cs

## Credits

https://forum.unity.com/threads/what-kind-of-shader-creates-this-blured-helicopter-rotor.1598373/

## License

This software is licensed under the GPLv3 license. A copy of the license can
be found in `LICENSE.txt`

![](https://github.com/zulugithub/RotorBlur/blob/main/RotorBlur2.png?raw=true "Example")