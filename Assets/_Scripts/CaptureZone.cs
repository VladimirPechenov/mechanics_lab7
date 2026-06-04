using UnityEngine;
using UnityEngine.Events;

public class CaptureZone : MonoBehaviour
{
    public enum Owner
    {
        Neutral,
        Player,
        Enemy
    }

    [Header("Capture")]
    public string zoneName = "Zone";
    public Owner currentOwner = Owner.Neutral;
    [Min(0.5f)] public float captureTime = 5f;
    [Min(0)] public int pointsPerSecond = 10;

    [Header("Visuals")]
    public Color neutralColor = new Color(0.55f, 0.55f, 0.55f, 0.45f);
    public Color playerColor = new Color(0.1f, 0.45f, 1f, 0.55f);
    public Color enemyColor = new Color(1f, 0.16f, 0.12f, 0.55f);

    public UnityEvent onCapturedByPlayer;
    public UnityEvent onCapturedByEnemy;

    private float captureProgress = 0.5f;
    private int playersInside;
    private int enemiesInside;
    private float nextIncomeTime;
    private Renderer zoneRenderer;

    public float Progress => captureProgress;
    public int PlayersInside => playersInside;
    public int EnemiesInside => enemiesInside;

    private void Awake()
    {
        zoneRenderer = GetComponentInChildren<Renderer>();
        SetInitialProgress();
        UpdateColor();
    }

    private void Update()
    {
        UpdateCaptureProgress();
        GenerateIncome();
    }

    private void UpdateCaptureProgress()
    {
        float delta = 0f;

        if (playersInside > 0 && enemiesInside == 0)
        {
            delta = Time.deltaTime / captureTime;
        }
        else if (enemiesInside > 0 && playersInside == 0)
        {
            delta = -Time.deltaTime / captureTime;
        }

        if (Mathf.Approximately(delta, 0f))
        {
            return;
        }

        captureProgress = Mathf.Clamp01(captureProgress + delta);

        if (captureProgress >= 1f && currentOwner != Owner.Player)
        {
            currentOwner = Owner.Player;
            onCapturedByPlayer?.Invoke();
            UpdateColor();
        }
        else if (captureProgress <= 0f && currentOwner != Owner.Enemy)
        {
            currentOwner = Owner.Enemy;
            onCapturedByEnemy?.Invoke();
            UpdateColor();
        }
        else if (currentOwner == Owner.Neutral)
        {
            UpdateColor();
        }
    }

    private void GenerateIncome()
    {
        if (currentOwner == Owner.Neutral || Time.time < nextIncomeTime)
        {
            return;
        }

        nextIncomeTime = Time.time + 1f;
        ResourceManager.Instance?.AddPoints(currentOwner, pointsPerSecond);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playersInside++;
        }
        else if (other.CompareTag("Enemy"))
        {
            enemiesInside++;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playersInside = Mathf.Max(0, playersInside - 1);
        }
        else if (other.CompareTag("Enemy"))
        {
            enemiesInside = Mathf.Max(0, enemiesInside - 1);
        }
    }

    public float GetProgress()
    {
        return captureProgress;
    }

    public Color GetOwnerColor()
    {
        return currentOwner switch
        {
            Owner.Player => playerColor,
            Owner.Enemy => enemyColor,
            _ => neutralColor
        };
    }

    private void SetInitialProgress()
    {
        captureProgress = currentOwner switch
        {
            Owner.Player => 1f,
            Owner.Enemy => 0f,
            _ => 0.5f
        };
    }

    private void UpdateColor()
    {
        if (zoneRenderer == null)
        {
            return;
        }

        zoneRenderer.material.color = GetOwnerColor();
    }
}
