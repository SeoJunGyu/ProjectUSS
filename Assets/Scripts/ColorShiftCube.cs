using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public sealed class ColorShiftCube : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float colorCycleSeconds = 8f;
    [SerializeField, Min(0f)] private float degreesPerSecond = 45f;
    [SerializeField, Min(0.1f)] private float directionChangeSeconds = 2.5f;

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private MeshRenderer cubeRenderer;
    private MaterialPropertyBlock properties;
    private Vector3 startAxis;
    private Vector3 targetAxis;
    private float directionProgress;
    private float hue;

    private void Awake()
    {
        cubeRenderer = GetComponent<MeshRenderer>();
        properties = new MaterialPropertyBlock();
        cubeRenderer.GetPropertyBlock(properties);
        startAxis = Random.onUnitSphere;
        targetAxis = Random.onUnitSphere;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        hue = Mathf.Repeat(hue + dt / colorCycleSeconds, 1f);
        properties.SetColor(BaseColor, Color.HSVToRGB(hue, 0.85f, 1f));
        cubeRenderer.SetPropertyBlock(properties);

        directionProgress += dt / directionChangeSeconds;
        while (directionProgress >= 1f)
        {
            directionProgress -= 1f;
            startAxis = targetAxis;
            targetAxis = Random.onUnitSphere;
        }

        float blend = Mathf.SmoothStep(0f, 1f, directionProgress);
        Vector3 axis = Vector3.Slerp(startAxis, targetAxis, blend);
        transform.Rotate(axis, degreesPerSecond * dt, Space.World);
    }
}
