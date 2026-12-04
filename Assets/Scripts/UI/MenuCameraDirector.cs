using System;
using UnityEngine;

public class MenuCameraDirector : MonoBehaviour
{
    public enum View
    {
        Home = 0,
        LevelSelect = 1,
        Settings = 2,
        Tutorial = 3,
    }

    [Serializable]
    public class Viewpoint
    {
        public View view;
        public Transform anchor;
        [Tooltip("0 = keep current FOV")]
        public float fieldOfView;
    }

    [SerializeField] private Camera menuCamera;
    [SerializeField] private Viewpoint[] viewpoints;
    [SerializeField] private float moveDuration = 1.1f;
    [SerializeField] private AnimationCurve ease = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private View startView = View.Home;

    private Animator _cameraAnimator;
    private bool _moving;
    private float _t;
    private float _duration;
    private Vector3 _fromPos;
    private Quaternion _fromRot;
    private float _fromFov;
    private Vector3 _toPos;
    private Quaternion _toRot;
    private float _toFov;
    private View _current = View.Home;

    public View CurrentView => _current;
    public bool IsMoving => _moving;

    private void Awake()
    {
        if (menuCamera == null)
            menuCamera = Camera.main;

        if (menuCamera != null)
            _cameraAnimator = menuCamera.GetComponent<Animator>();
    }

    private void Start()
    {
        SnapTo(startView);
    }

    private void Update()
    {
        if (!_moving || menuCamera == null)
            return;

        _t += Time.unscaledDeltaTime;
        float u = _duration <= 0f ? 1f : Mathf.Clamp01(_t / _duration);
        float e = ease != null && ease.length > 0 ? ease.Evaluate(u) : u;

        Transform cam = menuCamera.transform;
        cam.position = Vector3.LerpUnclamped(_fromPos, _toPos, e);
        cam.rotation = Quaternion.SlerpUnclamped(_fromRot, _toRot, e);
        menuCamera.fieldOfView = Mathf.LerpUnclamped(_fromFov, _toFov, e);

        if (u >= 1f)
            _moving = false;
    }

    public void GoTo(View view)
    {
        if (!TryGetAnchor(view, out Transform anchor, out float fov))
        {
            Debug.LogWarning($"MenuCameraDirector: no anchor for {view}.");
            return;
        }

        if (menuCamera == null)
            return;

        DisableCameraAnimator();

        _current = view;
        _fromPos = menuCamera.transform.position;
        _fromRot = menuCamera.transform.rotation;
        _fromFov = menuCamera.fieldOfView;
        _toPos = anchor.position;
        _toRot = anchor.rotation;
        _toFov = fov > 0.1f ? fov : _fromFov;
        _duration = Mathf.Max(0.01f, moveDuration);
        _t = 0f;
        _moving = true;
    }

    public void SnapTo(View view)
    {
        if (!TryGetAnchor(view, out Transform anchor, out float fov))
            return;

        if (menuCamera == null)
            return;

        DisableCameraAnimator();

        _current = view;
        _moving = false;
        menuCamera.transform.SetPositionAndRotation(anchor.position, anchor.rotation);
        if (fov > 0.1f)
            menuCamera.fieldOfView = fov;
    }

    private bool TryGetAnchor(View view, out Transform anchor, out float fov)
    {
        anchor = null;
        fov = 0f;
        if (viewpoints == null)
            return false;

        for (int i = 0; i < viewpoints.Length; i++)
        {
            Viewpoint vp = viewpoints[i];
            if (vp == null || vp.view != view || vp.anchor == null)
                continue;

            anchor = vp.anchor;
            fov = vp.fieldOfView;
            return true;
        }

        return false;
    }

    private void DisableCameraAnimator()
    {
        if (_cameraAnimator != null && _cameraAnimator.enabled)
            _cameraAnimator.enabled = false;
    }
}
