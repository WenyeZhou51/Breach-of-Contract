using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CombatVfxVisualiser : MonoBehaviour
{
    private UnitViewRegistry unitViewRegistry;
    private GridCoordinateSystem gridCoordinateSystem;
    private GridRegistry gridRegistry;
    private UnitAnimationSettings playerAnimation;
    private UnitAnimationSettings enemyAnimation;
    private ExplosionPresentationSettings explosion;
    private PresentationAudioLibrary audioLibrary;

    // Grenade throw holds chained barrel VFX until the grenade lands.
    private float queuedExplosionHoldSeconds;

    public void Initialise(
        UnitViewRegistry unitViewRegistry,
        GridCoordinateSystem gridCoordinateSystem,
        GridRegistry gridRegistry,
        UnitAnimationSettings playerAnimation,
        UnitAnimationSettings enemyAnimation,
        ExplosionPresentationSettings explosion,
        PresentationAudioLibrary audioLibrary)
    {
        this.unitViewRegistry = unitViewRegistry;
        this.gridCoordinateSystem = gridCoordinateSystem;
        this.gridRegistry = gridRegistry;
        this.playerAnimation = playerAnimation;
        this.enemyAnimation = enemyAnimation;
        this.explosion = explosion != null ? explosion : ExplosionPresentationSettings.CreateDefault();
        this.audioLibrary = audioLibrary;
    }

    // Time between the shoot clip starting and the first round leaving the barrel.
    private const float DefaultShootWindupSeconds = 0.25f;
    private const float DefaultMeleeWindupSeconds = 0.2f;
    private const float TracerSpeed = 26f;
    private const int BurstRounds = 3;
    private const float BurstInterval = 0.08f;
    private static readonly Color TracerColor = new Color(1f, 0.85f, 0.35f, 1f);

    public void HandleAttackResolved(Unit user, AbilityTarget target, AttackResult result)
    {
        if (IsMeleeAttack(user) && target.Occupant is Unit defender)
        {
            ArmImpactDelay(GetView(defender), MeleeWindup(user));
        }

        StartCoroutine(PlayAttackSequence(user, target, result));
    }

    private IEnumerator PlayAttackSequence(Unit user, AbilityTarget target, AttackResult result)
    {
        UnitView attacker = GetView(user);
        UnitView defenderView = target.Occupant is Unit defender ? GetView(defender) : null;
        Vector3 destination = defenderView != null
            ? defenderView.transform.position + Vector3.up * 1.1f
            : gridCoordinateSystem.GridToWorld(target.GridPos) + Vector3.up * 1.1f;

        Coroutine faceVictim = null;
        if (attacker != null)
        {
            attacker.FaceWorld(destination);
            bool melee = IsMeleeAttack(user);
            if (melee)
            {
                attacker.PlayMelee();
            }
            else
            {
                attacker.PlayShoot();
                if (defenderView != null && !result.Immune)
                {
                    faceVictim = defenderView.TurnToWorld(attacker.transform.position, 0.16f);
                }
            }

            float windup = melee ? MeleeWindup(user) : ShootWindup(attacker);
            yield return new WaitForSeconds(windup);
        }

        if (faceVictim != null)
        {
            yield return faceVictim;
        }

        if (defenderView != null && !result.Immune)
        {
            defenderView.PlayHit();
        }

        if (attacker != null && !IsMeleeAttack(user))
        {
            PresentationAudio.Play(this, audioLibrary != null ? audioLibrary.Shoot : null);
            for (int round = 0; round < BurstRounds; round++)
            {
                Vector3 muzzleWorld = attacker.GetMuzzleWorld();
                Vector3 shotTarget = destination;
                if (round > 0)
                {
                    shotTarget += new Vector3(
                        Random.Range(-0.16f, 0.16f),
                        Random.Range(-0.12f, 0.12f),
                        Random.Range(-0.16f, 0.16f));
                }

                PlayBurst(muzzleWorld, TracerColor, 4, 1.4f);
                StartCoroutine(PlayTracer(muzzleWorld, shotTarget, TracerColor));

                if (round < BurstRounds - 1)
                {
                    yield return new WaitForSeconds(BurstInterval);
                }
            }
        }
    }

    private static float TracerFlightSeconds(Vector3 from, Vector3 to)
    {
        return Mathf.Clamp(Vector3.Distance(from, to) / TracerSpeed, 0.08f, 0.35f);
    }

    public void HandleBlastResolved(Unit source, Vector3Int origin, IReadOnlyList<Vector3Int> tiles)
    {
        UnitView thrower = GetView(source);
        UnitAnimationSettings settings = SettingsFor(source);
        float windup = thrower != null ? ThrowWindup(settings) : 0f;
        float arc = thrower != null ? ThrowArc(settings) : 0f;
        queuedExplosionHoldSeconds = windup + arc;
        ArmImpactDelay(tiles, queuedExplosionHoldSeconds + FeedbackDelay());

        Vector3 target = gridCoordinateSystem.GridToWorld(origin) + Vector3.up * 0.3f;
        if (thrower != null)
        {
            thrower.FaceWorld(target);
            thrower.PlayThrow();
            StartCoroutine(PlayThrowSequence(thrower, target, origin, tiles, windup, arc));
            return;
        }

        queuedExplosionHoldSeconds = 0f;
        StartCoroutine(PlayExplosionSequence(origin, tiles));
    }

    public void HandleBarrelDetonated(Unit source, Vector3Int pos, IReadOnlyList<Vector3Int> tiles)
    {
        float hold = queuedExplosionHoldSeconds;
        ArmImpactDelay(tiles, hold + FeedbackDelay());
        StartCoroutine(PlayHeldExplosion(pos, tiles, hold));
    }

    public void HandleKnockbackExecuted(Unit source, Unit target, KnockbackResult result)
    {
        float windup = KickWindup(SettingsFor(source));
        UnitView victim = GetView(target);
        ArmImpactDelay(victim, windup);
        StartCoroutine(PlayKickSequence(source, target, windup));
    }

    public void HandlePullExecuted(Unit source, Unit target, PullResult result)
    {
        float windup = GrappleWindup(SettingsFor(source));
        UnitView victim = GetView(target);
        ArmImpactDelay(victim, windup);
        StartCoroutine(PlayGrappleSequence(source, target, windup));
    }

    public void HandleExtraTurnGranted(Unit unit)
    {
        UnitView view = GetView(unit);
        Vector3 world = view != null
            ? view.transform.position + Vector3.up * 1.2f
            : gridCoordinateSystem.GridToWorld(unit.GridPos) + Vector3.up * 1.2f;
        PlayBurst(world, new Color(0.45f, 0.95f, 1f, 1f), 18, 4.2f);
        PlayBurst(world, new Color(0.85f, 0.7f, 1f, 0.9f), 10, 2.6f);
    }

    public void HandleStunApplied(Unit source, Unit victim)
    {
        if (victim == null)
        {
            return;
        }

        UnitView thrower = GetView(source);
        UnitView victimView = GetView(victim);
        UnitAnimationSettings settings = SettingsFor(source);
        float windup = thrower != null ? ThrowWindup(settings) : 0f;
        float arc = thrower != null ? ThrowArc(settings) : 0f;
        ArmImpactDelay(victimView, windup + arc);

        Vector3 target = victimView != null
            ? victimView.transform.position + Vector3.up * 1.1f
            : gridCoordinateSystem.GridToWorld(victim.GridPos) + Vector3.up * 1.1f;

        if (thrower != null)
        {
            thrower.FaceWorld(target);
            thrower.PlayThrow();
            StartCoroutine(PlayFlashbangSequence(thrower, target, windup, arc));
            return;
        }

        StartCoroutine(PlayFlashbangFlash(target));
    }

    public void HandleTileEffectApplied(
        Unit source,
        Vector3Int origin,
        IReadOnlyList<Vector3Int> tiles,
        TileEffectDefinition effect)
    {
        UnitView thrower = GetView(source);
        UnitAnimationSettings settings = SettingsFor(source);
        float windup = thrower != null ? ThrowWindup(settings) : 0f;
        float arc = thrower != null ? ThrowArc(settings) : 0f;
        Vector3 target = gridCoordinateSystem.GridToWorld(origin) + Vector3.up * 0.3f;
        bool burning = effect != null && effect.AppliesBurning;
        if (thrower != null)
        {
            thrower.FaceWorld(target);
            thrower.PlayThrow();
            StartCoroutine(PlayTileEffectThrow(thrower, target, origin, tiles, windup, arc, burning, effect));
            return;
        }

        StartCoroutine(PlayTileEffectBurst(origin, tiles, burning, effect));
    }

    public void HandleShockwaveResolved(Unit source, Vector3Int origin, IReadOnlyList<Vector3Int> tiles)
    {
        UnitView thrower = GetView(source);
        UnitAnimationSettings settings = SettingsFor(source);
        float windup = thrower != null ? ThrowWindup(settings) : 0f;
        float arc = thrower != null ? ThrowArc(settings) : 0f;
        ArmImpactDelay(tiles, windup + arc);
        Vector3 target = gridCoordinateSystem.GridToWorld(origin) + Vector3.up * 0.3f;
        if (thrower != null)
        {
            thrower.FaceWorld(target);
            thrower.PlayThrow();
            StartCoroutine(PlayShockThrow(thrower, target, origin, tiles, windup, arc));
            return;
        }

        StartCoroutine(PlayShockBurst(origin, tiles));
    }

    public void HandleControlApplied(Unit source, Unit victim)
    {
        if (victim == null)
        {
            return;
        }

        UnitView caster = GetView(source);
        UnitView victimView = GetView(victim);
        Vector3 world = victimView != null
            ? victimView.transform.position + Vector3.up * 1.2f
            : gridCoordinateSystem.GridToWorld(victim.GridPos) + Vector3.up * 1.2f;
        if (caster != null && victimView != null)
        {
            caster.FaceWorld(victimView.transform.position);
        }

        PlayBurst(world, new Color(0.72f, 0.35f, 1f, 1f), 22, 4.6f);
        PlayBurst(world, new Color(0.45f, 0.85f, 1f, 0.9f), 12, 2.8f);
        StartCoroutine(PlayPsionicRing(world));
    }

    public void HandleTemporaryArmorApplied(Unit unit, int amount)
    {
        if (unit == null)
        {
            return;
        }

        UnitView view = GetView(unit);
        Vector3 world = view != null
            ? view.transform.position + Vector3.up * 1.1f
            : gridCoordinateSystem.GridToWorld(unit.GridPos) + Vector3.up * 1.1f;
        PlayBurst(world, new Color(0.75f, 0.82f, 1f, 1f), 16, 3.4f);
        StartCoroutine(PlayArmorFlash(world));
    }

    public void HandleUnitsSwapped(Unit a, Vector3Int fromA, Unit b, Vector3Int fromB)
    {
        UnitView attacker = GetView(a);
        UnitView other = GetView(b);
        if (attacker != null && other != null)
        {
            attacker.FaceWorld(other.transform.position);
            attacker.PlayShoot();
        }
    }

    private static bool IsMeleeAttack(Unit user)
    {
        return user != null && user.EquippedWeapon != null && user.EquippedWeapon.IsMelee;
    }

    private UnitAnimationSettings SettingsFor(Unit unit)
    {
        if (unit != null && unit.Team == Team.Enemy)
        {
            return enemyAnimation;
        }

        return playerAnimation;
    }

    private float ShootWindup(UnitView attacker)
    {
        if (attacker != null && attacker.AnimationSettings != null)
        {
            return attacker.AnimationSettings.shootWindupSeconds;
        }

        return DefaultShootWindupSeconds;
    }

    private float MeleeWindup(Unit user)
    {
        UnitAnimationSettings settings = SettingsFor(user);
        return settings != null ? settings.meleeWindupSeconds : DefaultMeleeWindupSeconds;
    }

    private static float KickWindup(UnitAnimationSettings settings)
    {
        return settings != null ? settings.kickWindupSeconds : 0.2f;
    }

    private static float GrappleWindup(UnitAnimationSettings settings)
    {
        return settings != null ? settings.grappleWindupSeconds : 0.2f;
    }

    private static float ThrowWindup(UnitAnimationSettings settings)
    {
        return settings != null ? settings.throwWindupSeconds : 0.2f;
    }

    private static float ThrowArc(UnitAnimationSettings settings)
    {
        return settings != null ? settings.throwArcSeconds : 0.38f;
    }

    private float FeedbackDelay()
    {
        return explosion != null ? explosion.feedbackDelaySeconds : 0.4f;
    }

    private float FlashSeconds()
    {
        return explosion != null ? explosion.flashSeconds : 0.22f;
    }

    private float SmokeSeconds()
    {
        return explosion != null ? explosion.smokeSeconds : 0.75f;
    }

    private void ArmImpactDelay(UnitView view, float delay)
    {
        view?.SetImpactDelayOverride(delay);
    }

    private void ArmImpactDelay(IReadOnlyList<Vector3Int> tiles, float delay)
    {
        if (tiles == null || gridRegistry == null)
        {
            return;
        }

        for (int i = 0; i < tiles.Count; i++)
        {
            if (gridRegistry.GetOccupant(tiles[i]) is Unit unit)
            {
                ArmImpactDelay(GetView(unit), delay);
            }
        }
    }

    private IEnumerator PlayKickSequence(Unit source, Unit target, float windup)
    {
        UnitView attacker = GetView(source);
        UnitView victim = GetView(target);
        if (attacker != null && victim != null)
        {
            attacker.FaceWorld(victim.transform.position);
            attacker.PlayKick();
        }

        if (windup > 0f)
        {
            yield return new WaitForSeconds(windup);
        }

        PresentationAudio.Play(this, audioLibrary != null ? audioLibrary.Kick : null);
        victim?.PlayHit();
    }

    private IEnumerator PlayGrappleSequence(Unit source, Unit target, float windup)
    {
        UnitView attacker = GetView(source);
        UnitView victim = GetView(target);
        if (attacker != null && victim != null)
        {
            attacker.FaceWorld(victim.transform.position);
            attacker.PlayGrapple();
        }

        if (windup > 0f)
        {
            yield return new WaitForSeconds(windup);
        }

        // The yanked unit slides; never play Hit on the grappler (or any player unit).
        if (victim != null && target != null && target.Team != Team.Player)
        {
            victim.PlayHit();
        }
    }

    private IEnumerator PlayThrowSequence(
        UnitView thrower,
        Vector3 target,
        Vector3Int origin,
        IReadOnlyList<Vector3Int> tiles,
        float windup,
        float arc)
    {
        if (windup > 0f)
        {
            yield return new WaitForSeconds(windup);
        }

        yield return PlayArc(
            thrower.GetMuzzleWorld(),
            target,
            arc,
            new Color(0.2f, 0.35f, 0.18f, 1f),
            0.18f,
            "GrenadeProp");
        queuedExplosionHoldSeconds = 0f;
        yield return PlayExplosionSequence(origin, tiles);
    }

    private IEnumerator PlayTileEffectThrow(
        UnitView thrower,
        Vector3 target,
        Vector3Int origin,
        IReadOnlyList<Vector3Int> tiles,
        float windup,
        float arc,
        bool burning,
        TileEffectDefinition effect)
    {
        if (windup > 0f)
        {
            yield return new WaitForSeconds(windup);
        }

        Color propColor = burning
            ? new Color(0.85f, 0.22f, 0.06f, 1f)
            : new Color(0.42f, 0.42f, 0.45f, 1f);
        yield return PlayArc(thrower.GetMuzzleWorld(), target, arc, propColor, 0.16f, burning ? "FireGrenadeProp" : "SmokeProp");
        yield return PlayTileEffectBurst(origin, tiles, burning, effect);
    }

    private IEnumerator PlayShockThrow(
        UnitView thrower,
        Vector3 target,
        Vector3Int origin,
        IReadOnlyList<Vector3Int> tiles,
        float windup,
        float arc)
    {
        if (windup > 0f)
        {
            yield return new WaitForSeconds(windup);
        }

        yield return PlayArc(
            thrower.GetMuzzleWorld(),
            target,
            arc,
            new Color(0.45f, 0.85f, 1f, 1f),
            0.15f,
            "ShockGrenadeProp");
        yield return PlayShockBurst(origin, tiles);
    }

    private IEnumerator PlayTileEffectBurst(
        Vector3Int origin,
        IReadOnlyList<Vector3Int> tiles,
        bool burning,
        TileEffectDefinition effect)
    {
        Vector3 world = gridCoordinateSystem.GridToWorld(origin) + Vector3.up * 0.4f;
        PresentationAudio.Play(this, audioLibrary != null ? audioLibrary.Explode : null);
        Color burst = burning
            ? new Color(1f, 0.38f, 0.06f, 1f)
            : new Color(0.62f, 0.62f, 0.65f, 1f);
        if (effect != null && effect.OverlayColor.a > 0f)
        {
            burst = effect.OverlayColor;
            burst.a = 1f;
        }

        PlayBurst(world, burst, burning ? 26 : 18, burning ? 4.4f : 2.2f);
        if (tiles != null)
        {
            for (int i = 0; i < tiles.Count; i++)
            {
                Vector3 tileWorld = gridCoordinateSystem.GridToWorld(tiles[i]) + Vector3.up * 0.28f;
                if (burning)
                {
                    PlayBurst(tileWorld, new Color(1f, 0.45f, 0.1f, 0.9f), 10, 2.6f);
                }
                else
                {
                    PlaySmoke(tileWorld, 0.85f);
                }
            }
        }

        yield return null;
    }

    private IEnumerator PlayShockBurst(Vector3Int origin, IReadOnlyList<Vector3Int> tiles)
    {
        Vector3 world = gridCoordinateSystem.GridToWorld(origin) + Vector3.up * 0.4f;
        PresentationAudio.Play(this, audioLibrary != null ? audioLibrary.Explode : null);
        PlayBurst(world, new Color(0.55f, 0.9f, 1f, 1f), 24, 5f);
        PlayBurst(world, new Color(0.85f, 0.95f, 1f, 0.9f), 12, 3.2f);
        if (tiles != null)
        {
            for (int i = 0; i < tiles.Count; i++)
            {
                Vector3 tileWorld = gridCoordinateSystem.GridToWorld(tiles[i]) + Vector3.up * 0.35f;
                PlayBurst(tileWorld, new Color(0.4f, 0.8f, 1f, 0.85f), 8, 2.8f);
            }
        }

        yield return PlayShockRing(world);
    }

    private IEnumerator PlayShockRing(Vector3 world)
    {
        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.Destroy(ring.GetComponent<Collider>());
        ring.name = "ShockRing";
        ring.transform.position = world;
        ring.transform.localScale = new Vector3(0.25f, 0.02f, 0.25f);
        MeshRenderer renderer = ring.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        Color ringColor = new Color(0.45f, 0.9f, 1f, 0.85f);
        renderer.material = PresentationMaterials.CreateUnlit(ringColor, true);

        float duration = 0.28f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float scale = Mathf.Lerp(0.3f, 2.8f, 1f - (1f - t) * (1f - t));
            ring.transform.localScale = new Vector3(scale, 0.02f, scale);
            Color fade = ringColor;
            fade.a = (1f - t) * 0.8f;
            renderer.material.color = fade;
            if (renderer.material.HasProperty("_BaseColor"))
            {
                renderer.material.SetColor("_BaseColor", fade);
            }

            yield return null;
        }

        Destroy(ring);
    }

    private IEnumerator PlayPsionicRing(Vector3 world)
    {
        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.Destroy(ring.GetComponent<Collider>());
        ring.name = "PsionicRing";
        ring.transform.position = world;
        MeshRenderer renderer = ring.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        Color ringColor = new Color(0.7f, 0.4f, 1f, 0.85f);
        renderer.material = PresentationMaterials.CreateUnlit(ringColor, true);

        float duration = 0.32f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float scale = Mathf.Lerp(0.2f, 2.2f, 1f - (1f - t) * (1f - t));
            ring.transform.localScale = new Vector3(scale, 0.025f, scale);
            Color fade = ringColor;
            fade.a = (1f - t) * 0.8f;
            renderer.material.color = fade;
            if (renderer.material.HasProperty("_BaseColor"))
            {
                renderer.material.SetColor("_BaseColor", fade);
            }

            yield return null;
        }

        Destroy(ring);
    }

    private IEnumerator PlayArmorFlash(Vector3 world)
    {
        GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.Destroy(flash.GetComponent<Collider>());
        flash.name = "ArmorFlash";
        flash.transform.position = world;
        flash.transform.localScale = Vector3.one * 0.4f;
        MeshRenderer renderer = flash.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        Color flashColor = new Color(0.75f, 0.85f, 1f, 0.7f);
        renderer.material = PresentationMaterials.CreateUnlit(flashColor, true);

        float duration = 0.28f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            flash.transform.localScale = Vector3.one * Mathf.Lerp(0.4f, 1.8f, 1f - (1f - t) * (1f - t));
            Color fade = flashColor;
            fade.a = (1f - t) * 0.65f;
            renderer.material.color = fade;
            if (renderer.material.HasProperty("_BaseColor"))
            {
                renderer.material.SetColor("_BaseColor", fade);
            }

            yield return null;
        }

        Destroy(flash);
    }

    private IEnumerator PlayFlashbangSequence(UnitView thrower, Vector3 target, float windup, float arc)
    {
        if (windup > 0f)
        {
            yield return new WaitForSeconds(windup);
        }

        yield return PlayArc(
            thrower.GetMuzzleWorld(),
            target,
            arc,
            new Color(0.82f, 0.8f, 0.72f, 1f),
            0.14f,
            "FlashbangProp");
        yield return PlayFlashbangFlash(target);
    }

    private IEnumerator PlayHeldExplosion(Vector3Int pos, IReadOnlyList<Vector3Int> tiles, float hold)
    {
        if (hold > 0f)
        {
            yield return new WaitForSeconds(hold);
        }

        yield return PlayExplosionSequence(pos, tiles);
    }

    private UnitView GetView(Unit unit)
    {
        return unit == null || unitViewRegistry == null ? null : unitViewRegistry.GetUnitView(unit);
    }

    private IEnumerator PlayTracer(Vector3 from, Vector3 to, Color color)
    {
        GameObject tracer = new GameObject("Tracer");
        tracer.transform.position = from;

        TrailRenderer trail = tracer.AddComponent<TrailRenderer>();
        trail.time = 0.14f;
        trail.startWidth = 0.075f;
        trail.endWidth = 0f;
        trail.minVertexDistance = 0.04f;
        trail.numCapVertices = 2;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows = false;
        trail.material = PresentationMaterials.CreateFromShader("Breach/TracerTrail", color);
        trail.startColor = color;
        trail.endColor = new Color(color.r, color.g, color.b, 0f);

        // Small bright head so the round itself reads, not just the streak.
        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(head.GetComponent<Collider>());
        head.name = "TracerHead";
        head.transform.SetParent(tracer.transform, false);
        head.transform.localScale = Vector3.one * 0.06f;
        MeshRenderer headRenderer = head.GetComponent<MeshRenderer>();
        headRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        headRenderer.receiveShadows = false;
        headRenderer.material = PresentationMaterials.CreateUnlit(new Color(1f, 0.97f, 0.8f, 1f), false);

        float duration = TracerFlightSeconds(from, to);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            tracer.transform.position = Vector3.Lerp(from, to, t);
            yield return null;
        }

        PlaySparks(to, color);
        head.SetActive(false);
        Destroy(tracer, trail.time);
    }

    private IEnumerator PlayArc(
        Vector3 from,
        Vector3 to,
        float duration,
        Color color,
        float scale,
        string propName)
    {
        GameObject prop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.Destroy(prop.GetComponent<Collider>());
        prop.name = propName;
        prop.transform.localScale = Vector3.one * scale;
        MeshRenderer renderer = prop.GetComponent<MeshRenderer>();
        renderer.material = PresentationMaterials.CreateLit(color);

        duration = Mathf.Max(0.1f, duration);
        float elapsed = 0f;
        float peak = Mathf.Max(1.2f, Vector3.Distance(from, to) * 0.35f);
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            Vector3 pos = Vector3.Lerp(from, to, t);
            pos.y += Mathf.Sin(t * Mathf.PI) * peak;
            prop.transform.position = pos;
            yield return null;
        }

        Destroy(prop);
    }

    private IEnumerator PlayFlashbangFlash(Vector3 world)
    {
        PresentationAudio.Play(this, audioLibrary != null ? audioLibrary.Explode : null);
        PlayBurst(world, new Color(1f, 0.97f, 0.75f, 1f), 22, 5.2f);
        PlayBurst(world, new Color(0.85f, 0.95f, 1f, 0.95f), 14, 3.4f);

        GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.Destroy(flash.GetComponent<Collider>());
        flash.name = "FlashbangFlash";
        flash.transform.position = world;
        flash.transform.localScale = Vector3.one * 0.28f;
        MeshRenderer renderer = flash.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        Color flashColor = new Color(1f, 0.96f, 0.72f, 0.95f);
        renderer.material = PresentationMaterials.CreateUnlit(flashColor, true);

        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.Destroy(ring.GetComponent<Collider>());
        ring.name = "FlashbangRing";
        ring.transform.position = world;
        ring.transform.localScale = new Vector3(0.2f, 0.02f, 0.2f);
        MeshRenderer ringRenderer = ring.GetComponent<MeshRenderer>();
        ringRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ringRenderer.receiveShadows = false;
        Color ringColor = new Color(1f, 0.92f, 0.45f, 0.85f);
        ringRenderer.material = PresentationMaterials.CreateUnlit(ringColor, true);

        float duration = 0.28f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float ease = 1f - (1f - t) * (1f - t);
            flash.transform.localScale = Vector3.one * Mathf.Lerp(0.28f, 2.1f, ease);
            Color color = flashColor;
            color.a = (1f - t) * 0.92f;
            renderer.material.color = color;
            if (renderer.material.HasProperty("_BaseColor"))
            {
                renderer.material.SetColor("_BaseColor", color);
            }

            float ringScale = Mathf.Lerp(0.25f, 2.6f, ease);
            ring.transform.localScale = new Vector3(ringScale, 0.02f, ringScale);
            Color fadeRing = ringColor;
            fadeRing.a = (1f - t) * 0.75f;
            ringRenderer.material.color = fadeRing;
            if (ringRenderer.material.HasProperty("_BaseColor"))
            {
                ringRenderer.material.SetColor("_BaseColor", fadeRing);
            }

            yield return null;
        }

        Destroy(flash);
        Destroy(ring);
    }

    private IEnumerator PlayExplosionSequence(Vector3Int origin, IReadOnlyList<Vector3Int> tiles)
    {
        Vector3 world = gridCoordinateSystem.GridToWorld(origin) + Vector3.up * 0.45f;
        PresentationAudio.Play(this, audioLibrary != null ? audioLibrary.Explode : null);
        StartCoroutine(PlayExplosionFlash(world));
        if (tiles != null)
        {
            for (int i = 0; i < tiles.Count; i++)
            {
                if (tiles[i] == origin)
                {
                    continue;
                }

                Vector3 tileWorld = gridCoordinateSystem.GridToWorld(tiles[i]) + Vector3.up * 0.3f;
                PlayBurst(tileWorld, new Color(1f, 0.4f, 0.1f, 0.85f), 10, 2.4f);
            }
        }

        yield return new WaitForSeconds(FlashSeconds() * 0.45f);
        PlaySmoke(world);
        if (tiles != null)
        {
            for (int i = 0; i < tiles.Count; i++)
            {
                if (tiles[i] == origin)
                {
                    continue;
                }

                PlaySmoke(gridCoordinateSystem.GridToWorld(tiles[i]) + Vector3.up * 0.28f, 0.55f);
            }
        }
    }

    private IEnumerator PlayExplosionFlash(Vector3 world)
    {
        PlayBurst(world, new Color(1f, 0.32f, 0.06f, 1f), 28, 4.2f);
        PlayBurst(world, new Color(1f, 0.55f, 0.15f, 1f), 14, 2.6f);

        GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.Destroy(flash.GetComponent<Collider>());
        flash.name = "ExplosionFlash";
        flash.transform.position = world;
        flash.transform.localScale = Vector3.one * 0.35f;
        MeshRenderer renderer = flash.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        Color flashColor = new Color(1f, 0.38f, 0.08f, 0.95f);
        renderer.material = PresentationMaterials.CreateUnlit(flashColor, true);

        float duration = FlashSeconds();
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float scale = Mathf.Lerp(0.35f, 2.4f, 1f - (1f - t) * (1f - t));
            flash.transform.localScale = Vector3.one * scale;
            Color color = flashColor;
            color.a = (1f - t) * 0.9f;
            renderer.material.color = color;
            if (renderer.material.HasProperty("_BaseColor"))
            {
                renderer.material.SetColor("_BaseColor", color);
            }

            yield return null;
        }

        Destroy(flash);
    }

    private void PlaySmoke(Vector3 world, float scale = 1f)
    {
        GameObject smoke = new GameObject("ExplosionSmoke");
        smoke.transform.position = world;
        ParticleSystem particles = smoke.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particles.main;
        float life = SmokeSeconds() * scale;
        main.duration = life;
        main.loop = false;
        main.startLifetime = life;
        main.startSpeed = 0.85f * scale;
        main.startSize = 0.55f * scale;
        main.startColor = new Color(0.42f, 0.4f, 0.38f, 0.72f);
        main.maxParticles = 22;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = -0.15f;
        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.28f * scale;
        ParticleSystem.ColorOverLifetimeModule colorOver = particles.colorOverLifetime;
        colorOver.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.55f, 0.5f, 0.46f), 0f),
                new GradientColorKey(new Color(0.32f, 0.31f, 0.3f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.7f, 0f),
                new GradientAlphaKey(0.45f, 0.4f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOver.color = gradient;
        ParticleSystem.SizeOverLifetimeModule sizeOver = particles.sizeOverLifetime;
        sizeOver.enabled = true;
        sizeOver.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.85f, 1f, 1.7f));
        ParticleSystemRenderer particleRenderer = smoke.GetComponent<ParticleSystemRenderer>();
        particleRenderer.material = PresentationMaterials.CreateParticle(new Color(0.4f, 0.38f, 0.36f, 0.7f));
        particles.Play();
        Destroy(smoke, life + 0.2f);
    }

    private void PlaySparks(Vector3 world, Color color)
    {
        PlayBurst(world, color, 10, 2.2f);
    }

    private void PlayBurst(Vector3 world, Color color, int count, float speed)
    {
        GameObject burst = new GameObject("VfxBurst");
        burst.transform.position = world;
        ParticleSystem particles = burst.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particles.main;
        main.duration = 0.35f;
        main.loop = false;
        main.startLifetime = 0.35f;
        main.startSpeed = speed;
        main.startSize = 0.12f;
        main.startColor = color;
        main.maxParticles = count;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.12f;
        ParticleSystemRenderer particleRenderer = burst.GetComponent<ParticleSystemRenderer>();
        particleRenderer.material = PresentationMaterials.CreateParticle(color);
        particles.Play();
        Destroy(burst, 0.8f);
    }
}
