using System;
using UnityEngine;

// Estado de la partida (puntaje, vidas, combo, oleada, escudo). Es estatico para que la escena de Resultados
// pueda leerlo despues sin necesidad de objetos persistentes.
public static class GameSession
{
    public const int MaxLives = 5;
    public const float ComboWindow = 4f;      // segundos para encadenar la siguiente captura
    public const int MaxMultiplier = 5;

    public static int Score { get; private set; }
    public static int Captured { get; private set; }
    public static int Lives { get; private set; } = MaxLives;
    public static int Combo { get; private set; }
    public static int BestCombo { get; private set; }
    public static bool IsOver { get; private set; }
    public static bool Won { get; private set; }             // true si la partida termino por derrotar al jefe
    public static int Wave { get; private set; }             // oleada actual (0 = todavia no empieza)
    public static int TotalWaves { get; private set; } = 5;
    public static int ShieldCharges { get; private set; }    // golpes que el power-up Escudo todavia puede absorber

    public static int PreviousBest { get; private set; }      // record guardado ANTES de esta partida (para saber si lo superaste)
    public static float FiredTime { get; private set; }       // segundos con el haz encendido
    public static float OnTargetTime { get; private set; }    // ...de los cuales estaba sobre un fantasma
    public static float Accuracy01 => FiredTime > 0.5f ? Mathf.Clamp01(OnTargetTime / FiredTime) : 0f;

    // lo llama CaptureBeam cada cuadro con el haz encendido
    public static void AddBeamTime(float dt, bool onTarget)
    {
        if (IsOver) return;
        FiredTime += dt;
        if (onTarget) OnTargetTime += dt;
    }

    static float lastCaptureTime = -100f;

    // multiplicador actual (1 si el combo ya se acabo)
    public static int Multiplier => ComboTimeLeft01 > 0f ? Mathf.Clamp(Combo, 1, MaxMultiplier) : 1;

    // 1 = recien capturaste, 0 = se acabo el tiempo para encadenar
    public static float ComboTimeLeft01 => Combo > 0 ? Mathf.Clamp01(1f - (Time.time - lastCaptureTime) / ComboWindow) : 0f;

    public static event Action Changed;         // cualquier cambio (puntaje, vidas, combo, oleada, escudo)
    public static event Action PlayerHit;       // un fantasma te alcanzo y perdiste un corazon
    public static event Action ShieldAbsorbed;  // el escudo se llevo el golpe
    public static event Action GameOver;        // la partida termino (derrota o victoria: mira Won)

    public static void ResetAll()
    {
        Score = 0;
        Captured = 0;
        Lives = MaxLives;
        Combo = 0;
        BestCombo = 0;
        IsOver = false;
        Won = false;
        Wave = 0;
        ShieldCharges = 0;
        FiredTime = 0f;
        OnTargetTime = 0f;
        PreviousBest = PlayerPrefs.GetInt("BestScore", 0);
        lastCaptureTime = -100f;
        Changed?.Invoke();
    }

    // Devuelve los puntos realmente otorgados (base x multiplicador del combo).
    public static int AddCapture(int basePoints)
    {
        if (IsOver) return 0;
        Combo = ComboTimeLeft01 > 0f ? Combo + 1 : 1;
        lastCaptureTime = Time.time;
        if (Combo > BestCombo) BestCombo = Combo;

        int points = basePoints * Mathf.Clamp(Combo, 1, MaxMultiplier);
        Score += points;
        Captured++;
        SaveBest();
        Changed?.Invoke();
        return points;
    }

    // Puntos extra que no pasan por el combo (bonus por oleada superada).
    public static void AddBonus(int points)
    {
        if (IsOver || points <= 0) return;
        Score += points;
        SaveBest();
        Changed?.Invoke();
    }

    // true si el golpe te quito un corazon; false si el escudo lo absorbio (o la partida ya habia terminado).
    public static bool HitPlayer()
    {
        if (IsOver) return false;
        if (ShieldCharges > 0)
        {
            ShieldCharges--;
            ShieldAbsorbed?.Invoke();
            Changed?.Invoke();
            return false;
        }

        Lives = Mathf.Max(0, Lives - 1);
        Combo = 0;
        PlayerHit?.Invoke();
        Changed?.Invoke();
        if (Lives <= 0)
        {
            IsOver = true;
            SaveBest();
            GameOver?.Invoke();
        }
        return true;
    }

    // Recupera corazones (maximo MaxLives). true si recupero alguno.
    public static bool Heal(int amount)
    {
        if (IsOver || Lives >= MaxLives || amount <= 0) return false;
        Lives = Mathf.Min(MaxLives, Lives + amount);
        Changed?.Invoke();
        return true;
    }

    public static void GrantShield()
    {
        if (IsOver) return;
        ShieldCharges = 1;
        Changed?.Invoke();
    }

    public static void SetWave(int wave, int total)
    {
        Wave = wave;
        TotalWaves = total;
        Changed?.Invoke();
    }

    // Victoria: se derroto al jefe. Cierra la partida igual que la derrota (IsOver) pero con Won = true.
    public static void Win()
    {
        if (IsOver) return;
        Won = true;
        IsOver = true;
        SaveBest();
        Changed?.Invoke();
        GameOver?.Invoke();
    }

    public static void SaveBest()
    {
        if (Score > PlayerPrefs.GetInt("BestScore", 0))
        {
            PlayerPrefs.SetInt("BestScore", Score);
        }
        if (BestCombo > PlayerPrefs.GetInt("BestCombo", 0))
        {
            PlayerPrefs.SetInt("BestCombo", BestCombo);
        }
        PlayerPrefs.Save();
    }
}
