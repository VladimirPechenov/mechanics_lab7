using UnityEngine;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public CaptureZone[] zones;
    public ResourceManager resourceManager;
    public int scoreToWin = 150;
    public GameObject winPanel;
    public Text winText;

    private bool gameEnded;

    private void Start()
    {
        Time.timeScale = 1f;
        if (winPanel != null)
        {
            winPanel.SetActive(false);
        }
    }

    private void Update()
    {
        if (gameEnded)
        {
            return;
        }

        bool allPlayer = true;
        bool allEnemy = true;

        foreach (CaptureZone zone in zones)
        {
            if (zone == null)
            {
                continue;
            }

            allPlayer &= zone.currentOwner == CaptureZone.Owner.Player;
            allEnemy &= zone.currentOwner == CaptureZone.Owner.Enemy;
        }

        if (allPlayer)
        {
            GameOver("Player wins: all zones captured");
        }
        else if (allEnemy)
        {
            GameOver("Enemy wins: all zones captured");
        }
        else if (resourceManager != null && resourceManager.PlayerScore >= scoreToWin)
        {
            GameOver("Player wins: score limit reached");
        }
        else if (resourceManager != null && resourceManager.EnemyScore >= scoreToWin)
        {
            GameOver("Enemy wins: score limit reached");
        }
    }

    private void GameOver(string message)
    {
        gameEnded = true;

        if (winText != null)
        {
            winText.text = message;
        }

        if (winPanel != null)
        {
            winPanel.SetActive(true);
        }

        Time.timeScale = 0f;
    }
}
