public sealed class TouchOwnership
{
    private int _mode; // 0 none, 1 single, 2 two
    private int _singleId;
    private int _pairA;
    private int _pairB;
    private bool _pairValid;
    private bool _suppressSingle;
    private bool _cancelSuppress;

    public int Update(int count, int first, int second)
    {
        if (count == 0)
        {
            _mode = 0;
            _singleId = 0;
            _pairA = 0;
            _pairB = 0;
            _pairValid = false;
            _suppressSingle = false;
            _cancelSuppress = false;
            return 0;
        }

        if (_cancelSuppress)
        {
            return 0;
        }

        if (count >= 3)
        {
            _mode = 0;
            _singleId = 0;
            _pairValid = false;
            _suppressSingle = true;
            return 0;
        }

        if (count == 1)
        {
            if (_mode == 2)
            {
                _pairValid = false;
                return 0;
            }
            if (_suppressSingle) return 0;

            if (_mode == 1)
            {
                if (first == _singleId)
                {
                    return 2;
                }
                // Replacement single finger with different ID without zero must be ignored until zero.
                _mode = 0;
                _singleId = 0;
                _suppressSingle = true;
                return 0;
            }

            // _mode == 0: single can begin only after zero (initial state is zero).
            _mode = 1;
            _singleId = first;
            return 1;
        }

        // count == 2
        int a = first;
        int b = second;
        if (a > b)
        {
            int t = a;
            a = b;
            b = t;
        }

        if (_mode == 2 && _pairValid && _pairA == a && _pairB == b)
        {
            return 4;
        }

        // Two-finger baseline/rebase.
        _mode = 2;
        _pairA = a;
        _pairB = b;
        _pairValid = true;
        return 3;
    }

    public void Cancel()
    {
        _cancelSuppress = true;
    }
}
