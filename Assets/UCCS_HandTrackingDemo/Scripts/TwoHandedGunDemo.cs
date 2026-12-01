using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

[RequireComponent(typeof(XRGrabInteractable), typeof(XRGeneralGrabTransformer))]
public class TwoHandedGunDemo : MonoBehaviour
{
    [SerializeField] Transform muzzle;
    [SerializeField] Material lineMat;

    [Header("Two-hand rule (change live in the Inspector)")]
    [SerializeField]
    XRGeneralGrabTransformer.TwoHandedRotationMode twoHandedMode =
        XRGeneralGrabTransformer.TwoHandedRotationMode.FirstHandDirectedTowardsSecondHand;

    [Header("Simulated sway (degrees)")]
    [SerializeField] float oneHandSwayDeg = 3.0f;
    [SerializeField] float twoHandSwayDeg = 0.75f;
    [SerializeField] float swaySpeed = 1.5f;
    [SerializeField] float blendSpeed = 6.0f;

    [Header("Aim line")]
    [SerializeField] float aimLength = 5.0f;
    [SerializeField] float lineWidth = 0.005f;
    [SerializeField] float markerSize = 0.05f;
    [SerializeField] Color oneHandColor = new Color(1.0f, 0.6f, 0.0f);
    [SerializeField] Color twoHandColor = new Color(0.0f, 0.8f, 1.0f);

    [Header("Label")]
    [SerializeField] float labelFontSize = 0.25f;
    [SerializeField] Vector3 labelOffset = new(0.0f, 0.3f, 0.0f);

    private XRGrabInteractable _grab;
    private XRGeneralGrabTransformer _transformer;
    private LineRenderer _lineRend;
    private Transform _marker;
    private Material _markerMat;
    private TextMeshPro _label;
    private Camera _cam;
    private float _swayAmount;

    void Awake()
    {
        _grab = GetComponent<XRGrabInteractable>();
        _transformer = GetComponent<XRGeneralGrabTransformer>();

        _grab.selectMode = InteractableSelectMode.Multiple;
        _grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        _grab.throwOnDetach = false;

        var lineGO = new GameObject("AimLine");
        lineGO.transform.SetParent(transform, false);
        _lineRend = lineGO.AddComponent<LineRenderer>();
        _lineRend.useWorldSpace = true;
        _lineRend.positionCount = 2;
        _lineRend.startWidth = _lineRend.endWidth = lineWidth;
        _lineRend.material = new Material(lineMat);
        _lineRend.enabled = false;

        var m = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        m.name = "AimMarker";
        Destroy(m.GetComponent<Collider>());
        m.transform.SetParent(transform, false);
        m.transform.localScale = Vector3.one * markerSize;
        _markerMat = new Material(lineMat);
        m.GetComponent<Renderer>().sharedMaterial = _markerMat;
        _marker = m.transform;
        m.SetActive(false);

        var labelGO = new GameObject("GunReadout");
        _label = labelGO.AddComponent<TextMeshPro>();
        _label.fontSize = labelFontSize;
        _label.alignment = TextAlignmentOptions.Center;
        _label.rectTransform.sizeDelta = new Vector2(0.8f, 0.4f);
    }

    void OnDestory()
    {
        if (_label != null)
            Destroy(_label.gameObject);
    }

    void Update()
    {
        _transformer.allowTwoHandedRotation = twoHandedMode;

        int holders = _grab.interactorsSelecting.Count;

        float target = holders >= 2 ? twoHandSwayDeg : holders == 1 ? oneHandSwayDeg : 0.0f;
        _swayAmount = Mathf.Lerp(_swayAmount, target, 1.0f - Mathf.Exp(-blendSpeed * Time.deltaTime));

        UpdateAimLine(holders);
        UpdateLabel(holders);
    }

    void LateUpdate()
    {
        if (_cam == null) _cam = Camera.main;
        if (_cam == null) return;

        _label.transform.rotation =
            Quaternion.LookRotation(_label.transform.position - _cam.transform.position);
    }

    private void UpdateAimLine(int holders)
    {
        bool show = holders > 0 && muzzle != null;
        _lineRend.enabled = show;
        _marker.gameObject.SetActive(show);

        if (!show) return;

        float t = Time.time * swaySpeed;
        float yaw = (Mathf.PerlinNoise(t, 0.1f) - 0.5f) * 2.0f;
        float pitch = (Mathf.PerlinNoise(0.7f, t + 10.0f) - 0.5f) * 2.0f;
        Quaternion sway = Quaternion.Euler(pitch * _swayAmount, yaw * _swayAmount, 0.0f);

        Vector3 dir = muzzle.rotation * sway * Vector3.forward;
        Vector3 end = muzzle.position + dir * aimLength;

        _lineRend.SetPosition(0, muzzle.position);
        _lineRend.SetPosition(1, end);
        _marker.position = end;

        Color c = holders >= 2 ? twoHandColor : oneHandColor;
        _lineRend.material.color = c;
        _markerMat.color = c;
    }

    private void UpdateLabel(int holders)
    {
        string first = holders > 0 ? "grabbed" : "none";
        string second = holders > 1 ? "grabbed" : "none";
        float wanderCm = Mathf.Tan(_swayAmount * Mathf.Deg2Rad) * aimLength * 100.0f;

        _label.text =
            $"Hands holding: {holders}\n" +
            $"First: {first} | Second: {second}\n";

        _label.transform.position = transform.position + labelOffset;
    }
}
