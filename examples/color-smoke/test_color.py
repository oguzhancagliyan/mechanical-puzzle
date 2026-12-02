import unittest
import subprocess
import sys
import os

class TestColor(unittest.TestCase):
    def run_color(self, args):
        return subprocess.run(
            [sys.executable, 'color.py'] + args,
            capture_output=True,
            text=True
        )

    def test_valid_input(self):
        result = self.run_color(['#FF0000'])
        self.assertEqual(result.returncode, 0)
        self.assertEqual(result.stdout, '255 0 0\n')
        self.assertEqual(result.stderr, '')

    def test_valid_input_lowercase(self):
        result = self.run_color(['#ff0000'])
        self.assertEqual(result.returncode, 0)
        self.assertEqual(result.stdout, '255 0 0\n')

    def test_valid_input_mixed_case(self):
        result = self.run_color(['#aAbBcC'])
        self.assertEqual(result.returncode, 0)
        self.assertEqual(result.stdout, '170 187 204\n')

    def test_invalid_format_no_hash(self):
        result = self.run_color(['FF0000'])
        self.assertEqual(result.returncode, 2)
        self.assertEqual(result.stdout, '')
        self.assertNotEqual(result.stderr, '')

    def test_invalid_format_wrong_length(self):
        result = self.run_color(['#F00'])
        self.assertEqual(result.returncode, 2)
        self.assertEqual(result.stdout, '')
        self.assertNotEqual(result.stderr, '')

    def test_invalid_format_non_hex(self):
        result = self.run_color(['#GGHHII'])
        self.assertEqual(result.returncode, 2)
        self.assertEqual(result.stdout, '')
        self.assertNotEqual(result.stderr, '')

    def test_missing_input(self):
        result = self.run_color([])
        self.assertEqual(result.returncode, 2)
        self.assertEqual(result.stdout, '')
        self.assertNotEqual(result.stderr, '')

    def test_extra_input(self):
        result = self.run_color(['#FF0000', 'extra'])
        self.assertEqual(result.returncode, 2)
        self.assertEqual(result.stdout, '')
        self.assertNotEqual(result.stderr, '')

if __name__ == '__main__':
    unittest.main()
