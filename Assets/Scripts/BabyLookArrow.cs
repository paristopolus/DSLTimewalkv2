using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>A local, one-shot VR direction cue. Dismissal lasts until this scene is unloaded.</summary>
[DisallowMultipleComponent]
public sealed class BabyLookArrow : MonoBehaviour
{
    [SerializeField] private GameObject baby;
    [SerializeField] private Vector3 targetOffset = new Vector3(0f, 0.45f, 0f);
    [SerializeField, Range(1f, 90f)] private float dismissAngle = 25f;
    [SerializeField, Min(0.3f)] private float distance = 1f;
    [SerializeField] private Color arrowColor = new Color(1f, 0.78f, 0.15f, 1f);
    [SerializeField] private Shader arrowShader;

    private Camera viewCamera;
    private Transform cue;
    private Transform arrow;
    private Mesh arrowMesh;
    private Material arrowMaterial;
    private bool dismissed;

    private void LateUpdate()
    {
        if (dismissed || baby == null) return;
        // The local XR rig can arrive after the scene has loaded.
        if (viewCamera == null || !viewCamera.isActiveAndEnabled)
            viewCamera = Camera.main;
        if (viewCamera == null || !viewCamera.isActiveAndEnabled || !baby.activeInHierarchy)
        {
            if (cue != null) cue.gameObject.SetActive(false);
            return;
        }

        Transform head = viewCamera.transform;
        Vector3 direction = baby.transform.position + targetOffset - head.position;
        if (Vector3.Angle(head.forward, direction) <= dismissAngle)
        {
            dismissed = true;
            ReleaseCue();
            return;
        }

        if (cue == null) CreateCue();
        if (cue == null) return;
        cue.gameObject.SetActive(true);
        float depth = Mathf.Max(distance, viewCamera.nearClipPlane + 0.2f);
        cue.SetPositionAndRotation(head.position + head.forward * depth, head.rotation);

        Vector3 localDirection = head.InverseTransformDirection(direction);
        Vector2 pointer = new Vector2(localDirection.x, localDirection.y);
        // Behind the player, favor a clear left/right turn over pointing down at the floor.
        if (localDirection.z < 0f)
            pointer = new Vector2(localDirection.x < 0f ? -1f : 1f, 0f);
        if (pointer.sqrMagnitude < 0.0001f) pointer = Vector2.right;
        pointer.Normalize();
        float phase = Time.unscaledTime * 2.2f;
        // A gentle outward drift and small tilt expose the bevel without spinning the cue.
        arrow.localPosition = (Vector3)(pointer * (0.17f + 0.006f * Mathf.Sin(phase)));
        arrow.localRotation = Quaternion.AngleAxis(Mathf.Atan2(pointer.y, pointer.x) * Mathf.Rad2Deg, Vector3.forward)
            * Quaternion.Euler(12f + 3f * Mathf.Sin(phase), -15f, 0f);
    }

    private void CreateCue()
    {
        if (arrowShader == null)
        {
            Debug.LogError("Baby Look Arrow needs its arrow shader assigned.", this);
            enabled = false;
            return;
        }
        cue = new GameObject("Baby direction cue").transform;
        cue.SetParent(transform, false);
        arrow = new GameObject("Beveled gold arrow", typeof(MeshFilter), typeof(MeshRenderer)).transform;
        arrow.SetParent(cue, false);
        arrowMesh = CreateArrowMesh();
        arrow.GetComponent<MeshFilter>().sharedMesh = arrowMesh;
        arrowMaterial = new Material(arrowShader) { name = "Baby arrow gold (runtime)" };
        arrowMaterial.SetColor("_Color", arrowColor);
        MeshRenderer renderer = arrow.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = arrowMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private static Mesh CreateArrowMesh()
    {
        // Counterclockwise outline, extruded with inset front/back faces and crisp bevels.
        Vector2[] outline = {
            new Vector2(-0.055f, -0.014f), new Vector2(0.005f, -0.014f),
            new Vector2(0.005f, -0.033f), new Vector2(0.055f, 0f),
            new Vector2(0.005f, 0.033f), new Vector2(0.005f, 0.014f),
            new Vector2(-0.055f, 0.014f)
        };
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        Vector3[][] rings = new Vector3[4][];
        float[] scales = { 0.86f, 1f, 1f, 0.86f };
        float[] depths = { -0.013f, -0.006f, 0.006f, 0.013f };
        for (int ring = 0; ring < 4; ring++)
        {
            rings[ring] = new Vector3[7];
            for (int i = 0; i < 7; i++)
                rings[ring][i] = new Vector3(outline[i].x * scales[ring], outline[i].y * scales[ring], depths[ring]);
        }
        for (int ring = 0; ring < 3; ring++)
            for (int i = 0; i < 7; i++)
            {
                int next = (i + 1) % 7;
                AddTriangle(vertices, triangles, rings[ring][i], rings[ring][next], rings[ring + 1][next]);
                AddTriangle(vertices, triangles, rings[ring][i], rings[ring + 1][next], rings[ring + 1][i]);
            }
        int[] face = { 0, 1, 5, 0, 5, 6, 1, 2, 3, 1, 3, 5, 3, 4, 5 };
        for (int i = 0; i < face.Length; i += 3)
        {
            AddTriangle(vertices, triangles, rings[0][face[i + 2]], rings[0][face[i + 1]], rings[0][face[i]]);
            AddTriangle(vertices, triangles, rings[3][face[i]], rings[3][face[i + 1]], rings[3][face[i + 2]]);
        }
        Mesh mesh = new Mesh { name = "Beveled baby direction arrow" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AddTriangle(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c)
    {
        int start = vertices.Count;
        vertices.Add(a); vertices.Add(b); vertices.Add(c);
        triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
    }

    private void ReleaseCue()
    {
        if (cue != null) Destroy(cue.gameObject);
        if (arrowMesh != null) Destroy(arrowMesh);
        if (arrowMaterial != null) Destroy(arrowMaterial);
    }

    private void OnDisable()
    {
        if (cue != null) cue.gameObject.SetActive(false);
    }

    private void OnDestroy() => ReleaseCue();
}
