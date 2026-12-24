using System;

public sealed class SlideGesture
{
    private int _owner;
    private bool _active;
    private float _startX, _startY, _lastX, _lastY;
    private float _axisX, _axisY, _axisLenSq;
    private float _slop;
    private bool _unlocked;

    public bool Active { get { return _active; } }

    public void Begin(int id, float startX, float startY, float axisX, float axisY, float slopPixels)
    {
        _owner = id;
        _active = true;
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
        if (!_active || _owner != id) return 0f;
        if (_axisLenSq < 0.0001f) return 0f;

        float dx = x - _startX;
        float dy = y - _startY;
        float dot = dx * _axisX + dy * _axisY;

        if (!_unlocked)
        {
            if (dot * dot < _slop * _slop * _axisLenSq) return 0f;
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
        if (!_active || _owner != id) return;
        _active = false;
        _owner = 0;
        _unlocked = false;
    }
}
