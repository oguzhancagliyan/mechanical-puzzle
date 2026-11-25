import sys

def main():
    if len(sys.argv) != 2:
        print("Usage: color.py #RRGGBB", file=sys.stderr)
        sys.exit(2)

    s = sys.argv[1]
    if len(s) != 7 or s[0] != '#':
        print("Invalid color format", file=sys.stderr)
        sys.exit(2)

    hex_str = s[1:]
    if not all(c in '0123456789abcdefABCDEF' for c in hex_str):
        print("Invalid hex characters", file=sys.stderr)
        sys.exit(2)

    try:
        r = int(hex_str[0:2], 16)
        g = int(hex_str[2:4], 16)
        b = int(hex_str[4:6], 16)
    except ValueError:
        print("Invalid color value", file=sys.stderr)
        sys.exit(2)

    print(f"{r} {g} {b}")
    sys.exit(0)

if __name__ == '__main__':
    main()
