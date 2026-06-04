using UnityEngine;
using UnityEngine.UI;

public class ResourceManager : MonoBehaviour
{
    public static ResourceManager Instance { get; private set; }

    public Text playerScoreText;
    public Text enemyScoreText;

    public int PlayerScore { get; private set; }
    public int EnemyScore { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        RefreshUI();
    }

    public void AddPoints(CaptureZone.Owner owner, int amount)
    {
        if (owner == CaptureZone.Owner.Player)
        {
            PlayerScore += amount;
        }
        else if (owner == CaptureZone.Owner.Enemy)
        {
            EnemyScore += amount;
        }

        RefreshUI();
    }

    private void RefreshUI()
    {
        if (playerScoreText != null)
        {
            playerScoreText.text = $"Player: {PlayerScore}";
        }

        if (enemyScoreText != null)
        {
            enemyScoreText.text = $"Enemy: {EnemyScore}";
        }
    }
}
