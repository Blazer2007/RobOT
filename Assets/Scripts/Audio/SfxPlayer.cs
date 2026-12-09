using UnityEngine;

/// <summary>
/// Toca um efeito sonoro 3D num ponto do mundo (como o AudioSource.PlayClipAtPoint, mas com volume, tom e
/// distância controlados).
/// echo = false (por defeito): sem eco, para sons das personagens e do que elas mexem (passos, alavancas,
/// portas...). echo = true só para os SUSTOS (ScareSound, porta ao longe): o eco faz parecer que há mais
/// alguém no laboratório.
/// </summary>
public static class SfxPlayer
{
    public static void PlayAt(AudioClip clip, Vector3 position, float volume = 1f, float pitch = 1f, float maxDistance = 30f, bool echo = false)
    {
        if (clip == null) return;

        var go = new GameObject($"Sfx ({clip.name})");
        go.transform.position = position;
        var source = go.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = volume;
        source.pitch = pitch;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 2f;
        source.maxDistance = maxDistance;
        source.reverbZoneMix = echo ? 1f : 0f; // 0 = as AudioReverbZone não lhe tocam
        source.Play();
        Object.Destroy(go, clip.length / Mathf.Max(0.05f, Mathf.Abs(pitch)) + 0.1f);
    }
}
