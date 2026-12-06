using System;
using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
public class BlurBoundaryGeometryDeform : MonoBehaviour
{
    [Header("Direct Reference")]
    [SerializeField] private Control calculator;

    [Header("Deformation Settings")]
    [SerializeField] private float innerBoreRadius = 0.5f;
    [SerializeField] private float changeThreshold = 0.01f;


    private Mesh _mesh;
    private Vector3[] _baseVertices;
    private Vector3[] _modifiedVertices;
    private float[] _edgeWeights;

    float _maxRadialDistance = 0f;

    private float _last_current_cone_angle_deg = float.NaN;
    private float _last_current_blade_angle_deg = float.NaN;
    private float _last_current_flap_A_deg = float.NaN;
    private float _last_current_flap_B_deg = float.NaN;

    void Awake()
    {
        _mesh = GetComponent<MeshFilter>().mesh;
        _mesh.MarkDynamic();

        _baseVertices = _mesh.vertices;
        int vertexCount = _baseVertices.Length;

        _modifiedVertices = new Vector3[vertexCount];
        _edgeWeights = new float[vertexCount];

        for (int i = 0; i < vertexCount; i++)
        {
            Vector3 v = _baseVertices[i];
            float radialDistance = new Vector2(v.x, v.z).magnitude; 
            _maxRadialDistance = Mathf.Max(_maxRadialDistance, radialDistance);
        }

        for (int i = 0; i < vertexCount; i++)
        {
            Vector3 v = _baseVertices[i];
            float radialDistance = new Vector2(v.x, v.z).magnitude;
            _edgeWeights[i] = Mathf.InverseLerp(innerBoreRadius, _maxRadialDistance, radialDistance);
        }
    }

    void Update()
    {
        if (calculator == null) return;

        //float rpm             = calculator.rpm             ;
        //float flap_A_deg      = calculator.flap_A_deg      ;
        //float flap_B_deg      = calculator.flap_B_deg      ;
        //float cone_angle_deg  = calculator.cone_angle_deg  ;
        //float blade_angle_deg = calculator.blade_angle_deg ;
        float rpm             = 0 ;
        float flap_A_deg      = 0 ;
        float flap_B_deg      = 0 ;
        float cone_angle_deg  = 0 ;
        float blade_angle_deg = 0 ;


        // Update only if either value changed by more than your custom threshold
        // (float.IsNaN ensures it always runs on the very first frame)
        if (float.IsNaN(_last_current_cone_angle_deg) ||
            Mathf.Abs(cone_angle_deg - _last_current_cone_angle_deg) > changeThreshold ||
            Mathf.Abs(blade_angle_deg - _last_current_blade_angle_deg) > changeThreshold ||
            Mathf.Abs(flap_A_deg - _last_current_flap_A_deg) > changeThreshold ||
            Mathf.Abs(flap_B_deg - _last_current_flap_B_deg) > changeThreshold)
        {
            _last_current_cone_angle_deg = cone_angle_deg;
            _last_current_blade_angle_deg = blade_angle_deg;
            _last_current_flap_A_deg = flap_A_deg;
            _last_current_flap_B_deg = flap_B_deg;

            DeformMesh(cone_angle_deg, blade_angle_deg, flap_A_deg, flap_B_deg);
        }
    }


private void DeformMesh(
    float cone_angle_deg,
    float blade_angle_deg,
    float flap_A_deg,
    float flap_B_deg)
{
    float conical_deformation =  Mathf.Tan(cone_angle_deg * Mathf.Deg2Rad) * _maxRadialDistance;
    float estimated_blade_cord_length = _maxRadialDistance * 0.1f;
    float stretching_deformation =  1.0f + Mathf.Abs( Mathf.Tan(blade_angle_deg * Mathf.Deg2Rad) * estimated_blade_cord_length   );

    // Same disk tilt as RotorBlurTestDriver
    Quaternion diskTilt = Quaternion.Euler( -flap_B_deg, 0f,  flap_A_deg );

    for (int i = 0; i < _baseVertices.Length; i++)
    {
        Vector3 vertex = _baseVertices[i];
        // Blade AoA
        vertex.y *= stretching_deformation;
        // Cone deformation
        vertex.y += _edgeWeights[i] * conical_deformation;
        // Flap A / B disk tilt
        vertex = diskTilt * vertex;

        _modifiedVertices[i] = vertex;
    }

    _mesh.vertices = _modifiedVertices;
    _mesh.RecalculateNormals();
    _mesh.RecalculateBounds();
}
}

