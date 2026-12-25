using UnityEngine;

[RequireComponent(typeof(Camera))]
public class RayTracing : MonoBehaviour
{
    [Header("Ray Tracing Settings")]
    public ComputeShader rayTracingShader;

    private Camera cam;
    private RenderTexture renderTarget;
    private int mainKernel;

    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    private void OnEnable()
    {
        if (rayTracingShader == null)
        {
            Debug.LogError("Compute Shader is not assigned!");
            enabled = false;
            return;
        }

        mainKernel = rayTracingShader.FindKernel("CSMain");
    }

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (rayTracingShader == null)
        {
            Graphics.Blit(source, destination);
            return;
        }

        EnsureRenderTarget(source.width, source.height);

        rayTracingShader.SetInt("_Width", renderTarget.width);
        rayTracingShader.SetInt("_Height", renderTarget.height);

        Matrix4x4 gpuProjection =
            GL.GetGPUProjectionMatrix(cam.projectionMatrix, true);

        rayTracingShader.SetMatrix(
            "_CameraInverseProjection",
            gpuProjection.inverse
        );

        rayTracingShader.SetMatrix(
            "_CameraToWorld",
            cam.cameraToWorldMatrix
        );

        rayTracingShader.SetTexture(mainKernel, "Result", renderTarget);
        rayTracingShader.SetTexture(mainKernel, "Source", source);

        const int threadGroupSize = 8;
        int groupsX = Mathf.CeilToInt(renderTarget.width / (float)threadGroupSize);
        int groupsY = Mathf.CeilToInt(renderTarget.height / (float)threadGroupSize);

        rayTracingShader.Dispatch(mainKernel, groupsX, groupsY, 1);

        Graphics.Blit(renderTarget, destination);
    }

    private void EnsureRenderTarget(int width, int height)
    {
        if (renderTarget != null &&
            renderTarget.width == width &&
            renderTarget.height == height)
        {
            return;
        }

        ReleaseRenderTarget();

        renderTarget = new RenderTexture(
            width,
            height,
            0,
            RenderTextureFormat.ARGBFloat
        )
        {
            enableRandomWrite = true
        };

        renderTarget.Create();
    }

    private void ReleaseRenderTarget()
    {
        if (renderTarget != null)
        {
            renderTarget.Release();
            Destroy(renderTarget);
            renderTarget = null;
        }
    }

    private void OnDisable()
    {
        ReleaseRenderTarget();
    }
}