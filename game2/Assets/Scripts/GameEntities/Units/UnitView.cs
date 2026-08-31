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
    private UnitAnimationSettings animationSettings;
    private HealthPipView healthPips;
    private StunStarsView stunStars;
    private BurningView burningView;
    private CapsuleCollider bodyCollider;
    private Transform muzzle;
    private Coroutine hitDelayRoutine;
    private Coroutine faceRoutine;
    private float impactDelayOverride;
    private bool hasImpactDelayOverride;
    private bool clearImpactDelayOverride;
    private AudioClip runClip;

    public UnitAnimationSettings AnimationSettings => animationSettings;

    public void Initialise(GridCoordinateSystem gridCoordinateSystem)
    {
        this.gridCoordinateSystem = gridCoordinateSystem;
        EnsurePresentation();
        SetSelection(false);
        SetVisible(false);
    }

    public void AttachModel(GameObject model, UnitAnimationDriver.Clips clips, UnitAnimationSettings animationSettings)
    {
        this.animationSettings = animationSettings;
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

        animationDriver.Configure(animator, clips, animationSettings);
    }

    public void SetPosition(Vector3Int pos)
    {
        transform.position = gridCoordinateSystem.GridToWorld(pos);
    }

    public void Bind(Unit unit)
    {
        this.unit = unit;
        ApplyTeamTint();
        ApplyHeldWeapon();

        if (healthPips == null)
        {
            healthPips = gameObject.AddComponent<HealthPipView>();
        }

        healthPips.Bind(unit, 3.23f, ImpactFeedbackDelay);
        SetHunkered(unit != null && unit.IsHunkered);
        SetStunned(unit != null && unit.IsStunned, 0f);
        SetBurning(unit != null && unit.IsBurning);
        ApplySimFacing();
    }

    public void ApplySimFacing()
    {
        if (unit == null || gridCoordinateSystem == null)
        {
            return;
        }

        FaceGrid(unit.GridPos + unit.Facing);
    }

    public IEnumerator MoveTo(Vector3 targetPos, float speed = 5f)
    {
        bool hasFacing = TryFacingTo(targetPos, out Quaternion facing);
        while ((transform.position - targetPos).sqrMagnitude > 0.0001f)
        {
            if (hasFacing)
            {
                modelRoot.rotation = Quaternion.Slerp(modelRoot.rotation, facing, 1f - Mathf.Exp(-14f * Time.deltaTime));
            }

            float step = Mathf.Max(0.4f, animationSettings != null ? animationSettings.moveSpeed : speed);
            transform.position = Vector3.MoveTowards(transform.position, targetPos, step * Time.deltaTime);
            yield return null;
        }

        transform.position = targetPos;
        if (hasFacing)
        {
            modelRoot.rotation = facing;
        }
    }

    public void SetRunClip(AudioClip clip)
    {
        runClip = clip;
    }

    public void SetMoving(bool moving)
    {
        animationDriver?.SetMoving(moving);
        PresentationAudio.SetLooping(this, runClip, moving);
    }

    private Coroutine slideRoutine;

    public void SlideTo(Vector3Int gridPos)
    {
        if (slideRoutine != null)
        {
            StopCoroutine(slideRoutine);
        }

        slideRoutine = StartCoroutine(SlideRoutine(
            gridCoordinateSystem.GridToWorld(gridPos),
            PeekImpactDelayOverride()));
    }

    public void PlayFallAndDestroy(Vector3Int voidPos)
    {
        SetMoving(false);
        stunStars?.Hide();
        StopAllCoroutines();
        StartCoroutine(FallAndDestroy(voidPos));
    }

    // Hit plays when the first round leaves the barrel (~shootWindupSeconds).
    // Ragdoll starts after the burst so the death clip cannot eat the hit.
    public float ImpactFeedbackDelay => ResolveImpactFeedbackDelay();

    public void SetImpactDelayOverride(float seconds)
    {
        impactDelayOverride = Mathf.Max(0f, seconds);
        hasImpactDelayOverride = true;
        clearImpactDelayOverride = true;
    }

    public float ResolveImpactFeedbackDelay()
    {
        if (hasImpactDelayOverride)
        {
            return impactDelayOverride;
        }

        return animationSettings != null ? animationSettings.impactFeedbackDelaySeconds : 0.4f;
    }

    private float PeekImpactDelayOverride()
    {
        return hasImpactDelayOverride ? impactDelayOverride : 0f;
    }

    private float RagdollDelaySeconds =>
        animationSettings != null ? animationSettings.ragdollDelaySeconds : 0.5f;

    private float RagdollSeconds =>
        animationSettings != null ? animationSettings.ragdollSeconds : 1f;

    public void PlayDeathAndDestroy()
    {
        StartCoroutine(DeathAndDestroy());
    }

    public void SetHunkered(bool value)
    {
        animationDriver?.SetHunkered(value);
    }

    public void SetStunned(bool value)
    {
        SetStunned(value, value ? ResolveImpactFeedbackDelay() : 0f);
    }

    public void SetStunned(bool value, float delay)
    {
        if (stunStars == null)
        {
            stunStars = gameObject.AddComponent<StunStarsView>();
        }

        if (value)
        {
            stunStars.Show(delay);
            return;
        }

        stunStars.Hide();
    }

    public void SetBurning(bool value)
    {
        if (burningView == null)
        {
            burningView = gameObject.AddComponent<BurningView>();
        }

        if (value)
        {
            burningView.Show();
            return;
        }

        burningView.Hide();
    }

    public void SetSelection(bool value)
    {
        if (selectionRing != null)
        {
            selectionRing.SetActive(value);
        }

        ApplySelectionOutline(value);
    }

    private void ApplySelectionOutline(bool enabled)
    {
        Material outline = PresentationMaterials.SelectionOutline();
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (ShouldSkipOutline(renderer))
            {
                continue;
            }

            Material[] materials = renderer.sharedMaterials;
            int outlineIndex = IndexOfOutline(materials, outline);
            if (enabled && outlineIndex < 0)
            {
                Material[] next = new Material[materials.Length + 1];
                for (int m = 0; m < materials.Length; m++)
                {
                    next[m] = materials[m];
                }

                next[next.Length - 1] = outline;
                renderer.sharedMaterials = next;
            }
            else if (!enabled && outlineIndex >= 0)
            {
                Material[] next = new Material[materials.Length - 1];
                int write = 0;
                for (int m = 0; m < materials.Length; m++)
                {
                    if (m != outlineIndex)
                    {
                        next[write++] = materials[m];
                    }
                }

                renderer.sharedMaterials = next;
            }
        }
    }

    private static bool ShouldSkipOutline(Renderer renderer)
    {
        if (renderer == null || renderer is SpriteRenderer)
        {
            return true;
        }

        string name = renderer.gameObject.name;
        return name == "GroundShadow" ||
               name == "SelectionRing" ||
               name.StartsWith("HealthPips") ||
               name.StartsWith("Pip_") ||
               name.StartsWith("StunStar") ||
               name == "FallingPip";
    }

    private static int IndexOfOutline(Material[] materials, Material outline)
    {
        if (materials == null || outline == null)
        {
            return -1;
        }

        for (int i = 0; i < materials.Length; i++)
        {
            if (materials[i] == outline)
            {
                return i;
            }
        }

        return -1;
    }

    public void SetVisible(bool value)
    {
        gameObject.SetActive(value);
    }

    public void FaceWorld(Vector3 worldPos)
    {
        if (faceRoutine != null)
        {
            StopCoroutine(faceRoutine);
            faceRoutine = null;
        }

        if (TryFacingTo(worldPos, out Quaternion facing))
        {
            modelRoot.rotation = facing;
        }
    }

    public Coroutine TurnToWorld(Vector3 worldPos, float seconds)
    {
        if (!TryFacingTo(worldPos, out Quaternion facing) || modelRoot == null)
        {
            return null;
        }

        if (faceRoutine != null)
        {
            StopCoroutine(faceRoutine);
        }

        faceRoutine = StartCoroutine(TurnToWorldRoutine(facing, seconds));
        return faceRoutine;
    }

    private IEnumerator TurnToWorldRoutine(Quaternion facing, float seconds)
    {
        if (seconds <= 0.001f)
        {
            modelRoot.rotation = facing;
            faceRoutine = null;
            yield break;
        }

        Quaternion from = modelRoot.rotation;
        float elapsed = 0f;
        while (elapsed < seconds)
        {
            elapsed += Time.deltaTime;
            float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / seconds));
            modelRoot.rotation = Quaternion.Slerp(from, facing, u);
            yield return null;
        }

        modelRoot.rotation = facing;
        faceRoutine = null;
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
        if (hitDelayRoutine != null)
        {
            StopCoroutine(hitDelayRoutine);
            hitDelayRoutine = null;
        }

        float delay = animationSettings != null ? animationSettings.hitDelaySeconds : 0f;
        if (delay > 0f && isActiveAndEnabled)
        {
            hitDelayRoutine = StartCoroutine(PlayHitAfterDelay(delay));
            return;
        }

        animationDriver?.PlayHit();
    }

    private IEnumerator PlayHitAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        animationDriver?.PlayHit();
        hitDelayRoutine = null;
    }

    public void PlayKick()
    {
        animationDriver?.PlayKick();
    }

    public void PlayThrow()
    {
        animationDriver?.PlayThrow();
    }

    public void PlayGrapple()
    {
        animationDriver?.PlayGrapple();
    }

    public void PlayMelee()
    {
        animationDriver?.PlayMelee();
    }

    public Vector3 GetMuzzleWorld()
    {
        if (muzzle != null)
        {
            return muzzle.position;
        }

        return transform.position + Vector3.up * 2.295f + modelRoot.forward * 0.765f;
    }

    public Unit GetUnit()
    {
        return unit;
    }

    private IEnumerator SlideRoutine(Vector3 targetPos, float delay)
    {
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        FaceWorld(targetPos);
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

    private IEnumerator FallAndDestroy(Vector3Int voidPos)
    {
        float delay = PeekImpactDelayOverride();
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        Vector3 voidWorld = gridCoordinateSystem.GridToWorld(voidPos);
        Vector3 slideTarget = new Vector3(voidWorld.x, transform.position.y, voidWorld.z);
        FaceWorld(slideTarget);
        const float slideSpeed = 8f;
        while ((transform.position - slideTarget).sqrMagnitude > 0.0001f)
        {
            transform.position = Vector3.MoveTowards(transform.position, slideTarget, slideSpeed * Time.deltaTime);
            yield return null;
        }

        transform.position = slideTarget;
        animationDriver?.PlayDeath();

        Vector3 start = transform.position;
        Vector3 end = start + Vector3.down * 3.5f;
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
        float delay = RagdollDelaySeconds;
        if (hasImpactDelayOverride)
        {
            delay = Mathf.Max(delay, impactDelayOverride);
        }

        yield return new WaitForSeconds(delay);
        EnableRagdoll();
        yield return new WaitForSeconds(RagdollSeconds);
        Destroy(gameObject);
    }

    private void EnableRagdoll()
    {
        if (faceRoutine != null)
        {
            StopCoroutine(faceRoutine);
            faceRoutine = null;
        }

        if (animationDriver != null)
        {
            animationDriver.enabled = false;
        }

        Animator animator = GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.enabled = false;
        }

        if (bodyCollider != null)
        {
            bodyCollider.enabled = false;
        }

        if (selectionRing != null)
        {
            selectionRing.SetActive(false);
        }

        if (groundShadow != null)
        {
            groundShadow.SetActive(false);
        }

        healthPips?.Hide();
        stunStars?.Hide();
        EnsureRagdollGround();

        Transform hips = FindBone(modelRoot, "Hips");
        if (hips == null)
        {
            hips = FindBone(modelRoot, "Hip");
        }

        if (hips == null && modelRoot.childCount > 0)
        {
            hips = modelRoot.GetChild(0);
        }

        if (hips == null)
        {
            return;
        }

        Rigidbody hipsBody = BuildRagdoll(hips, null);
        if (hipsBody != null)
        {
            Vector3 shove = Vector3.up * 1.4f;
            if (modelRoot != null)
            {
                shove += -modelRoot.forward * 2.2f;
            }

            hipsBody.AddForce(shove, ForceMode.VelocityChange);
            hipsBody.AddTorque(Random.insideUnitSphere * 2.5f, ForceMode.VelocityChange);
        }
    }

    private static GameObject ragdollGround;

    private static Rigidbody BuildRagdoll(Transform bone, Rigidbody parentBody)
    {
        if (bone == null)
        {
            return parentBody;
        }

        if (ShouldSkipRagdollBone(bone))
        {
            Rigidbody inherited = parentBody;
            for (int i = 0; i < bone.childCount; i++)
            {
                Rigidbody child = BuildRagdoll(bone.GetChild(i), inherited);
                if (inherited == null && child != null)
                {
                    inherited = child;
                }
            }

            return inherited;
        }

        Rigidbody body = bone.GetComponent<Rigidbody>();
        if (body == null)
        {
            body = bone.gameObject.AddComponent<Rigidbody>();
        }

        body.mass = 2.2f;
        body.linearDamping = 0.35f;
        body.angularDamping = 0.6f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        if (bone.GetComponent<Collider>() == null)
        {
            SphereCollider sphere = bone.gameObject.AddComponent<SphereCollider>();
            sphere.radius = RagdollRadius(bone);
        }

        if (parentBody != null && bone.GetComponent<CharacterJoint>() == null)
        {
            CharacterJoint joint = bone.gameObject.AddComponent<CharacterJoint>();
            joint.connectedBody = parentBody;
            joint.enableProjection = true;
            joint.enableCollision = false;
        }

        for (int i = 0; i < bone.childCount; i++)
        {
            BuildRagdoll(bone.GetChild(i), body);
        }

        return body;
    }

    private static bool ShouldSkipRagdollBone(Transform bone)
    {
        if (bone.GetComponent<SkinnedMeshRenderer>() != null ||
            bone.GetComponent<MeshRenderer>() != null)
        {
            return true;
        }

        string name = bone.name;
        return name.IndexOf("Finger", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("Thumb", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("Toe", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("Eye", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("Jaw", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("Hair", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("Breast", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("Twist", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("Prop", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static float RagdollRadius(Transform bone)
    {
        string name = bone.name;
        if (name.IndexOf("Head", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return 0.14f;
        }

        if (name.IndexOf("Hips", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            name.IndexOf("Spine", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return 0.16f;
        }

        return 0.09f;
    }

    private static void EnsureRagdollGround()
    {
        if (ragdollGround != null)
        {
            return;
        }

        ragdollGround = new GameObject("RagdollGround");
        BoxCollider box = ragdollGround.AddComponent<BoxCollider>();
        box.size = new Vector3(400f, 0.2f, 400f);
        ragdollGround.transform.position = new Vector3(0f, -0.1f, 0f);
    }

    private void LateUpdate()
    {
        if (!clearImpactDelayOverride)
        {
            return;
        }

        clearImpactDelayOverride = false;
        hasImpactDelayOverride = false;
        impactDelayOverride = 0f;
    }

    private void ApplyTeamTint()
    {
        if (groundShadow == null || unit == null)
        {
            return;
        }

        MeshRenderer shadowRenderer = groundShadow.GetComponent<MeshRenderer>();
        // Dark enough to read as a contact shadow. The old saturated pastels sat
        // on top of the floor as watercolour blobs instead of grounding the unit.
        Color shadow = unit.Team == Team.Player
            ? new Color(0.1f, 0.16f, 0.26f, 0.55f)
            : new Color(0.24f, 0.09f, 0.11f, 0.55f);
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

        // Flat textured quads rather than cylinder caps: the caps rendered as solid
        // discs, which put a saturated painted blob under every unit.
        groundShadow = CreateGroundDecal(
            "GroundShadow",
            0.02f,
            1.25f,
            PresentationMaterials.UnitShadowTexture());

        selectionRing = CreateGroundDecal(
            "SelectionRing",
            0.035f,
            1.85f,
            PresentationMaterials.UnitRingTexture());
        selectionRing.SetActive(false);

        EnsureCollider();
    }

    private GameObject CreateGroundDecal(string decalName, float height, float size, Texture2D texture)
    {
        GameObject decal = new GameObject(decalName);
        decal.transform.SetParent(transform, false);
        decal.transform.localPosition = new Vector3(0f, height, 0f);
        decal.transform.localScale = new Vector3(size, 1f, size);

        decal.AddComponent<MeshFilter>().sharedMesh = PresentationMaterials.WorldQuad();

        MeshRenderer renderer = decal.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        Material material = PresentationMaterials.CreateUnlit(Color.white, true);
        material.mainTexture = texture;
        if (material.HasProperty("_BaseMap"))
        {
            material.SetTexture("_BaseMap", texture);
        }

        renderer.material = material;
        return decal;
    }

    private void EnsureCollider()
    {
        bodyCollider = GetComponent<CapsuleCollider>();
        if (bodyCollider == null)
        {
            bodyCollider = gameObject.AddComponent<CapsuleCollider>();
        }

        bodyCollider.center = new Vector3(0f, 1.53f, 0f);
        bodyCollider.radius = 0.595f;
        bodyCollider.height = 3.06f;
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
            float scale = 2.89f / height;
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
        renderer.material = PresentationMaterials.CreateStylised(new Color(0.16f, 0.16f, 0.2f, 1f));
        muzzle = new GameObject("Muzzle").transform;
        muzzle.SetParent(weapon.transform, false);
        muzzle.localPosition = new Vector3(0f, 0f, 0.5f);
    }

    private void ApplyHeldWeapon()
    {
        if (muzzle == null || muzzle.parent == null || unit == null || unit.EquippedWeapon == null)
        {
            return;
        }

        if (!unit.EquippedWeapon.IsMelee)
        {
            return;
        }

        Transform weapon = muzzle.parent;
        weapon.localScale = new Vector3(0.05f, 0.05f, 0.55f);
        MeshRenderer renderer = weapon.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.material = PresentationMaterials.CreateStylised(new Color(0.18f, 0.12f, 0.08f, 1f));
        }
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
