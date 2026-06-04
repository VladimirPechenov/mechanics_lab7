using UnityEngine;
using UnityEngine.UI;

public class ZoneUI : MonoBehaviour
{
    public CaptureZone zone;
    public Slider progressSlider;
    public Image fillImage;
    public Text label;
    public Camera mainCamera;

    private void Start()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }
    }

    private void LateUpdate()
    {
        if (zone == null)
        {
            return;
        }

        if (mainCamera != null)
        {
            transform.rotation = Quaternion.LookRotation(transform.position - mainCamera.transform.position);
        }

        if (progressSlider != null)
        {
            progressSlider.value = zone.GetProgress();
        }

        if (fillImage != null)
        {
            fillImage.color = zone.GetOwnerColor();
        }

        if (label != null)
        {
            label.text = $"{zone.zoneName}: {zone.currentOwner}";
        }
    }
}
