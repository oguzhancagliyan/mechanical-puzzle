using System;

public sealed class SlideGesture
{
    private int _owner = -1;
    private float _startX, _startY, _lastX, _lastY;
    private float _axisX, _axisY, _axisLenSq;
    private float _slop;
    private bool _unlocked;

    public bool Active { get { return _owner >= 0; } }

    public void Begin(int id, float startX, float startY, float axisX, float axisY, float slopPixels)
    {
        _owner = id;
        _startX = _lastX = startX;
        _startY = _lastY = startY;
        _axisX = axisX;
        _axisY = axisY;
        _axisLenSq = axisX * axisX + axisY * axisY;
        _slop = slopPixels;
        _unlocked = false;
    }

    public float Drag(int id, float x, float y)
    {
        if (_owner != id || _owner < 0) return 0f;
        if (_axisLenSq < 0.0001f) return 0f;

        float dx = x - _startX;
        float dy = y - _startY;
        if (!_unlocked)
        {
            if (dx * dx + dy * dy < _slop * _slop) return 0f;
            _unlocked = true;
            _lastX = _startX;
            _lastY = _startY;
        }

        float ddx = x - _lastX;
        float ddy = y - _lastY;
        _lastX = x;
        _lastY = y;
        return (ddx * _axisX + ddy * _axisY) / _axisLenSq;
    }

    public void End(int id)
    {
        if (_owner != id) return;
        _owner = -1;
        _unlocked = false;
    }
}
