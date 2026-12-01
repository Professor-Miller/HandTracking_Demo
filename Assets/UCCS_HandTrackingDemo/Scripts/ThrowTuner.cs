using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;


[RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
public class ThrowTuner : MonoBehaviour
{
    [Serializable]
    public struct Preset
    {
        public float SmoothingDuration;
        public float VelocityScale;
    }

    [SerializeField]
    Preset[] presets =
    {
        new Preset { SmoothingDuration = 0.25f, VelocityScale = 0.3f },
        new Preset { SmoothingDuration = 0.25f, VelocityScale = 1.0f },
        new Preset { SmoothingDuration = 0.25f, VelocityScale = 3.0f },
        new Preset { SmoothingDuration = 0.01f, VelocityScale = 1.0f },
    };

    [Header("Behavior")]
    [SerializeField] float returnDelay = 6.0f;
    [SerializeField] float homeRadius = 0.05f;
    [SerializeField] float respawnBelowY = -2.0f;

    [Header("Readout")]
    [SerializeField] float labelFontSize = 0.25f;
    [SerializeField] Vector3 readoutOffset = new(0.0f, 0.4f, 0.0f);

    private XRGrabInteractable _grab;
    private Rigidbody _rb;
    private TextMeshPro _label;
    private Camera _cam;
    private Coroutine _routine;

    private Vector3 _homePos;
    private Quaternion _homeRot;
    private int _presetIndex;
    private int _throwCount;
    private float _awayTimer;
    private string _lastResult = "Pinch or grab the ball and throw it!";

    void Awake()
    {
        _grab = GetComponent<XRGrabInteractable>();
        _rb = GetComponent<Rigidbody>();

        _grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
        _grab.throwOnDetach = true;

        _rb.isKinematic = false;
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
        _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        _homePos = transform.position;
        _homeRot = transform.rotation;

        CreateLabel();
        ApplyPreset();

        _grab.selectEntered.AddListener(OnGrabbed);
        _grab.selectExited.AddListener(OnReleased);
    }

    void Update()
    {
        bool away = (transform.position - _homePos).sqrMagnitude > homeRadius * homeRadius;
        if (_grab.isSelected || !away)
            _awayTimer = 0f;
        else _awayTimer += Time.deltaTime;

        if (_awayTimer >= returnDelay || transform.position.y < respawnBelowY)
            ResetBall();
    }

    void LateUpdate()
    {
        if (_cam == null) _cam = Camera.main;
        if (_cam == null) return;

        _label.transform.rotation =
            Quaternion.LookRotation(_label.transform.position - _cam.transform.position);
    }

    void OnDestroy()
    {
        if (_grab == null) return;

        _grab.selectEntered.RemoveListener(OnGrabbed);
        _grab.selectExited.RemoveListener(OnReleased);
    }

    private void CreateLabel()
    {
        var go = new GameObject("ThrowReadout");
        go.transform.position = _homePos + readoutOffset;

        _label = go.AddComponent<TextMeshPro>();
        _label.fontSize = labelFontSize;
        _label.alignment = TextAlignmentOptions.Center;
        _label.rectTransform.sizeDelta = new Vector2(0.6f, 0.2f);
    }

    private void ApplyPreset()
    {
        if (presets == null || presets.Length == 0) return;

        Preset p = presets[_presetIndex];

        _grab.throwSmoothingDuration = p.SmoothingDuration;
        _grab.throwVelocityScale = p.VelocityScale;

        Refresh();
    }

    private void Refresh()
    {
        if (presets == null || presets.Length == 0) return;

        Preset p = presets[_presetIndex];
        _label.text = $"{_lastResult}\n"
            + $"Next throw:  smoothing {p.SmoothingDuration:0.00}s | scale {p.VelocityScale:0.0}x";
    }

    private void OnGrabbed(SelectEnterEventArgs args)
    {
        if (_routine != null)
        {
            StopCoroutine(_routine);
            _routine = null;
        }
    }

    private void OnReleased(SelectExitEventArgs args)
    {
        if (_grab.isSelected) return;
        if (_routine != null)
            StopCoroutine(_routine);

        _routine = StartCoroutine(ReportThenReturn());
    }

    private IEnumerator ReportThenReturn()
    {
        yield return null;

        Preset used = presets[_presetIndex];
        _throwCount++;
        _lastResult = $"Throw {_throwCount}: {_rb.linearVelocity.magnitude:0.0} m/s"
            + $"({used.SmoothingDuration:0.00})s, {used.VelocityScale:0.0}x)";

        _presetIndex = (_presetIndex + 1) % presets.Length;
        ApplyPreset();

        yield return new WaitForSeconds(returnDelay);
        ResetBall();
        _routine = null;
    }

    public void ResetBall()
    {
        if (_grab.isSelected) return;

        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;
        transform.SetPositionAndRotation(_homePos, _homeRot);
        Physics.SyncTransforms();
        _awayTimer = 0.0f;
    }
}
