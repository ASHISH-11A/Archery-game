using UnityEngine;

// Creates blood and other hit effects. Nothing to add to the scene
public static class HitEffects
{
    private static Material bloodMaterial;

    // Used when a hit zone has no effect prefab
    public static void Blood(Vector3 point, Vector3 normal, Color color,
                             float size, int amount)
    {
        if (bloodMaterial == null)
            bloodMaterial = new Material(Shader.Find("Sprites/Default"));

        var effect = new GameObject("Blood");
        effect.transform.SetPositionAndRotation(point, Quaternion.LookRotation(normal));

        var particles = effect.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = particles.main;
        main.duration = 0.2f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 4f);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.4f, size);
        main.startColor = color;
        main.gravityModifier = 1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;

        var emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)amount) });

        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 35f;
        shape.radius = 0.03f;

        var drawer = effect.GetComponent<ParticleSystemRenderer>();
        drawer.sharedMaterial = bloodMaterial;
        drawer.renderMode = ParticleSystemRenderMode.Stretch;
        drawer.lengthScale = 2f;

        particles.Play();
    }
}