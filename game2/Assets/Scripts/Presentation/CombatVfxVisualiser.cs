using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CombatVfxVisualiser : MonoBehaviour
{
    private UnitViewRegistry unitViewRegistry;
    private GridCoordinateSystem gridCoordinateSystem;

    public void Initialise(UnitViewRegistry unitViewRegistry, GridCoordinateSystem gridCoordinateSystem)
    {
        this.unitViewRegistry = unitViewRegistry;
        this.gridCoordinateSystem = gridCoordinateSystem;
    }

    // Time between the shoot clip starting and the muzzle flash / tracer leaving
    // the barrel. Keep in sync with DamagePopupVisualiser.ImpactDelaySeconds.
    private const float ShootWindupSeconds = 0.25f;
    private const float TracerSpeed = 26f;
    private const int BurstRounds = 3;
    private const float BurstInterval = 0.08f;
    private static readonly Color TracerColor = new Color(1f, 0.85f, 0.35f, 1f);

    public void HandleAttackResolved(Unit user, AbilityTarget target, AttackResult result)
    {
        StartCoroutine(PlayAttackSequence(user, target, result));
    }

    private IEnumerator PlayAttackSequence(Unit user, AbilityTarget target, AttackResult result)
    {
        UnitView attacker = GetView(user);
        UnitView defenderView = target.Occupant is Unit defender ? GetView(defender) : null;
        Vector3 destination = defenderView != null
            ? defenderView.transform.position + Vector3.up * 1.1f
            : gridCoordinateSystem.GridToWorld(target.GridPos) + Vector3.up * 1.1f;

        if (attacker != null)
        {
            attacker.FaceWorld(destination);
            attacker.PlayShoot();
            yield return new WaitForSeconds(ShootWindupSeconds);
        }

        float firstRoundFlight = 0f;
        if (attacker != null)
        {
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

                if (round == 0)
                {
                    firstRoundFlight = TracerFlightSeconds(muzzleWorld, shotTarget);
                }

                if (round < BurstRounds - 1)
                {
                    yield return new WaitForSeconds(BurstInterval);
                }
            }

            // The loop above already consumed (BurstRounds - 1) intervals; wait
            // out whatever remains of the first round's flight time so the hit
            // reaction lines up with the first impact.
            float alreadyWaited = (BurstRounds - 1) * BurstInterval;
            float remaining = firstRoundFlight - alreadyWaited;
            if (remaining > 0f)
            {
                yield return new WaitForSeconds(remaining);
            }
        }

        if (defenderView != null && !result.Immune)
        {
            defenderView.PlayHit();
        }
    }

    private static float TracerFlightSeconds(Vector3 from, Vector3 to)
    {
        return Mathf.Clamp(Vector3.Distance(from, to) / TracerSpeed, 0.08f, 0.35f);
    }

    public void HandleBlastResolved(Unit source, Vector3Int origin, IReadOnlyList<Vector3Int> tiles)
    {
        UnitView thrower = GetView(source);
        Vector3 target = gridCoordinateSystem.GridToWorld(origin) + Vector3.up * 0.3f;
        if (thrower != null)
        {
            thrower.FaceWorld(target);
            thrower.PlayThrow();
            StartCoroutine(PlayArc(thrower.GetMuzzleWorld(), target, () => PlayExplosion(origin, tiles)));
            return;
        }

        PlayExplosion(origin, tiles);
    }

    public void HandleBarrelDetonated(Unit source, Vector3Int pos)
    {
        PlayExplosion(pos, null);
    }

    public void HandleKnockbackExecuted(Unit source, Unit target, KnockbackResult result)
    {
        UnitView attacker = GetView(source);
        UnitView victim = GetView(target);
        if (attacker != null && victim != null)
        {
            attacker.FaceWorld(victim.transform.position);
            attacker.PlayKick();
        }

        victim?.PlayHit();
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

    private IEnumerator PlayArc(Vector3 from, Vector3 to, System.Action onLand)
    {
        GameObject grenade = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.Destroy(grenade.GetComponent<Collider>());
        grenade.name = "GrenadeProp";
        grenade.transform.localScale = Vector3.one * 0.18f;
        MeshRenderer renderer = grenade.GetComponent<MeshRenderer>();
        renderer.material = PresentationMaterials.CreateLit(new Color(0.2f, 0.35f, 0.18f, 1f));

        const float duration = 0.38f;
        float elapsed = 0f;
        float peak = Mathf.Max(1.2f, Vector3.Distance(from, to) * 0.35f);
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            Vector3 pos = Vector3.Lerp(from, to, t);
            pos.y += Mathf.Sin(t * Mathf.PI) * peak;
            grenade.transform.position = pos;
            yield return null;
        }

        Destroy(grenade);
        onLand?.Invoke();
    }

    private void PlayExplosion(Vector3Int origin, IReadOnlyList<Vector3Int> tiles)
    {
        Vector3 world = gridCoordinateSystem.GridToWorld(origin) + Vector3.up * 0.4f;
        PlayBurst(world, new Color(1f, 0.45f, 0.12f, 1f), 22, 3.2f);
        if (tiles == null)
        {
            return;
        }

        for (int i = 0; i < tiles.Count; i++)
        {
            if (tiles[i] == origin)
            {
                continue;
            }

            Vector3 tileWorld = gridCoordinateSystem.GridToWorld(tiles[i]) + Vector3.up * 0.25f;
            PlayBurst(tileWorld, new Color(1f, 0.6f, 0.2f, 0.8f), 8, 1.6f);
        }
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
