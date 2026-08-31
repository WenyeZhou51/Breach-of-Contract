using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HealthPipView : MonoBehaviour
{
    private static Sprite pipSprite;
    private static Sprite actionDotSprite;

    private readonly List<SpriteRenderer> pips = new List<SpriteRenderer>();
    private readonly List<SpriteRenderer> actionDots = new List<SpriteRenderer>();

    private Unit unit;
    private Transform pipRoot;
    private Color filledColor;
    private Coroutine loseRoutine;
    private float height = 1.9f;
    private float impactDelaySeconds = 0.4f;

    public void Hide()
    {
        if (pipRoot != null)
        {
            pipRoot.gameObject.SetActive(false);
        }
    }

    public void Bind(Unit boundUnit, float pipHeight, float impactDelaySeconds = 0.4f)
    {
        Unbind();

        unit = boundUnit;
        height = pipHeight;
        this.impactDelaySeconds = impactDelaySeconds;
        if (unit == null)
        {
            return;
        }

        filledColor = unit.Team == Team.Player
            ? new Color(0.96f, 0.86f, 0.32f, 1f)
            : new Color(0.86f, 0.18f, 0.16f, 1f);

        EnsureRoot();
        Rebuild(unit.healthComponent.CurrentHealth);
        unit.healthComponent.Damaged += HandleDamaged;
        unit.healthComponent.Healed += HandleHealed;
        unit.healthComponent.MaxHealthChanged += HandleMaxHealthChanged;
        unit.ActionPointsChanged += HandleActionPointsChanged;
    }

    private void LateUpdate()
    {
        if (pipRoot == null || !pipRoot.gameObject.activeSelf)
        {
            return;
        }

        Camera camera = Camera.main;
        if (camera == null)
        {
            return;
        }

        pipRoot.position = transform.position + Vector3.up * height;
        pipRoot.rotation = Quaternion.LookRotation(camera.transform.forward, Vector3.up);
    }

    private void OnDestroy()
    {
        Unbind();
    }

    private void Unbind()
    {
        if (loseRoutine != null)
        {
            StopCoroutine(loseRoutine);
            loseRoutine = null;
        }

        if (unit != null)
        {
            unit.healthComponent.Damaged -= HandleDamaged;
            unit.healthComponent.Healed -= HandleHealed;
            unit.healthComponent.MaxHealthChanged -= HandleMaxHealthChanged;
            unit.ActionPointsChanged -= HandleActionPointsChanged;
            unit = null;
        }
    }

    private void HandleHealed(int previous, int current)
    {
        Rebuild(current);
    }

    private void HandleMaxHealthChanged()
    {
        if (unit != null)
        {
            Rebuild(unit.healthComponent.CurrentHealth);
        }
    }

    private void HandleActionPointsChanged()
    {
        RefreshActionDots();
    }

    private void HandleDamaged(int previous, int current)
    {
        if (loseRoutine != null)
        {
            StopCoroutine(loseRoutine);
        }

        loseRoutine = StartCoroutine(PlayLoss(previous, current));
    }

    private IEnumerator PlayLoss(int previous, int current)
    {
        UnitView view = GetComponent<UnitView>();
        float delay = view != null
            ? view.ResolveImpactFeedbackDelay()
            : impactDelaySeconds;
        yield return new WaitForSeconds(delay);

        int from = Mathf.Clamp(previous, 0, pips.Count);
        int to = Mathf.Clamp(current, 0, pips.Count);

        for (int i = 0; i < pips.Count; i++)
        {
            if (pips[i] != null)
            {
                pips[i].enabled = i < from;
                pips[i].color = filledColor;
            }
        }

        for (int i = from - 1; i >= to; i--)
        {
            StartCoroutine(LosePip(pips[i]));
            yield return new WaitForSeconds(0.1f);
        }

        yield return new WaitForSeconds(0.45f);
        loseRoutine = null;
    }

    private IEnumerator LosePip(SpriteRenderer pip)
    {
        if (pip == null)
        {
            yield break;
        }

        Vector3 start = pip.transform.position;
        pip.enabled = true;
        pip.color = Color.white;
        yield return new WaitForSeconds(0.07f);
        pip.color = filledColor;
        yield return new WaitForSeconds(0.05f);
        pip.color = Color.white;
        yield return new WaitForSeconds(0.06f);

        pip.enabled = false;

        GameObject falling = new GameObject("FallingPip");
        falling.transform.position = start;
        falling.transform.rotation = pip.transform.rotation;
        falling.transform.localScale = pip.transform.lossyScale;

        SpriteRenderer fallingRenderer = falling.AddComponent<SpriteRenderer>();
        fallingRenderer.sprite = pip.sprite;
        fallingRenderer.color = Color.white;
        fallingRenderer.sortingOrder = 40;

        float duration = 0.45f;
        float elapsed = 0f;
        const float fallSpeed = 1.6f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            falling.transform.position = start + Vector3.down * (fallSpeed * elapsed);
            Color color = Color.white;
            color.a = 1f - t;
            fallingRenderer.color = color;
            yield return null;
        }

        Destroy(falling);
    }

    private void EnsureRoot()
    {
        if (pipRoot != null)
        {
            return;
        }

        pipSprite ??= CreatePipSprite();
        actionDotSprite ??= CreateDotSprite();

        GameObject root = new GameObject("HealthPips");
        root.transform.SetParent(transform, false);
        root.transform.localPosition = new Vector3(0f, height, 0f);
        pipRoot = root.transform;
    }

    private void Rebuild(int currentHealth)
    {
        ClearPips();

        if (unit == null || pipRoot == null)
        {
            return;
        }

        int max = Mathf.Max(0, unit.healthComponent.MaxHealth);
        const float width = 0.09f;
        const float pipHeight = 0.18f;
        const float gap = 0.035f;
        float total = max * width + Mathf.Max(0, max - 1) * gap;
        float startX = -total * 0.5f + width * 0.5f;

        for (int i = 0; i < max; i++)
        {
            GameObject pipObject = new GameObject("Pip_" + i);
            pipObject.transform.SetParent(pipRoot, false);
            pipObject.transform.localPosition = new Vector3(startX + i * (width + gap), 0f, 0f);
            pipObject.transform.localScale = new Vector3(width, pipHeight, 1f);

            SpriteRenderer renderer = pipObject.AddComponent<SpriteRenderer>();
            renderer.sprite = pipSprite;
            renderer.color = filledColor;
            renderer.sortingOrder = 40;
            renderer.enabled = i < currentHealth;
            pips.Add(renderer);
        }

        RebuildActionDots(startX + Mathf.Max(0, max) * (width + gap) - gap + 0.08f);
    }

    private void RebuildActionDots(float startX)
    {
        ClearActionDots();
        if (unit == null || pipRoot == null || !ShowsActionPoints(unit))
        {
            return;
        }

        const float size = 0.07f;
        const float gap = 0.04f;
        int max = Mathf.Max(0, unit.MaxActionPoints);
        for (int i = 0; i < max; i++)
        {
            GameObject dotObject = new GameObject("ActionDot_" + i);
            dotObject.transform.SetParent(pipRoot, false);
            dotObject.transform.localPosition = new Vector3(startX + i * (size + gap), 0f, 0f);
            dotObject.transform.localScale = new Vector3(size, size, 1f);

            SpriteRenderer renderer = dotObject.AddComponent<SpriteRenderer>();
            renderer.sprite = actionDotSprite;
            renderer.sortingOrder = 40;
            actionDots.Add(renderer);
        }

        RefreshActionDots();
    }

    private void RefreshActionDots()
    {
        if (unit == null)
        {
            return;
        }

        int remaining = Mathf.Clamp(unit.RemainingActionPoints, 0, actionDots.Count);
        Color ready = new Color(1f, 1f, 1f, 0.55f);
        Color spent = new Color(1f, 1f, 1f, 0.16f);
        for (int i = 0; i < actionDots.Count; i++)
        {
            if (actionDots[i] != null)
            {
                actionDots[i].color = i < remaining ? ready : spent;
            }
        }
    }

    private static bool ShowsActionPoints(Unit unit)
    {
        return unit.Team == Team.Player || unit.IsControlled;
    }

    private void ClearPips()
    {
        for (int i = 0; i < pips.Count; i++)
        {
            if (pips[i] != null)
            {
                Destroy(pips[i].gameObject);
            }
        }

        pips.Clear();
        ClearActionDots();
    }

    private void ClearActionDots()
    {
        for (int i = 0; i < actionDots.Count; i++)
        {
            if (actionDots[i] != null)
            {
                Destroy(actionDots[i].gameObject);
            }
        }

        actionDots.Clear();
    }

    private static Sprite CreatePipSprite()
    {
        const int size = 16;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool edge = x == 0 || y == 0 || x == size - 1 || y == size - 1;
                texture.SetPixel(x, y, edge ? new Color(1f, 1f, 1f, 0.35f) : Color.white);
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 16f);
    }

    private static Sprite CreateDotSprite()
    {
        const int size = 16;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float center = (size - 1) * 0.5f;
        float radius = size * 0.5f - 0.6f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                texture.SetPixel(x, y, distance <= radius ? Color.white : Color.clear);
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 16f);
    }
}
