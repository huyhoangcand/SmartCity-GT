using UnityEngine;

public class AutoCarSize : MonoBehaviour
{
    public Transform playerCar;
    public Transform trafficCars;

    [Range(0.5f, 1.5f)]
    public float sizeRatio = 1f;

    [ContextMenu("Resize All Cars")]
    public void ResizeCars()
    {
        if (playerCar == null || trafficCars == null)
            return;

        float targetSize = GetSize(playerCar);

        foreach (Transform car in trafficCars)
        {
            float currentSize = GetSize(car);

            if (currentSize <= 0.001f)
                continue;

            float ratio =
                targetSize / currentSize * sizeRatio;

            car.localScale *= ratio;
        }
    }

    float GetSize(Transform car)
    {
        Renderer[] renderers =
            car.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
            return 0;

        Bounds bounds = renderers[0].bounds;

        foreach (Renderer r in renderers)
            bounds.Encapsulate(r.bounds);

        return Mathf.Max(
            bounds.size.x, bounds.size.z);
    }
}