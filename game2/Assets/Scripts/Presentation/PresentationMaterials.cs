using UnityEngine;
using UnityEngine.Rendering;

public static class PresentationMaterials
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");

    private static Shader unlitShader;
    private static Texture2D whiteTexture;
    private static Texture2D ringTexture;
    private static Texture2D tileTexture;
    private static Mesh worldQuad;
    private static Material sharedFill;
    private static Material sharedBorder;
    private static Material sharedFloor;
    private static bool loggedMissingShader;

    public static int ColorPropertyId => BaseColorId;

    public static int TexturePropertyId => BaseMapId;

    public static Material CreateLit(Color color, bool transparent = false)
    {
        return CreateUnlit(color, transparent);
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
            sharedFloor = CreateUnlit(Color.white, false);
            Texture2D tile = TileTexture();
            sharedFloor.SetTexture(BaseMapId, tile);
            sharedFloor.mainTexture = tile;
        }

        return sharedFloor;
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
        const int border = 10;
        tileTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Point
        };

        Color32 fill = new Color32(255, 255, 255, 255);
        Color32 edge = new Color32(8, 8, 8, 255);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool onBorder = x < border || y < border || x >= size - border || y >= size - border;
                tileTexture.SetPixel(x, y, onBorder ? edge : fill);
            }
        }

        tileTexture.Apply();
        return tileTexture;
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
}
