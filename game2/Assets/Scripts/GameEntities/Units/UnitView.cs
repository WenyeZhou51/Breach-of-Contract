using System.Collections;
using UnityEngine;

public class UnitView : MonoBehaviour, ISelectable
{
    private GridCoordinateSystem gridCoordinateSystem;
    private Unit unit;
    private Transform modelRoot;
    private GameObject selectionRing;
    private GameObject groundShadow;
    private UnitAnimationDriver animationDriver;
    private HealthPipView healthPips;
    private CapsuleCollider bodyCollider;
    private Transform muzzle;

    public void Initialise(GridCoordinateSystem gridCoordinateSystem)
    {
        this.gridCoordinateSystem = gridCoordinateSystem;
        EnsurePresentation();
        SetSelection(false);
        SetVisible(false);
    }

    public void AttachModel(GameObject model, UnitAnimationDriver.Clips clips)
    {
        EnsurePresentation();
        if (modelRoot.childCount > 0)
        {
            for (int i = modelRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(modelRoot.GetChild(i).gameObject);
            }
        }

        model.transform.SetParent(modelRoot, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        StripImportJunk(model);
        SnapFeet(model);
        AttachWeapon(model);
        EnsureCollider();

        Animator animator = model.GetComponent<Animator>();
        if (animator == null)
        {
            animator = model.GetComponentInChildren<Animator>();
        }

        if (animator == null)
        {
            animator = model.AddComponent<Animator>();
        }

        animator.applyRootMotion = false;
        animationDriver = model.GetComponent<UnitAnimationDriver>();
        if (animationDriver == null)
        {
            animationDriver = model.AddComponent<UnitAnimationDriver>();
        }

        animationDriver.Configure(animator, clips);
    }

    public void SetPosition(Vector3Int pos)
    {
        transform.position = gridCoordinateSystem.GridToWorld(pos);
    }

    public void Bind(Unit unit)
    {
        this.unit = unit;
        ApplyTeamTint();

        if (healthPips == null)
        {
            healthPips = gameObject.AddComponent<HealthPipView>();
        }

        healthPips.Bind(unit, 1.9f);
        SetHunkered(unit != null && unit.IsHunkered);
    }

    public IEnumerator MoveTo(Vector3 targetPos, float speed = 5f)
    {
        bool hasFacing = TryFacingTo(targetPos, out Quaternion facing);
        float step = Mathf.Max(0.4f, speed);
        while ((transform.position - targetPos).sqrMagnitude > 0.0001f)
        {
            if (hasFacing)
            {
                modelRoot.rotation = Quaternion.Slerp(modelRoot.rotation, facing, 1f - Mathf.Exp(-14f * Time.deltaTime));
            }

            transform.position = Vector3.MoveTowards(transform.position, targetPos, step * Time.deltaTime);
            yield return null;
        }

        transform.position = targetPos;
        if (hasFacing)
        {
            modelRoot.rotation = facing;
        }
    }

    public void SetMoving(bool moving)
    {
        animationDriver?.SetMoving(moving);
    }

    private Coroutine slideRoutine;

    public void SlideTo(Vector3Int gridPos)
    {
        if (slideRoutine != null)
        {
            StopCoroutine(slideRoutine);
        }

        slideRoutine = StartCoroutine(SlideRoutine(gridCoordinateSystem.GridToWorld(gridPos)));
    }

    public void PlayFallAndDestroy()
    {
        StopAllCoroutines();
        animationDriver?.PlayDeath();
        StartCoroutine(FallAndDestroy());
    }

    // Damage presentation (shoot windup + tracer, grenade arc) lands roughly
    // this long after the simulation resolves. Keep death reactions in sync.
    private const float ImpactDelaySeconds = 0.4f;

    public void PlayDeathAndDestroy()
    {
        StopAllCoroutines();
        StartCoroutine(DeathAndDestroy());
    }

    public void SetHunkered(bool value)
    {
        animationDriver?.SetHunkered(value);
    }

    public void SetSelection(bool value)
    {
        if (selectionRing != null)
        {
            selectionRing.SetActive(value);
        }
    }

    public void SetVisible(bool value)
    {
        gameObject.SetActive(value);
    }

    public void FaceWorld(Vector3 worldPos)
    {
        if (TryFacingTo(worldPos, out Quaternion facing))
        {
            modelRoot.rotation = facing;
        }
    }

    private bool TryFacingTo(Vector3 worldPos, out Quaternion facing)
    {
        Vector3 delta = worldPos - transform.position;
        delta.y = 0f;
        if (delta.sqrMagnitude < 0.0001f)
        {
            facing = Quaternion.identity;
            return false;
        }

        facing = Quaternion.LookRotation(delta.normalized, Vector3.up);
        return true;
    }

    public void FaceGrid(Vector3Int gridPos)
    {
        FaceWorld(gridCoordinateSystem.GridToWorld(gridPos));
    }

    public void PlayShoot()
    {
        animationDriver?.PlayShoot();
    }

    public void PlayHit()
    {
        animationDriver?.PlayHit();
    }

    public void PlayKick()
    {
        animationDriver?.PlayKick();
    }

    public void PlayThrow()
    {
        animationDriver?.PlayThrow();
    }

    public Vector3 GetMuzzleWorld()
    {
        if (muzzle != null)
        {
            return muzzle.position;
        }

        return transform.position + Vector3.up * 1.35f + modelRoot.forward * 0.45f;
    }

    public Unit GetUnit()
    {
        return unit;
    }

    private IEnumerator SlideRoutine(Vector3 targetPos)
    {
        FaceWorld(targetPos);
        animationDriver?.PlayHit();
        float duration = 0.18f;
        float elapsed = 0f;
        Vector3 start = transform.position;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            transform.position = Vector3.Lerp(start, targetPos, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        transform.position = targetPos;
        slideRoutine = null;
    }

    private IEnumerator FallAndDestroy()
    {
        Vector3 start = transform.position;
        Vector3 end = start + Vector3.down * 2.2f;
        const float duration = 0.55f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            transform.position = Vector3.Lerp(start, end, t * t);
            yield return null;
        }

        Destroy(gameObject);
    }

    private IEnumerator DeathAndDestroy()
    {
        yield return new WaitForSeconds(ImpactDelaySeconds);
        animationDriver?.PlayDeath();
        yield return new WaitForSeconds(1.15f);
        Destroy(gameObject);
    }

    private void ApplyTeamTint()
    {
        if (groundShadow == null || unit == null)
        {
            return;
        }

        MeshRenderer shadowRenderer = groundShadow.GetComponent<MeshRenderer>();
        Color shadow = unit.Team == Team.Player
            ? new Color(0.35f, 0.72f, 0.95f, 0.4f)
            : new Color(0.85f, 0.2f, 0.18f, 0.4f);
        shadowRenderer.material.color = shadow;
        if (shadowRenderer.material.HasProperty("_BaseColor"))
        {
            shadowRenderer.material.SetColor("_BaseColor", shadow);
        }

        MeshRenderer ringRenderer = selectionRing.GetComponent<MeshRenderer>();
        Color ring = unit.Team == Team.Player
            ? new Color(0.95f, 0.82f, 0.28f, 0.95f)
            : new Color(1f, 0.45f, 0.2f, 0.95f);
        ringRenderer.material.color = ring;
        if (ringRenderer.material.HasProperty("_BaseColor"))
        {
            ringRenderer.material.SetColor("_BaseColor", ring);
        }
    }

    private void EnsurePresentation()
    {
        if (modelRoot != null)
        {
            return;
        }

        GameObject model = new GameObject("Model");
        model.transform.SetParent(transform, false);
        modelRoot = model.transform;

        groundShadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        groundShadow.name = "GroundShadow";
        Object.Destroy(groundShadow.GetComponent<Collider>());
        groundShadow.transform.SetParent(transform, false);
        groundShadow.transform.localPosition = new Vector3(0f, 0.02f, 0f);
        groundShadow.transform.localScale = new Vector3(0.9f, 0.02f, 0.9f);
        MeshRenderer shadowRenderer = groundShadow.GetComponent<MeshRenderer>();
        shadowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        shadowRenderer.material = PresentationMaterials.CreateUnlit(new Color(0f, 0f, 0f, 0.4f), true);

        selectionRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        selectionRing.name = "SelectionRing";
        Object.Destroy(selectionRing.GetComponent<Collider>());
        selectionRing.transform.SetParent(transform, false);
        selectionRing.transform.localPosition = new Vector3(0f, 0.03f, 0f);
        selectionRing.transform.localScale = new Vector3(1.15f, 0.015f, 1.15f);
        MeshRenderer ringRenderer = selectionRing.GetComponent<MeshRenderer>();
        ringRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ringRenderer.material = PresentationMaterials.CreateUnlit(Color.white, true);
        selectionRing.SetActive(false);

        EnsureCollider();
    }

    private void EnsureCollider()
    {
        bodyCollider = GetComponent<CapsuleCollider>();
        if (bodyCollider == null)
        {
            bodyCollider = gameObject.AddComponent<CapsuleCollider>();
        }

        bodyCollider.center = new Vector3(0f, 0.9f, 0f);
        bodyCollider.radius = 0.35f;
        bodyCollider.height = 1.8f;
        bodyCollider.direction = 1;
    }

    private static void StripImportJunk(GameObject model)
    {
        Camera[] cameras = model.GetComponentsInChildren<Camera>(true);
        for (int i = 0; i < cameras.Length; i++)
        {
            Object.Destroy(cameras[i].gameObject);
        }

        Light[] lights = model.GetComponentsInChildren<Light>(true);
        for (int i = 0; i < lights.Length; i++)
        {
            Object.Destroy(lights[i]);
        }
    }

    private static void SnapFeet(GameObject model)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return;
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        float height = bounds.size.y;
        if (height > 0.01f)
        {
            float scale = 1.7f / height;
            model.transform.localScale *= scale;
            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }
        }

        Vector3 feet = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        Vector3 localFeet = model.transform.parent.InverseTransformPoint(feet);
        model.transform.localPosition -= localFeet;
    }

    private void AttachWeapon(GameObject model)
    {
        Transform hand = FindBone(model.transform, "RightHand");
        GameObject weapon = GameObject.CreatePrimitive(PrimitiveType.Cube);
        weapon.name = "RifleProp";
        Object.Destroy(weapon.GetComponent<Collider>());
        weapon.transform.SetParent(hand != null ? hand : model.transform, false);
        if (hand != null)
        {
            weapon.transform.localPosition = new Vector3(0f, 0.04f, 0.18f);
            weapon.transform.localRotation = Quaternion.Euler(0f, 90f, -90f);
            weapon.transform.localScale = new Vector3(0.06f, 0.06f, 0.42f);
        }
        else
        {
            weapon.transform.localPosition = new Vector3(0.18f, 1.15f, 0.22f);
            weapon.transform.localScale = new Vector3(0.08f, 0.08f, 0.5f);
        }

        MeshRenderer renderer = weapon.GetComponent<MeshRenderer>();
        renderer.material = PresentationMaterials.CreateUnlit(new Color(0.12f, 0.12f, 0.14f, 1f));
        muzzle = new GameObject("Muzzle").transform;
        muzzle.SetParent(weapon.transform, false);
        muzzle.localPosition = new Vector3(0f, 0f, 0.5f);
    }

    private static Transform FindBone(Transform root, string name)
    {
        if (root.name.Contains(name))
        {
            return root;
        }

        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindBone(root.GetChild(i), name);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }
}
