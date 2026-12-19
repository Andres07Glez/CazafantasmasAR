using UnityEngine;

// Sonidos generados por codigo (no hace falta ningun archivo de audio todavia).
// Mas adelante se pueden reemplazar por sonidos reales sin tocar el resto del juego.
public static class Sfx
{
    const int Rate = 22050;
    static AudioClip hum, capture, overheat, pop, ghostLoop, portalOpen;

    public static AudioClip Hum => hum != null ? hum : (hum = MakeHum());
    public static AudioClip Capture => capture != null ? capture : (capture = MakeCapture());
    public static AudioClip Overheat => overheat != null ? overheat : (overheat = MakeOverheat());
    public static AudioClip Pop => pop != null ? pop : (pop = MakePop());
    public static AudioClip GhostLoop => ghostLoop != null ? ghostLoop : (ghostLoop = MakeGhostLoop());
    public static AudioClip PortalOpen => portalOpen != null ? portalOpen : (portalOpen = MakePortalOpen());

    // pitch distinto de 1 (ej. el sonido de captura sube con el combo) usa una fuente propia.
    public static void PlayAt(AudioClip clip, Vector3 position, float volume = 1f, float pitch = 1f)
    {
        if (clip == null) return;
        if (Mathf.Approximately(pitch, 1f))
        {
            AudioSource.PlayClipAtPoint(clip, position, volume);
            return;
        }
        var go = new GameObject("Sfx");
        go.transform.position = position;
        var s = go.AddComponent<AudioSource>();
        s.clip = clip;
        s.volume = volume;
        s.pitch = pitch;
        s.spatialBlend = 1f;
        s.Play();
        Object.Destroy(go, clip.length / pitch + 0.1f);
    }

    static AudioClip clink;
    public static AudioClip Clink => clink != null ? clink : (clink = MakeClink());

    // "Tin": el haz rebota en un orbe.
    static AudioClip MakeClink()
    {
        int n = (int)(Rate * 0.16f);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float env = Mathf.Exp(-28f * t);
            d[i] = (Mathf.Sin(2f * Mathf.PI * 1800f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 2750f * t) * 0.3f) * env * 0.7f;
        }
        return Make("Clink", d);
    }

    static AudioClip hit, warn, gameOver;
    public static AudioClip Hit => hit != null ? hit : (hit = MakeHit());
    public static AudioClip Warn => warn != null ? warn : (warn = MakeWarn());
    public static AudioClip GameOver => gameOver != null ? gameOver : (gameOver = MakeGameOver());

    // Golpe: porrazo grave con ruido que cae rapido.
    static AudioClip MakeHit()
    {
        int n = (int)(Rate * 0.45f);
        var d = new float[n];
        var rng = new System.Random(3);
        float phase = 0f, lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float k = i / (float)n;
            phase += 2f * Mathf.PI * Mathf.Lerp(260f, 80f, k) / Rate;
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (white - lp) * 0.25f;
            float env = Mathf.Exp(-6f * k);
            d[i] = Mathf.Clamp((Mathf.Sin(phase) * 0.7f + lp * 0.6f) * env, -1f, 1f);
        }
        return Make("Hit", d);
    }

    // Aviso de ataque: sirena corta que oscila.
    static AudioClip MakeWarn()
    {
        int n = (int)(Rate * 0.5f);
        var d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float k = i / (float)n;
            float f = 480f + 140f * Mathf.Sin(2f * Mathf.PI * 7f * t);
            phase += 2f * Mathf.PI * f / Rate;
            float env = Mathf.Min(1f, k * 12f) * (1f - k);
            d[i] = (Mathf.Sin(phase) * 0.6f + Mathf.Sin(phase * 2f) * 0.2f) * env * 0.55f;
        }
        return Make("Warn", d);
    }

    // Derrota: tres notas que bajan.
    static AudioClip MakeGameOver()
    {
        float[] notes = { 392f, 330f, 262f };
        float noteLen = 0.32f;
        int per = (int)(Rate * noteLen);
        var d = new float[per * notes.Length];
        float phase = 0f;
        for (int n = 0; n < notes.Length; n++)
        {
            for (int i = 0; i < per; i++)
            {
                float k = i / (float)per;
                phase += 2f * Mathf.PI * notes[n] * (1f + 0.01f * Mathf.Sin(i * 0.002f)) / Rate;
                float env = Mathf.Min(1f, i / (Rate * 0.01f)) * Mathf.Exp(-2.5f * k);
                d[n * per + i] = (Mathf.Sin(phase) * 0.6f + Mathf.Sin(phase * 2f) * 0.2f) * env * 0.7f;
            }
        }
        return Make("GameOver", d);
    }

    // ===================== Fase 6: oleadas, power-ups y jefe =====================
    static AudioClip chime, orbSpawn, flashBang, shieldUp, shieldBreak, powerUp, waveStart, waveClear, victory, roar;
    public static AudioClip Chime => chime != null ? chime : (chime = MakeChime());
    public static AudioClip OrbSpawn => orbSpawn != null ? orbSpawn : (orbSpawn = MakeOrbSpawn());
    public static AudioClip FlashBang => flashBang != null ? flashBang : (flashBang = MakeFlashBang());
    public static AudioClip ShieldUp => shieldUp != null ? shieldUp : (shieldUp = MakeShieldUp());
    public static AudioClip ShieldBreak => shieldBreak != null ? shieldBreak : (shieldBreak = MakeShieldBreak());
    public static AudioClip PowerUp => powerUp != null ? powerUp : (powerUp = MakePowerUp());
    public static AudioClip WaveStart => waveStart != null ? waveStart : (waveStart = MakeWaveStart());
    public static AudioClip WaveClear => waveClear != null ? waveClear : (waveClear = MakeWaveClear());
    public static AudioClip Victory => victory != null ? victory : (victory = MakeVictory());
    public static AudioClip Roar => roar != null ? roar : (roar = MakeRoar());

    // Suma una nota (con armonicos y caida suave) a "d" desde el segundo "startSec".
    static void AddNote(float[] d, float startSec, float freq, float len, float amp, float decay)
    {
        int s = (int)(startSec * Rate);
        int n = (int)(len * Rate);
        float phase = 0f;
        for (int i = 0; i < n && s + i < d.Length; i++)
        {
            float k = i / (float)n;
            phase += 2f * Mathf.PI * freq / Rate;
            float env = Mathf.Min(1f, i / (Rate * 0.008f)) * Mathf.Exp(-decay * k);
            d[s + i] += (Mathf.Sin(phase) * 0.65f + Mathf.Sin(phase * 2f) * 0.25f + Mathf.Sin(phase * 3f) * 0.1f) * env * amp;
        }
    }

    static AudioClip MakeNotes(string name, float seconds, float[] freqs, float step, float noteLen, float amp, float decay)
    {
        var d = new float[(int)(Rate * seconds)];
        for (int i = 0; i < freqs.Length; i++) AddNote(d, i * step, freqs[i], noteLen, amp, decay);
        Limit(d);
        return Make(name, d);
    }

    static void Limit(float[] d)
    {
        for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(d[i], -1f, 1f);
    }

    // Recoger un orbe: tres notas agudas que suben.
    static AudioClip MakeChime()
    {
        return MakeNotes("Chime", 0.6f, new[] { 1047f, 1319f, 1568f }, 0.07f, 0.45f, 0.35f, 5f);
    }

    // Aparece un orbe: destello que sube.
    static AudioClip MakeOrbSpawn()
    {
        int n = (int)(Rate * 0.28f);
        var d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float k = i / (float)n;
            phase += 2f * Mathf.PI * Mathf.Lerp(500f, 1500f, k * k) / Rate;
            float env = Mathf.Sin(Mathf.PI * k);
            d[i] = (Mathf.Sin(phase) * 0.6f + Mathf.Sin(phase * 2f) * 0.2f) * env * 0.4f * (0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * 30f * t));
        }
        return Make("OrbSpawn", d);
    }

    // Flash: estallido de ruido agudo + barrido que cae.
    static AudioClip MakeFlashBang()
    {
        int n = (int)(Rate * 0.7f);
        var d = new float[n];
        var rng = new System.Random(11);
        float phase = 0f, lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float k = i / (float)n;
            phase += 2f * Mathf.PI * Mathf.Lerp(2600f, 300f, Mathf.Sqrt(k)) / Rate;
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (white - lp) * 0.5f;
            float hp = white - lp;
            float env = Mathf.Min(1f, i / (Rate * 0.003f)) * Mathf.Exp(-5.5f * k);
            d[i] = Mathf.Clamp((Mathf.Sin(phase) * 0.5f + hp * 0.7f) * env, -1f, 1f);
        }
        return Make("FlashBang", d);
    }

    // Escudo activado: barrido que sube con brillo.
    static AudioClip MakeShieldUp()
    {
        int n = (int)(Rate * 0.55f);
        var d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float k = i / (float)n;
            phase += 2f * Mathf.PI * Mathf.Lerp(280f, 1100f, k) / Rate;
            float env = Mathf.Pow(Mathf.Sin(Mathf.PI * k), 0.6f);
            float shimmer = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 22f * t);
            d[i] = (Mathf.Sin(phase) * 0.6f + Mathf.Sin(phase * 2f) * 0.25f) * env * shimmer * 0.5f;
        }
        return Make("ShieldUp", d);
    }

    // Escudo roto: crujido agudo + tono que cae.
    static AudioClip MakeShieldBreak()
    {
        int n = (int)(Rate * 0.5f);
        var d = new float[n];
        var rng = new System.Random(13);
        float phase = 0f, lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float k = i / (float)n;
            phase += 2f * Mathf.PI * Mathf.Lerp(1800f, 300f, k) / Rate;
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (white - lp) * 0.4f;
            float hp = white - lp;
            float env = Mathf.Min(1f, i / (Rate * 0.002f));
            d[i] = Mathf.Clamp(hp * 0.8f * Mathf.Exp(-9f * k) * env + Mathf.Sin(phase) * 0.5f * Mathf.Exp(-6f * k) * env, -1f, 1f);
        }
        return Make("ShieldBreak", d);
    }

    // Super haz: arpegio rapido hacia arriba.
    static AudioClip MakePowerUp()
    {
        return MakeNotes("PowerUp", 0.8f, new[] { 784f, 1047f, 1319f, 1568f, 2093f }, 0.06f, 0.4f, 0.3f, 5f);
    }

    // Empieza una oleada: llamada de corneta (dos notas).
    static AudioClip MakeWaveStart()
    {
        var d = new float[(int)(Rate * 1.2f)];
        AddNote(d, 0f, 330f, 0.45f, 0.45f, 1.5f);
        AddNote(d, 0.4f, 495f, 0.75f, 0.45f, 1.8f);
        Limit(d);
        return Make("WaveStart", d);
    }

    // Oleada superada: arpegio brillante.
    static AudioClip MakeWaveClear()
    {
        return MakeNotes("WaveClear", 0.95f, new[] { 523f, 659f, 784f, 1047f }, 0.11f, 0.5f, 0.35f, 3.5f);
    }

    // Victoria: fanfarria corta y un acorde final.
    static AudioClip MakeVictory()
    {
        var d = new float[(int)(Rate * 2.4f)];
        AddNote(d, 0.00f, 392f, 0.22f, 0.4f, 3f);
        AddNote(d, 0.18f, 523f, 0.22f, 0.4f, 3f);
        AddNote(d, 0.36f, 659f, 0.22f, 0.4f, 3f);
        AddNote(d, 0.54f, 784f, 0.40f, 0.4f, 3f);
        foreach (float f in new[] { 523f, 659f, 784f, 1047f })
            AddNote(d, 0.95f, f, 1.4f, 0.26f, 2f);
        Limit(d);
        return Make("Victory", d);
    }

    // Rugido del jefe: onda cargada de armonicos + ruido. Con el centro en ~230 Hz para que el parlante del telefono lo reproduzca.
    static AudioClip MakeRoar()
    {
        int n = (int)(Rate * 1.0f);
        var d = new float[n];
        var rng = new System.Random(5);
        float phase = 0f, lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float k = i / (float)n;
            float f = Mathf.Lerp(230f, 120f, k) * (1f + 0.04f * Mathf.Sin(2f * Mathf.PI * 9f * t));
            phase += 2f * Mathf.PI * f / Rate;
            float tone = Mathf.Sin(phase) + 0.5f * Mathf.Sin(2f * phase) + 0.33f * Mathf.Sin(3f * phase) + 0.25f * Mathf.Sin(4f * phase);
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (white - lp) * 0.15f;
            float env = Mathf.Min(1f, k * 8f) * Mathf.Pow(1f - k, 0.7f);
            d[i] = Mathf.Clamp((tone * 0.35f + lp * 0.9f) * 1.6f, -1f, 1f) * env * 0.7f;
        }
        return Make("Roar", d);
    }

    // ===================== Fase 7: interfaz =====================
    static AudioClip click;
    public static AudioClip Click => click != null ? click : (click = MakeClick());

    // "Tic" de boton: dos notas muy cortas y brillantes.
    static AudioClip MakeClick()
    {
        var d = new float[(int)(Rate * 0.18f)];
        AddNote(d, 0f, 880f, 0.09f, 0.5f, 6f);
        AddNote(d, 0.045f, 1320f, 0.12f, 0.45f, 7f);
        Limit(d);
        return Make("Click", d);
    }

    static AudioClip Make(string name, float[] data)
    {
        var c = AudioClip.Create(name, data.Length, 1, Rate, false);
        c.SetData(data, 0);
        return c;
    }

    // Zumbido del haz: dura 0.5 s con ciclos enteros para que el bucle no haga "clic".
    // Base de 220 Hz (+ armonicos): los parlantes de telefono casi no reproducen graves (<150 Hz).
    static AudioClip MakeHum()
    {
        int n = Rate / 2;
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float s = Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.45f
                    + Mathf.Sin(2f * Mathf.PI * 440f * t) * 0.3f
                    + Mathf.Sin(2f * Mathf.PI * 660f * t) * 0.15f
                    + Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.08f;
            s *= 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 20f * t);
            d[i] = s * 0.9f;
        }
        return Make("BeamHum", d);
    }

    // Captura: barrido que sube de tono + brillo final.
    static AudioClip MakeCapture()
    {
        int n = (int)(Rate * 0.6f);
        var d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float k = i / (float)n;
            float f = 250f * Mathf.Pow(5f, k);
            phase += 2f * Mathf.PI * f / Rate;
            float env = Mathf.Min(1f, i / (Rate * 0.01f)) * Mathf.Exp(-2.2f * k);
            d[i] = (Mathf.Sin(phase) * 0.6f + Mathf.Sin(phase * 2f) * 0.25f) * env * 0.8f;
        }
        return Make("Capture", d);
    }

    // Sobrecalentamiento: zumbido grave que cae.
    static AudioClip MakeOverheat()
    {
        int n = (int)(Rate * 0.45f);
        var d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float k = i / (float)n;
            float f = Mathf.Lerp(420f, 160f, k);
            phase += 2f * Mathf.PI * f / Rate;
            float sq = Mathf.Sin(phase) >= 0f ? 1f : -1f;
            d[i] = sq * 0.3f * (1f - k);
        }
        return Make("Overheat", d);
    }

    // Voz del fantasma (se oye en 3D): un "uuuh" grave con vibrato. Dura 2 s y todas las frecuencias
    // dan ciclos enteros en ese tiempo, asi el bucle no hace "clic". Base de ~300 Hz porque los
    // parlantes de telefono no reproducen graves.
    static AudioClip MakeGhostLoop()
    {
        const float T = 2f;
        int n = (int)(Rate * T);
        var d = new float[n];
        const float TwoPi = 2f * Mathf.PI;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            // fase analitica de una onda con vibrato: 2*pi*f0*t - (f0*depth/vib) * cos(2*pi*vib*t)
            float p1 = TwoPi * 300f * t - (300f * 0.05f / 3f) * Mathf.Cos(TwoPi * 3f * t);
            float p2 = TwoPi * 303f * t - (303f * 0.07f / 5f) * Mathf.Cos(TwoPi * 5f * t + 1f);
            float v1 = Mathf.Sin(p1) + 0.5f * Mathf.Sin(2f * p1) + 0.25f * Mathf.Sin(3f * p1);
            float v2 = Mathf.Sin(p2) + 0.5f * Mathf.Sin(2f * p2) + 0.25f * Mathf.Sin(3f * p2);
            float trem = 0.65f + 0.35f * Mathf.Sin(TwoPi * 1f * t);
            d[i] = (v1 * 0.5f + v2 * 0.4f) * trem * 0.4f;
        }
        return Make("GhostLoop", d);
    }

    // Apertura del portal: soplido que sube de tono y un "ting" final.
    static AudioClip MakePortalOpen()
    {
        int n = (int)(Rate * 0.9f);
        var d = new float[n];
        var rng = new System.Random(7);
        float phase = 0f, lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float k = i / (float)n;
            float f = Mathf.Lerp(110f, 520f, k * k);
            phase += 2f * Mathf.PI * f / Rate;
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (white - lp) * Mathf.Lerp(0.04f, 0.35f, k);
            float env = Mathf.Sin(Mathf.PI * Mathf.Pow(k, 0.7f));
            float tone = Mathf.Sin(phase) * 0.45f + Mathf.Sin(phase * 1.5f) * 0.2f;
            float s = (tone + lp * 1.6f) * env * 0.55f;
            if (k > 0.78f)
            {
                float kk = (k - 0.78f) / 0.22f;
                s += Mathf.Sin(2f * Mathf.PI * 1320f * (i / (float)Rate)) * Mathf.Exp(-6f * kk) * 0.25f;
            }
            d[i] = Mathf.Clamp(s, -1f, 1f);
        }
        return Make("PortalOpen", d);
    }

    // Aparicion del fantasma: "plop" corto.
    static AudioClip MakePop()
    {
        int n = (int)(Rate * 0.15f);
        var d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float k = i / (float)n;
            float f = Mathf.Lerp(400f, 900f, k);
            phase += 2f * Mathf.PI * f / Rate;
            d[i] = Mathf.Sin(phase) * Mathf.Exp(-5f * k) * 0.5f;
        }
        return Make("Pop", d);
    }
}
