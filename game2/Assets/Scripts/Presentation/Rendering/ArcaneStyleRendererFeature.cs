using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Global comic-book styling pass. Reads the opaque colour buffer plus the depth
/// and normals prepass, then draws ink linework from edge detection, halftone dot
/// and cross hatch print screens in the shadows, and an Arcane-style split-tone
/// grade. Injected before transparents so gameplay overlays stay crisp on top.
/// Presentation only; it never reads or writes simulation state.
/// </summary>
[DisallowMultipleRendererFeature("Arcane Style")]
public sealed class ArcaneStyleRendererFeature : ScriptableRendererFeature
{
    private const string ShaderName = "Breach/ArcanePost";

    [System.Serializable]
    public sealed class InkSettings
    {
        [Tooltip("Ink colour used for the linework. Deep indigo reads better than pure black.")]
        public Color color = new Color(0.055f, 0.05f, 0.09f, 1f);

        [Range(0f, 1f)]
        [Tooltip("Overall opacity of every detected edge.")]
        public float opacity = 0.9f;

        [Range(0f, 1f)]
        [Tooltip("How much the ink picks up the colour underneath it instead of staying neutral.")]
        public float tintByScene = 0.15f;

        [Range(0.5f, 6f)]
        [Tooltip("Outline width in pixels.")]
        public float thickness = 1.6f;

        [Range(0f, 1f)]
        [Tooltip("Snaps edge masks toward solid ink. Low values smear partial ink across textured surfaces and read as blur.")]
        public float hardness = 0.85f;

        [Header("Depth edges (silhouettes and tile steps)")]
        [Range(0.2f, 12f)] public float depthThreshold = 1.8f;
        [Range(0.05f, 8f)] public float depthSoftness = 0.4f;
        [Range(0f, 1f)] public float depthStrength = 1f;

        [Header("Normal edges (creases, tile tops against sides)")]
        [Range(0.05f, 2f)] public float normalThreshold = 0.5f;
        [Range(0.01f, 1f)] public float normalSoftness = 0.12f;
        [Range(0f, 1f)] public float normalStrength = 0.9f;

        [Header("Luminance edges (interior detail on characters)")]
        [Tooltip("High enough that ordinary texture variation does not produce ink. Only real tonal boundaries become lines.")]
        [Range(0.02f, 1f)] public float colorThreshold = 0.38f;
        [Range(0.01f, 0.5f)] public float colorSoftness = 0.06f;
        [Range(0f, 1f)] public float colorStrength = 0.7f;
    }

    [System.Serializable]
    public sealed class HalftoneSettings
    {
        [Tooltip("Colour the dots multiply the image toward.")]
        public Color ink = new Color(0.52f, 0.5f, 0.68f, 1f);

        [Range(2f, 24f)]
        [Tooltip("Dot grid spacing in pixels.")]
        public float scale = 7f;

        [Range(0f, 180f)] public float angle = 27f;

        [Range(0f, 1f)]
        [Tooltip("Kept low so shaded areas still read clearly.")]
        public float strength = 0.2f;

        [Range(0f, 1f)]
        [Tooltip("Luminance at which the dots reach full size.")]
        public float low = 0.12f;

        [Range(0f, 1f)]
        [Tooltip("Luminance above which no dots are printed.")]
        public float high = 0.46f;

        [Range(0f, 1f)]
        [Tooltip("Luminance below which the plate reads as solid ink and dots stop. Without this, every dark surface is covered in dots.")]
        public float cutoff = 0.16f;
    }

    [System.Serializable]
    public sealed class HatchSettings
    {
        public Color ink = new Color(0.44f, 0.42f, 0.6f, 1f);

        [Range(2f, 40f)] public float spacing = 8f;
        [Range(0f, 180f)] public float angle = 118f;
        [Range(0.05f, 0.9f)] public float width = 0.24f;
        [Range(0f, 1f)] public float strength = 0.16f;

        [Range(0f, 1f)] public float low = 0.04f;
        [Range(0f, 1f)] public float high = 0.2f;

        [Range(0f, 1f)]
        [Tooltip("Luminance below which hatching stops. Mirrors the halftone cutoff.")]
        public float cutoff = 0.07f;

        [Range(0f, 1f)]
        [Tooltip("Weight of the second hatch family. Above zero the two grids overlap into a plaid that reads as noise.")]
        public float cross;
    }

    [System.Serializable]
    public sealed class GradeSettings
    {
        [ColorUsage(false, true)]
        [Tooltip("Multiplier applied to the shadows. Cool blues push the Zaun palette.")]
        public Color shadowColor = new Color(0.86f, 0.91f, 1.1f, 1f);

        [ColorUsage(false, true)]
        [Tooltip("Multiplier applied to the highlights. Warm golds push the Piltover palette.")]
        public Color highlightColor = new Color(1.06f, 1.01f, 0.93f, 1f);

        [Range(0f, 1f)] public float splitToneStrength = 0.4f;
        [Range(0.5f, 2.5f)] public float contrast = 1.1f;
        [Range(0f, 2f)] public float saturation = 1.14f;
        [Range(-0.2f, 0.2f)] public float lift = 0.015f;

        [Range(0f, 0.2f)]
        [Tooltip("Per-pixel static noise. Off by default: it is the single strongest cue that makes the image read as film stock rather than print.")]
        public float grain;

        [Range(0f, 1f)] public float vignetteStrength = 0.35f;
        [Range(0f, 1f)] public float vignetteStart = 0.55f;
    }

    [Tooltip("Where the pass runs. Before transparents keeps overlays and VFX unstyled and legible.")]
    [SerializeField] private RenderPassEvent injectionPoint = RenderPassEvent.BeforeRenderingTransparents;
    [SerializeField] private InkSettings ink = new InkSettings();
    [SerializeField] private HalftoneSettings halftone = new HalftoneSettings();
    [SerializeField] private HatchSettings hatch = new HatchSettings();
    [SerializeField] private GradeSettings grade = new GradeSettings();

    private ArcaneStylePass pass;
    private Material material;
    private bool loggedMissingShader;

    public override void Create()
    {
        pass = new ArcaneStylePass();
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        CameraType cameraType = renderingData.cameraData.cameraType;
        if (cameraType == CameraType.Preview || cameraType == CameraType.Reflection)
        {
            return;
        }

        if (!EnsureMaterial())
        {
            return;
        }

        ApplySettings();

        pass.renderPassEvent = injectionPoint;
        pass.ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal);
        pass.requiresIntermediateTexture = true;
        pass.Setup(material);
        renderer.EnqueuePass(pass);
    }

    protected override void Dispose(bool disposing)
    {
        CoreUtils.Destroy(material);
        material = null;
    }

    private bool EnsureMaterial()
    {
        if (material != null)
        {
            return true;
        }

        Shader shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            if (!loggedMissingShader)
            {
                loggedMissingShader = true;
                Debug.LogError($"Missing shader {ShaderName}. The Arcane style pass is disabled until it compiles.");
            }

            return false;
        }

        material = CoreUtils.CreateEngineMaterial(shader);
        return true;
    }

    private void ApplySettings()
    {
        material.SetColor(ShaderIds.InkColor, ink.color);
        material.SetFloat(ShaderIds.InkOpacity, ink.opacity);
        material.SetFloat(ShaderIds.InkTintByScene, ink.tintByScene);
        material.SetFloat(ShaderIds.OutlineThickness, ink.thickness);
        material.SetFloat(ShaderIds.DepthEdgeThreshold, ink.depthThreshold);
        material.SetFloat(ShaderIds.DepthEdgeSoftness, ink.depthSoftness);
        material.SetFloat(ShaderIds.DepthEdgeStrength, ink.depthStrength);
        material.SetFloat(ShaderIds.NormalEdgeThreshold, ink.normalThreshold);
        material.SetFloat(ShaderIds.NormalEdgeSoftness, ink.normalSoftness);
        material.SetFloat(ShaderIds.NormalEdgeStrength, ink.normalStrength);
        material.SetFloat(ShaderIds.ColorEdgeThreshold, ink.colorThreshold);
        material.SetFloat(ShaderIds.ColorEdgeSoftness, ink.colorSoftness);
        material.SetFloat(ShaderIds.ColorEdgeStrength, ink.colorStrength);
        material.SetFloat(ShaderIds.InkHardness, ink.hardness);

        material.SetColor(ShaderIds.HalftoneInk, halftone.ink);
        material.SetFloat(ShaderIds.HalftoneScale, halftone.scale);
        material.SetFloat(ShaderIds.HalftoneAngle, halftone.angle);
        material.SetFloat(ShaderIds.HalftoneStrength, halftone.strength);
        material.SetFloat(ShaderIds.HalftoneLow, halftone.low);
        material.SetFloat(ShaderIds.HalftoneHigh, halftone.high);
        material.SetFloat(ShaderIds.HalftoneCutoff, halftone.cutoff);

        material.SetColor(ShaderIds.HatchInk, hatch.ink);
        material.SetFloat(ShaderIds.HatchSpacing, hatch.spacing);
        material.SetFloat(ShaderIds.HatchAngle, hatch.angle);
        material.SetFloat(ShaderIds.HatchWidth, hatch.width);
        material.SetFloat(ShaderIds.HatchStrength, hatch.strength);
        material.SetFloat(ShaderIds.HatchLow, hatch.low);
        material.SetFloat(ShaderIds.HatchHigh, hatch.high);
        material.SetFloat(ShaderIds.HatchCutoff, hatch.cutoff);
        material.SetFloat(ShaderIds.HatchCross, hatch.cross);

        material.SetColor(ShaderIds.GradeShadowColor, grade.shadowColor);
        material.SetColor(ShaderIds.GradeHighlightColor, grade.highlightColor);
        material.SetFloat(ShaderIds.SplitToneStrength, grade.splitToneStrength);
        material.SetFloat(ShaderIds.Contrast, grade.contrast);
        material.SetFloat(ShaderIds.Saturation, grade.saturation);
        material.SetFloat(ShaderIds.Lift, grade.lift);
        material.SetFloat(ShaderIds.GrainStrength, grade.grain);
        material.SetFloat(ShaderIds.VignetteStrength, grade.vignetteStrength);
        material.SetFloat(ShaderIds.VignetteStart, grade.vignetteStart);
    }

    private static class ShaderIds
    {
        public static readonly int BlitTexture = Shader.PropertyToID("_BlitTexture");
        public static readonly int BlitScaleBias = Shader.PropertyToID("_BlitScaleBias");

        public static readonly int InkColor = Shader.PropertyToID("_InkColor");
        public static readonly int InkOpacity = Shader.PropertyToID("_InkOpacity");
        public static readonly int InkTintByScene = Shader.PropertyToID("_InkTintByScene");
        public static readonly int OutlineThickness = Shader.PropertyToID("_OutlineThickness");
        public static readonly int DepthEdgeThreshold = Shader.PropertyToID("_DepthEdgeThreshold");
        public static readonly int DepthEdgeSoftness = Shader.PropertyToID("_DepthEdgeSoftness");
        public static readonly int DepthEdgeStrength = Shader.PropertyToID("_DepthEdgeStrength");
        public static readonly int NormalEdgeThreshold = Shader.PropertyToID("_NormalEdgeThreshold");
        public static readonly int NormalEdgeSoftness = Shader.PropertyToID("_NormalEdgeSoftness");
        public static readonly int NormalEdgeStrength = Shader.PropertyToID("_NormalEdgeStrength");
        public static readonly int ColorEdgeThreshold = Shader.PropertyToID("_ColorEdgeThreshold");
        public static readonly int ColorEdgeSoftness = Shader.PropertyToID("_ColorEdgeSoftness");
        public static readonly int ColorEdgeStrength = Shader.PropertyToID("_ColorEdgeStrength");
        public static readonly int InkHardness = Shader.PropertyToID("_InkHardness");

        public static readonly int HalftoneInk = Shader.PropertyToID("_HalftoneInk");
        public static readonly int HalftoneScale = Shader.PropertyToID("_HalftoneScale");
        public static readonly int HalftoneAngle = Shader.PropertyToID("_HalftoneAngle");
        public static readonly int HalftoneStrength = Shader.PropertyToID("_HalftoneStrength");
        public static readonly int HalftoneLow = Shader.PropertyToID("_HalftoneLow");
        public static readonly int HalftoneHigh = Shader.PropertyToID("_HalftoneHigh");
        public static readonly int HalftoneCutoff = Shader.PropertyToID("_HalftoneCutoff");

        public static readonly int HatchInk = Shader.PropertyToID("_HatchInk");
        public static readonly int HatchSpacing = Shader.PropertyToID("_HatchSpacing");
        public static readonly int HatchAngle = Shader.PropertyToID("_HatchAngle");
        public static readonly int HatchWidth = Shader.PropertyToID("_HatchWidth");
        public static readonly int HatchStrength = Shader.PropertyToID("_HatchStrength");
        public static readonly int HatchLow = Shader.PropertyToID("_HatchLow");
        public static readonly int HatchHigh = Shader.PropertyToID("_HatchHigh");
        public static readonly int HatchCutoff = Shader.PropertyToID("_HatchCutoff");
        public static readonly int HatchCross = Shader.PropertyToID("_HatchCross");

        public static readonly int GradeShadowColor = Shader.PropertyToID("_GradeShadowColor");
        public static readonly int GradeHighlightColor = Shader.PropertyToID("_GradeHighlightColor");
        public static readonly int SplitToneStrength = Shader.PropertyToID("_SplitToneStrength");
        public static readonly int Contrast = Shader.PropertyToID("_Contrast");
        public static readonly int Saturation = Shader.PropertyToID("_Saturation");
        public static readonly int Lift = Shader.PropertyToID("_Lift");
        public static readonly int GrainStrength = Shader.PropertyToID("_GrainStrength");
        public static readonly int VignetteStrength = Shader.PropertyToID("_VignetteStrength");
        public static readonly int VignetteStart = Shader.PropertyToID("_VignetteStart");
    }

    private sealed class ArcaneStylePass : ScriptableRenderPass
    {
        private static readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();

        private Material passMaterial;

        public ArcaneStylePass()
        {
            profilingSampler = new ProfilingSampler("Arcane Style");
        }

        public void Setup(Material material)
        {
            passMaterial = material;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (passMaterial == null)
            {
                return;
            }

            UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
            if (resourceData.isActiveTargetBackBuffer || !resourceData.cameraColor.IsValid())
            {
                return;
            }

            TextureDesc sourceDesc = renderGraph.GetTextureDesc(resourceData.cameraColor);
            sourceDesc.name = "_ArcaneStyleSource";
            sourceDesc.clearBuffer = false;

            TextureHandle source = renderGraph.CreateTexture(sourceDesc);
            renderGraph.AddBlitPass(
                resourceData.activeColorTexture,
                source,
                Vector2.one,
                Vector2.zero,
                passName: "Arcane Style Copy Color");

            using (var builder =
                   renderGraph.AddRasterRenderPass<PassData>("Arcane Style", out PassData passData, profilingSampler))
            {
                passData.material = passMaterial;
                passData.source = source;

                builder.UseTexture(source, AccessFlags.Read);

                if (resourceData.cameraDepthTexture.IsValid())
                {
                    builder.UseTexture(resourceData.cameraDepthTexture, AccessFlags.Read);
                }

                if (resourceData.cameraNormalsTexture.IsValid())
                {
                    builder.UseTexture(resourceData.cameraNormalsTexture, AccessFlags.Read);
                }

                builder.SetRenderAttachment(resourceData.activeColorTexture, 0, AccessFlags.Write);
                builder.SetRenderFunc(static (PassData data, RasterGraphContext context) =>
                    Execute(context.cmd, data.material, data.source));
            }
        }

        // sourceTexture is typed RTHandle so the TextureHandle -> RTHandle -> Texture
        // conversions happen one step at a time, which is what C# allows.
        private static void Execute(RasterCommandBuffer cmd, Material material, RTHandle sourceTexture)
        {
            Block.Clear();
            Block.SetTexture(ShaderIds.BlitTexture, sourceTexture);
            Block.SetVector(ShaderIds.BlitScaleBias, new Vector4(1f, 1f, 0f, 0f));
            cmd.DrawProcedural(Matrix4x4.identity, material, 0, MeshTopology.Triangles, 3, 1, Block);
        }

        private sealed class PassData
        {
            public Material material;
            public TextureHandle source;
        }
    }
}
