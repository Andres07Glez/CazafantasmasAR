using UnityEngine;

// Utilidades de efectos compartidas (jefe, orbes, oleadas).
public static class Fx
{
    // Explosion de particulas del color dado (reusa el prefab CaptureBurst de la Fase 2).
    public static void Burst(GameObject prefab, Vector3 position, Color color)
    {
        if (prefab == null) return;
        var go = Object.Instantiate(prefab, position, Quaternion.identity);
        foreach (var ps in go.GetComponentsInChildren<ParticleSystem>())
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.white);
            ps.Play();
        }
    }
}
