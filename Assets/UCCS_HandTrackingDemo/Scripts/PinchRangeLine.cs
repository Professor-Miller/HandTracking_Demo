using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Hands;

public class PinchRangeLine : MonoBehaviour
{
    [SerializeField] Material lineMat;
    [SerializeField] float startGap = 0.02f;
    [SerializeField] float endGap = 0.03f;
    [SerializeField] float lineWidth = 0.004f;
    [SerializeField] int framesToStart = 10;

    [Header("Colors")]
    [SerializeField] Color outOfRangeColor = Color.red;
    [SerializeField] Color deadBandColor = Color.yellow;
    [SerializeField] Color pinchColor = Color.green;
    [SerializeField] Color armingColor = Color.cyan;

    [Header("Readout")]
    [SerializeField] float labelFontSize = 0.25f;
    [SerializeField] float labelHeight = 0.1f;
    [SerializeField] float stateWordOffset = 0.05f;

    private List<XRHandSubsystem> _found = new();
    private XRHandSubsystem _hands;
    private Camera cam;
    private HandLine left, right;

    private class HandLine
    {
        public LineRenderer Line;
        public TextMeshPro Number;
        public TextMeshPro Word;
        public bool Pinching;
        public int FramesBelow;
        public int Ignored;
    }

    void Awake()
    {
        left = MakeLine("LeftPinchLine");
        right = MakeLine("RightPinchLine");
    }

    void Update()
    {
        if (cam == null) cam = Camera.main;
        if (_hands == null || !_hands.running)
            FindSubsystem();

        if (_hands == null)
        {
            Hide(left);
            Hide(right);
            return;
        }

        HandPoint(left, _hands.leftHand);
        HandPoint(right, _hands.rightHand);
    }

    private HandLine MakeLine(string lineName)
    {
        var go = new GameObject(lineName);
        go.transform.SetParent(transform, false);

        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.positionCount = 2;
        lr.startWidth = lr.endWidth = lineWidth;
        lr.material = new Material(lineMat);
        lr.enabled = false;

        return new HandLine
        {
            Line = lr,
            Number = MakeLabel(go.transform, lineName + "_Number"),
            Word = MakeLabel(go.transform, lineName + "_State")
        };
    }

    private TextMeshPro MakeLabel(Transform parent, string labelName)
    {
        var go = new GameObject(labelName);
        go.transform.SetParent(parent, false);

        var text = go.AddComponent<TextMeshPro>();
        text.fontSize = labelFontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.rectTransform.sizeDelta = new Vector2(0.3f, 0.1f);
        go.SetActive(false);

        return text;
    }

    private void FindSubsystem()
    {
        _hands = null;
        SubsystemManager.GetSubsystems(_found);
        foreach (var sub in _found)
        {
            if (sub.running)
            {
                _hands = sub;
                break;
            }
        }
    }

    private void HandPoint(HandLine handLine, XRHand hand)
    {
        if (!hand.isTracked
            || !TryGetTip(hand, XRHandJointID.ThumbTip, out Vector3 thumb)
            || !TryGetTip(hand, XRHandJointID.IndexTip, out Vector3 index))
        {
            Hide(handLine);
            return;
        }

        float gap = Vector3.Distance(thumb, index);

        if (!handLine.Pinching)
        {
            if (gap < startGap)
            {
                handLine.FramesBelow++;
                if (handLine.FramesBelow >= framesToStart)
                {
                    handLine.Pinching = true;
                    handLine.FramesBelow = 0;
                }
            }
            else
            {
                if (handLine.FramesBelow > 0)
                    handLine.Ignored++;

                handLine.FramesBelow = 0;
            }
        }
        else if (gap > endGap)
        {
            handLine.Pinching = false;
        }

        Color c;
        string word;

        if (handLine.Pinching)
        {
            bool inside = gap < startGap;
            c = inside ? pinchColor : deadBandColor;
            word = inside ? "PINCH" : "HOLD";
        }
        else if (handLine.FramesBelow > 0)
        {
            c = armingColor;
            word = "ARMING";
        }
        else
        {
            c = outOfRangeColor;
            word = "OPEN";
        }

        handLine.Line.enabled = true;
        handLine.Line.SetPosition(0, thumb);
        handLine.Line.SetPosition(1, index);
        handLine.Line.material.color = c;

        Vector3 mid = (thumb + index) * 0.5f;
        Place(handLine.Number, mid + Vector3.up * labelHeight, c);
        Place(handLine.Word, mid + Vector3.up * (labelHeight + stateWordOffset), c);

        handLine.Number.SetText("{0:1} cm\nignored {1}", gap * 100f, handLine.Ignored);
        if (handLine.Word.text != word)
            handLine.Word.SetText(word);
    }

    private void Place(TextMeshPro label, Vector3 localPos, Color c)
    {
        label.gameObject.SetActive(true);
        label.transform.localPosition = localPos;

        if (cam != null)
        {
            label.transform.rotation =
                Quaternion.LookRotation(label.transform.position - cam.transform.position);

            label.color = c;
        }
    }

    static bool TryGetTip(XRHand hand, XRHandJointID id, out Vector3 position)
    {
        position = default;
        XRHandJoint joint = hand.GetJoint(id);

        if ((joint.trackingState & XRHandJointTrackingState.Pose) == 0)
            return false;

        if (!joint.TryGetPose(out Pose pose))
            return false;

        position = pose.position;
        return true;

    }

    static void Hide(HandLine handLine)
    {
        handLine.Line.enabled = false;
        handLine.Number.gameObject.SetActive(false);
        handLine.Word.gameObject.SetActive(false);
        handLine.Pinching = false;
        handLine.FramesBelow = 0;
    }
}
