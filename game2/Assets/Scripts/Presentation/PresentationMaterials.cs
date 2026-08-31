using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class PresentationMaterials
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
    private static readonly int AlbedoLiftId = Shader.PropertyToID("_AlbedoLift");
    private static readonly int AlbedoGammaId = Shader.PropertyToID("_AlbedoGamma");
    private static readonly int ColorStepsId = Shader.PropertyToID("_ColorSteps");
    private static readonly int ShadowTintId = Shader.PropertyToID("_ShadowTint");
    private static readonly int LightTintId = Shader.PropertyToID("_LightTint");
    private static readonly int ShadowStrengthId = Shader.PropertyToID("_ShadowStrength");
    private static readonly int MidStrengthId = Shader.PropertyToID("_MidStrength");
    private static readonly int AmbientColorId = Shader.PropertyToID("_AmbientColor");
    private static readonly int AmbientStrengthId = Shader.PropertyToID("_AmbientStrength");
    private static readonly int BandSoftnessId = Shader.PropertyToID("_BandSoftness");
    private static readonly int BandSplitId = Shader.PropertyToID("_BandSplit");
    private static readonly int TerminatorBreakupId = Shader.PropertyToID("_TerminatorBreakup");
    private static readonly int TerminatorScaleId = Shader.PropertyToID("_TerminatorScale");
    private static readonly int RimColorId = Shader.PropertyToID("_RimColor");
    private static readonly int RimPowerId = Shader.PropertyToID("_RimPower");
    private static readonly int RimStrengthId = Shader.PropertyToID("_RimStrength");
    private static readonly int LightColorInfluenceId = Shader.PropertyToID("_LightColorInfluence");

    private static readonly List<Material> stylisedMaterials = new List<Material>();
    private static ArcaneSurfaceSettings surfaceSettings;

    private static Shader unlitShader;
    private static Shader stylisedShader;
    private static Texture2D whiteTexture;
    private static Texture2D ringTexture;
    private static Texture2D tileTexture;
    private static Texture2D tileSideTexture;
    private static Texture2D unitRingTexture;
    private static Texture2D unitShadowTexture;
    private static Mesh worldQuad;
    private static readonly Mesh[] tileBlocks = new Mesh[TileBlockVariants];
    private static Material sharedFill;
    private static Material sharedBorder;
    private static Material sharedFloor;
    private static Material sharedFloorSide;
    private static Material sharedSelectionOutline;
    private static bool loggedMissingShader;
    private static bool loggedMissingStylisedShader;

    /// <summary>Exposed-side bit for the +X (grid east) face of a tile block.</summary>
    public const int TileSideEast = 1;

    /// <summary>Exposed-side bit for the -X (grid west) face of a tile block.</summary>
    public const int TileSideWest = 2;

    /// <summary>Exposed-side bit for the +Z (grid north) face of a tile block.</summary>
    public const int TileSideNorth = 4;

    /// <summary>Exposed-side bit for the -Z (grid south) face of a tile block.</summary>
    public const int TileSideSouth = 8;

    private const int TileBlockVariants = 16;

    public static int ColorPropertyId => BaseColorId;

    public static int TexturePropertyId => BaseMapId;

    public static Material CreateLit(Color color, bool transparent = false)
    {
        return CreateStylised(color, transparent);
    }

    /// <summary>
    /// Solid world geometry that should pick up the Arcane cel banding, coloured
    /// shadows and rim light. Falls back to the unlit shader if it cannot compile.
    /// </summary>
    public static Material CreateStylised(Color color, bool transparent = false)
    {
        Shader shader = StylisedShader();
        if (shader == null)
        {
            return CreateUnlit(color, transparent);
        }

        Material material = new Material(shader);
        ApplyColor(material, color);
        material.SetTexture(BaseMapId, WhiteTexture());
        material.mainTexture = WhiteTexture();
        if (transparent)
        {
            SetTransparent(material);
        }
        else
        {
            SetOpaque(material);
        }

        RegisterStylised(material);
        return material;
    }

    /// <summary>
    /// Pushes inspector ArcaneSurfaceSettings onto every runtime stylised material.
    /// Safe to call every frame; missing properties are skipped.
    /// </summary>
    public static void ApplySurfaceSettings(ArcaneSurfaceSettings settings)
    {
        surfaceSettings = settings;
        if (settings == null)
        {
            return;
        }

        for (int i = stylisedMaterials.Count - 1; i >= 0; i--)
        {
            Material material = stylisedMaterials[i];
            if (material == null)
            {
                stylisedMaterials.RemoveAt(i);
                continue;
            }

            ApplySurface(material, settings);
        }
    }

    private static void RegisterStylised(Material material)
    {
        if (material == null)
        {
            return;
        }

        stylisedMaterials.Add(material);
        if (surfaceSettings != null)
        {
            ApplySurface(material, surfaceSettings);
        }
    }

    private static void ApplySurface(Material material, ArcaneSurfaceSettings settings)
    {
        if (material == null || settings == null)
        {
            return;
        }

        SetFloat(material, AlbedoLiftId, settings.albedoLift);
        SetFloat(material, AlbedoGammaId, settings.albedoGamma);
        SetFloat(material, ColorStepsId, settings.colorSteps);
        SetColor(material, ShadowTintId, settings.shadowTint);
        SetColor(material, LightTintId, settings.lightTint);
        SetFloat(material, ShadowStrengthId, settings.shadowStrength);
        SetFloat(material, MidStrengthId, settings.midStrength);
        SetColor(material, AmbientColorId, settings.ambientColor);
        SetFloat(material, AmbientStrengthId, settings.ambientStrength);
        SetFloat(material, BandSoftnessId, settings.bandSoftness);
        SetFloat(material, BandSplitId, settings.bandSplit);
        SetFloat(material, TerminatorBreakupId, settings.terminatorBreakup);
        SetFloat(material, TerminatorScaleId, settings.terminatorScale);
        SetColor(material, RimColorId, settings.rimColor);
        SetFloat(material, RimPowerId, settings.rimPower);
        SetFloat(material, RimStrengthId, settings.rimStrength);
        SetFloat(material, LightColorInfluenceId, settings.lightColorInfluence);
    }

    private static void SetFloat(Material material, int id, float value)
    {
        if (material.HasProperty(id))
        {
            material.SetFloat(id, value);
        }
    }

    private static void SetColor(Material material, int id, Color value)
    {
        if (material.HasProperty(id))
        {
            material.SetColor(id, value);
        }
    }

    /// <summary>
    /// Swaps every renderer under <paramref name="root"/> onto Breach/ArcaneSurface,
    /// carrying over the imported base colour and texture. Used for the Mixamo unit
    /// models, which ship with their own imported materials.
    /// </summary>
    public static void StyliseRenderers(GameObject root)
    {
        if (root == null || StylisedShader() == null)
        {
            return;
        }

        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Material[] source = renderers[i].sharedMaterials;
            if (source == null || source.Length == 0)
            {
                continue;
            }

            Material[] stylised = new Material[source.Length];
            for (int m = 0; m < source.Length; m++)
            {
                stylised[m] = StyliseMaterial(source[m]);
            }

            renderers[i].sharedMaterials = stylised;
        }
    }

    private static Material StyliseMaterial(Material source)
    {
        Color color = Color.white;
        Texture texture = null;
        if (source != null)
        {
            if (source.HasProperty(BaseColorId))
            {
                color = source.GetColor(BaseColorId);
            }
            else if (source.HasProperty("_Color"))
            {
                color = source.GetColor("_Color");
            }

            texture = source.HasProperty(BaseMapId) ? source.GetTexture(BaseMapId) : source.mainTexture;
        }

        Material material = CreateStylised(color);
        if (texture != null)
        {
            material.SetTexture(BaseMapId, texture);
            material.mainTexture = texture;
        }

        return material;
    }

    public static Material CreateUnlit(Color color, bool transparent = false)
    {
        Material material = new Material(UnlitShader());
        ApplyColor(material, color);
        material.SetTexture(BaseMapId, WhiteTexture());
        material.mainTexture = WhiteTexture();
        if (transparent)
        {
            SetTransparent(material);
        }
        else
        {
            SetOpaque(material);
        }

        return material;
    }

    public static Material CreateTileFill(Color color)
    {
        Material material = CreateUnlit(color, true);
        material.renderQueue = 3000;
        return material;
    }

    public static Material CreateTileBorder(Color color)
    {
        Material material = CreateUnlit(color, true);
        Texture2D ring = RingTexture();
        material.SetTexture(BaseMapId, ring);
        material.mainTexture = ring;
        material.renderQueue = 3001;
        return material;
    }

    public static Material SharedTileFill()
    {
        if (sharedFill == null)
        {
            sharedFill = CreateTileFill(Color.white);
        }

        return sharedFill;
    }

    public static Material SharedTileBorder()
    {
        if (sharedBorder == null)
        {
            sharedBorder = CreateTileBorder(Color.white);
        }

        return sharedBorder;
    }

    public static Material SharedFloor()
    {
        if (sharedFloor == null)
        {
            sharedFloor = CreateStylised(Color.white, false);
            Texture2D tile = TileTexture();
            sharedFloor.SetTexture(BaseMapId, tile);
            sharedFloor.mainTexture = tile;
        }

        return sharedFloor;
    }

    public static Material SharedFloorSide()
    {
        if (sharedFloorSide == null)
        {
            sharedFloorSide = CreateStylised(Color.white, false);
            Texture2D side = TileSideTexture();
            sharedFloorSide.SetTexture(BaseMapId, side);
            sharedFloorSide.mainTexture = side;
        }

        return sharedFloorSide;
    }

    public static Material SelectionOutline()
    {
        if (sharedSelectionOutline != null)
        {
            return sharedSelectionOutline;
        }

        sharedSelectionOutline = CreateFromShader(
            "Breach/SelectionOutline",
            new Color(1f, 0.82f, 0.18f, 1f));
        if (sharedSelectionOutline.HasProperty("_OutlineWidth"))
        {
            sharedSelectionOutline.SetFloat("_OutlineWidth", 0.038f);
        }

        return sharedSelectionOutline;
    }

    public static Material CreateHudHalftone(Color fill)
    {
        Material material = CreateFromShader("Breach/HudHalftone", fill);
        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", fill);
        }

        if (material.HasProperty("_InkColor"))
        {
            material.SetColor("_InkColor", new Color(0.04f, 0.05f, 0.08f, 1f));
        }

        if (material.HasProperty("_PaperColor"))
        {
            material.SetColor("_PaperColor", new Color(0.94f, 0.95f, 0.97f, 1f));
        }

        if (material.HasProperty("_DotScale"))
        {
            material.SetFloat("_DotScale", 7.5f);
        }

        if (material.HasProperty("_CornerRadius"))
        {
            material.SetFloat("_CornerRadius", 18f);
        }

        if (material.HasProperty("_OutlineWidth"))
        {
            material.SetFloat("_OutlineWidth", 5f);
        }

        return material;
    }

    public static Material CreateParticle(Color color)
    {
        return CreateUnlit(color, true);
    }

    public static Material CreateFromShader(string shaderName, Color color)
    {
        Shader shader = Shader.Find(shaderName);
        if (shader == null)
        {
            Debug.LogError($"Missing shader {shaderName}. Falling back to Breach/UnlitColor.");
            return CreateUnlit(color, true);
        }

        Material material = new Material(shader);
        if (material.HasProperty(BaseColorId))
        {
            material.SetColor(BaseColorId, color);
        }

        return material;
    }

    /// <summary>Flips a Breach/UnlitColor material instance to alpha blending.</summary>
    public static void MakeTransparent(Material material)
    {
        if (material != null)
        {
            SetTransparent(material);
        }
    }

    /// <summary>Restores a Breach/UnlitColor material instance to opaque.</summary>
    public static void MakeOpaque(Material material)
    {
        if (material != null)
        {
            SetOpaque(material);
        }
    }

    public static Mesh WorldQuad()
    {
        if (worldQuad != null)
        {
            return worldQuad;
        }

        worldQuad = new Mesh { name = "BreachWorldQuad" };
        worldQuad.vertices = new[]
        {
            new Vector3(-0.5f, 0f, -0.5f),
            new Vector3(0.5f, 0f, -0.5f),
            new Vector3(0.5f, 0f, 0.5f),
            new Vector3(-0.5f, 0f, 0.5f)
        };
        worldQuad.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 1f),
            new Vector2(0f, 1f)
        };
        worldQuad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        worldQuad.RecalculateNormals();
        worldQuad.RecalculateBounds();
        return worldQuad;
    }

    /// <summary>
    /// Unit tile block: a top face at y = 0 plus vertical side faces dropping to
    /// y = -1, so a floor tile reads as a cube from the side. Only the sides named
    /// in <paramref name="exposedSides"/> are built, which keeps interior tiles
    /// cheap and avoids coplanar faces between neighbours.
    /// Submesh 0 is the top face, submesh 1 is the sides.
    /// </summary>
    public static Mesh TileBlock(int exposedSides)
    {
        int mask = exposedSides & (TileBlockVariants - 1);
        if (tileBlocks[mask] != null)
        {
            return tileBlocks[mask];
        }

        List<Vector3> vertices = new List<Vector3>(20);
        List<Vector3> normals = new List<Vector3>(20);
        List<Vector2> uvs = new List<Vector2>(20);
        List<int> topTriangles = new List<int>(6);
        List<int> sideTriangles = new List<int>(24);

        AddFace(
            vertices, normals, uvs, topTriangles,
            new Vector3(0f, 0f, 0f),
            new Vector3(1f, 0f, 0f),
            new Vector3(0f, 0f, 1f),
            new Vector3(0f, 1f, 0f),
            0.5f,
            0.5f);

        // Side frames follow normal = cross(up, right) so the winding matches the
        // top face and back-face culling hides the inside of the slab.
        if ((mask & TileSideEast) != 0)
        {
            AddFace(
                vertices, normals, uvs, sideTriangles,
                new Vector3(0.5f, -0.5f, 0f),
                new Vector3(0f, 0f, 1f),
                new Vector3(0f, 1f, 0f),
                new Vector3(1f, 0f, 0f),
                0.5f,
                0.5f);
        }

        if ((mask & TileSideWest) != 0)
        {
            AddFace(
                vertices, normals, uvs, sideTriangles,
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(0f, 0f, -1f),
                new Vector3(0f, 1f, 0f),
                new Vector3(-1f, 0f, 0f),
                0.5f,
                0.5f);
        }

        if ((mask & TileSideNorth) != 0)
        {
            AddFace(
                vertices, normals, uvs, sideTriangles,
                new Vector3(0f, -0.5f, 0.5f),
                new Vector3(-1f, 0f, 0f),
                new Vector3(0f, 1f, 0f),
                new Vector3(0f, 0f, 1f),
                0.5f,
                0.5f);
        }

        if ((mask & TileSideSouth) != 0)
        {
            AddFace(
                vertices, normals, uvs, sideTriangles,
                new Vector3(0f, -0.5f, -0.5f),
                new Vector3(1f, 0f, 0f),
                new Vector3(0f, 1f, 0f),
                new Vector3(0f, 0f, -1f),
                0.5f,
                0.5f);
        }

        Mesh mesh = new Mesh { name = "BreachTileBlock" + mask };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(topTriangles, 0);
        mesh.SetTriangles(sideTriangles, 1);
        mesh.RecalculateBounds();

        tileBlocks[mask] = mesh;
        return mesh;
    }

    private static void AddFace(
        List<Vector3> vertices,
        List<Vector3> normals,
        List<Vector2> uvs,
        List<int> triangles,
        Vector3 center,
        Vector3 right,
        Vector3 up,
        Vector3 normal,
        float halfRight,
        float halfUp)
    {
        int baseIndex = vertices.Count;

        vertices.Add(center - right * halfRight - up * halfUp);
        vertices.Add(center + right * halfRight - up * halfUp);
        vertices.Add(center + right * halfRight + up * halfUp);
        vertices.Add(center - right * halfRight + up * halfUp);

        for (int i = 0; i < 4; i++)
        {
            normals.Add(normal);
        }

        uvs.Add(new Vector2(0f, 0f));
        uvs.Add(new Vector2(1f, 0f));
        uvs.Add(new Vector2(1f, 1f));
        uvs.Add(new Vector2(0f, 1f));

        triangles.Add(baseIndex + 0);
        triangles.Add(baseIndex + 2);
        triangles.Add(baseIndex + 1);
        triangles.Add(baseIndex + 0);
        triangles.Add(baseIndex + 3);
        triangles.Add(baseIndex + 2);
    }

    public static Texture2D WhiteTexture()
    {
        if (whiteTexture != null)
        {
            return whiteTexture;
        }

        whiteTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Point
        };
        whiteTexture.SetPixel(0, 0, Color.white);
        whiteTexture.Apply();
        return whiteTexture;
    }

    public static Texture2D TileTexture()
    {
        if (tileTexture != null)
        {
            return tileTexture;
        }

        const int size = 128;
        const int border = 2;
        tileTexture = new Texture2D(size, size, TextureFormat.RGBA32, true)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            anisoLevel = 4
        };

        // Two tiles meeting already put two borders side by side, and the ink pass
        // widens that again, so the baked grout stays hairline. Variation is a
        // smooth wash rather than per-texel noise: point sampled hash noise never
        // resolves at this zoom and reads as film grain.
        Color fill = new Color(1f, 0.995f, 0.975f, 1f);
        Color edge = new Color(0.14f, 0.13f, 0.2f, 1f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool onBorder = x < border || y < border || x >= size - border || y >= size - border;
                if (onBorder)
                {
                    tileTexture.SetPixel(x, y, edge);
                    continue;
                }

                float wash = 0.97f + Wash(x, y, 42f) * 0.05f;
                tileTexture.SetPixel(x, y, new Color(fill.r * wash, fill.g * wash, fill.b * wash, 1f));
            }
        }

        tileTexture.Apply();
        return tileTexture;
    }

    /// <summary>
    /// Vertical face of a floor block: a lit chiselled lip under the top edge, a
    /// darkening stone body with a couple of courses, and grout at the corners.
    /// </summary>
    public static Texture2D TileSideTexture()
    {
        if (tileSideTexture != null)
        {
            return tileSideTexture;
        }

        const int size = 128;
        const int grout = 2;
        const int lipTop = 8;
        const int lipDepth = 20;
        tileSideTexture = new Texture2D(size, size, TextureFormat.RGBA32, true)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            anisoLevel = 4
        };

        Color lip = new Color(0.93f, 0.91f, 0.85f, 1f);
        Color body = new Color(0.62f, 0.61f, 0.66f, 1f);
        Color deep = new Color(0.3f, 0.29f, 0.38f, 1f);
        Color ink = new Color(0.11f, 0.1f, 0.16f, 1f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool onSideGrout = x < grout || x >= size - grout;
                bool onTopInk = y >= size - grout;
                bool onBottomInk = y < grout;
                if (onSideGrout || onTopInk || onBottomInk)
                {
                    tileSideTexture.SetPixel(x, y, ink);
                    continue;
                }

                Color color;
                if (y >= size - lipDepth && y < size - lipTop)
                {
                    color = lip;
                }
                else if (y >= size - lipTop)
                {
                    color = Color.Lerp(lip, ink, 0.45f);
                }
                else
                {
                    // 0 just below the lip, 1 at the base of the block.
                    float drop = 1f - (float)y / (size - lipDepth);
                    color = Color.Lerp(body, deep, drop * drop);

                    int course = y % 38;
                    if (course < 2)
                    {
                        color = Color.Lerp(color, ink, 0.4f);
                    }
                }

                float wash = 0.94f + Wash(x, y, 34f) * 0.1f;
                tileSideTexture.SetPixel(x, y, new Color(color.r * wash, color.g * wash, color.b * wash, 1f));
            }
        }

        tileSideTexture.Apply();
        return tileSideTexture;
    }

    /// <summary>Deterministic 0..1 hash so baked textures are identical every run.</summary>
    private static float Speckle(int x, int y)
    {
        int hash = x * 73856093 ^ y * 19349663;
        hash = (hash ^ (hash >> 13)) * 1274126177;
        return ((hash >> 8) & 0xFFFF) / 65535f;
    }

    /// <summary>
    /// Smooth 0..1 value noise on a coarse cell grid. Used instead of per-texel
    /// hash so surface variation reads as a painted wash at gameplay zoom.
    /// </summary>
    private static float Wash(int x, int y, float cell)
    {
        float fx = x / cell;
        float fy = y / cell;
        int cx = Mathf.FloorToInt(fx);
        int cy = Mathf.FloorToInt(fy);

        float tx = fx - cx;
        float ty = fy - cy;
        tx = tx * tx * (3f - 2f * tx);
        ty = ty * ty * (3f - 2f * ty);

        float lower = Mathf.Lerp(Speckle(cx, cy), Speckle(cx + 1, cy), tx);
        float upper = Mathf.Lerp(Speckle(cx, cy + 1), Speckle(cx + 1, cy + 1), tx);
        return Mathf.Lerp(lower, upper, ty);
    }

    public static Texture2D RingTexture()
    {
        if (ringTexture != null)
        {
            return ringTexture;
        }

        const int size = 64;
        const int border = 7;
        ringTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Point
        };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool edge = x < border || y < border || x >= size - border || y >= size - border;
                ringTexture.SetPixel(x, y, edge ? Color.white : Color.clear);
            }
        }

        ringTexture.Apply();
        return ringTexture;
    }

    /// <summary>
    /// Circular annulus for the unit selection marker. The marker used to be a
    /// solid cylinder cap, which read as a painted disc under the unit rather than
    /// a ring.
    /// </summary>
    public static Texture2D UnitRingTexture()
    {
        if (unitRingTexture != null)
        {
            return unitRingTexture;
        }

        const int size = 128;
        const float outer = 0.47f;
        const float inner = 0.38f;
        unitRingTexture = new Texture2D(size, size, TextureFormat.RGBA32, true)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        float feather = 1.5f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size - 0.5f;
                float dy = (y + 0.5f) / size - 0.5f;
                float radius = Mathf.Sqrt(dx * dx + dy * dy);

                float alpha = Mathf.SmoothStep(0f, 1f, (radius - inner + feather) / feather * 0.5f);
                alpha *= 1f - Mathf.SmoothStep(0f, 1f, (radius - outer + feather) / (feather * 2f));
                unitRingTexture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(alpha)));
            }
        }

        unitRingTexture.Apply();
        return unitRingTexture;
    }

    /// <summary>
    /// Soft contact shadow for a unit: opaque at the feet, faded to nothing at the
    /// rim. A hard edged disc reads as a colour stain on the floor.
    /// </summary>
    public static Texture2D UnitShadowTexture()
    {
        if (unitShadowTexture != null)
        {
            return unitShadowTexture;
        }

        const int size = 128;
        unitShadowTexture = new Texture2D(size, size, TextureFormat.RGBA32, true)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size - 0.5f;
                float dy = (y + 0.5f) / size - 0.5f;
                float radius = Mathf.Sqrt(dx * dx + dy * dy) / 0.5f;

                float alpha = 1f - Mathf.SmoothStep(0.25f, 1f, radius);
                unitShadowTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
            }
        }

        unitShadowTexture.Apply();
        return unitShadowTexture;
    }

    public static void ApplyBlock(MeshRenderer renderer, MaterialPropertyBlock block, Color color, Texture texture)
    {
        if (renderer == null)
        {
            return;
        }

        block.Clear();
        block.SetColor(BaseColorId, color);
        block.SetTexture(BaseMapId, texture != null ? texture : WhiteTexture());
        renderer.SetPropertyBlock(block);
    }

    /// <summary>Tints one submesh, used to give tile block tops and sides separate colours.</summary>
    public static void ApplyBlock(
        MeshRenderer renderer,
        MaterialPropertyBlock block,
        int materialIndex,
        Color color,
        Texture texture)
    {
        if (renderer == null)
        {
            return;
        }

        block.Clear();
        block.SetColor(BaseColorId, color);
        block.SetTexture(BaseMapId, texture != null ? texture : WhiteTexture());
        renderer.SetPropertyBlock(block, materialIndex);
    }

    private static void ApplyColor(Material material, Color color)
    {
        material.SetColor(BaseColorId, color);
        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", color);
        }

        material.color = color;
        material.SetTextureScale("_BaseMap", Vector2.one);
        material.SetTextureOffset("_BaseMap", Vector2.zero);
    }

    private static void SetOpaque(Material material)
    {
        material.SetFloat("_SrcBlend", (float)BlendMode.One);
        material.SetFloat("_DstBlend", (float)BlendMode.Zero);
        material.SetFloat("_ZWrite", 1f);
        material.SetOverrideTag("RenderType", "Opaque");
        material.renderQueue = 2000;
    }

    private static void SetTransparent(Material material)
    {
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        material.SetOverrideTag("RenderType", "Transparent");
        material.renderQueue = 3000;
    }

    private static Shader UnlitShader()
    {
        if (unlitShader == null)
        {
            unlitShader = Shader.Find("Breach/UnlitColor");
        }

        if (unlitShader == null && !loggedMissingShader)
        {
            loggedMissingShader = true;
            Debug.LogError("Missing shader Breach/UnlitColor. Tiles will not render until the shader compiles.");
        }

        return unlitShader;
    }

    private static Shader StylisedShader()
    {
        if (stylisedShader == null)
        {
            stylisedShader = Shader.Find("Breach/ArcaneSurface");
        }

        if (stylisedShader == null && !loggedMissingStylisedShader)
        {
            loggedMissingStylisedShader = true;
            Debug.LogError("Missing shader Breach/ArcaneSurface. Falling back to Breach/UnlitColor.");
        }

        return stylisedShader;
    }
}
