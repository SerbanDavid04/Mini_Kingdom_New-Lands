using UnityEngine;
using System;

public class DayNightCycle : MonoBehaviour
{
    public event Action DayStarted; 
    public event Action NightStarted;
    public float dayDuration = 25f;
    public float nightDuration = 20f;

    public EnemySpawner spawner;

    public bool IsNight { get; private set; }
    float timer;

    void Start() => BeginDay();

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            if (IsNight) BeginDay();
            else BeginNight();
        }
    }

   void BeginDay()
    {
        IsNight = false;
        timer = dayDuration;
        DayStarted?.Invoke();
    }


    void BeginNight()
    {
        IsNight = true;
        timer = nightDuration;
        NightStarted?.Invoke();
        if (spawner) spawner.SpawnNightWave();
    }

    public float TimeRemaining => timer;
}
