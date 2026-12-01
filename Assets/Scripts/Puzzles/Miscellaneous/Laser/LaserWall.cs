
using UnityEngine;

public class LaserWall : MonoBehaviour
{
    [Header("Laser Configuration")]
    [SerializeField] private LaserBeam laserPrefab;

    [SerializeField, Min(1)]
    private int lineCount = 1;

    [SerializeField] private float spacing = 0.5f;
    [SerializeField] private float laserLength = 10f;

    private void Start()
    {
        CreateLasers();
    }

    private void CreateLasers()
    {
        for (int i = 0; i < lineCount; i++)
        {
            LaserBeam laser = Instantiate(
                laserPrefab,
                transform
            );

            float offset =
                (i - (lineCount - 1) / 2f) * spacing;

            laser.transform.localPosition =
                Vector3.up * offset;

            laser.transform.localRotation =
                Quaternion.identity;
        }
    }
}
