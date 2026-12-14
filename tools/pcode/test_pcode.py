import contextlib
import io
import struct
import unittest
from unittest import mock

import ucsd
import wizpcode


def d88_disk():
    sector_size = 256
    sectors_per_track = 1
    track_offset = ucsd.D88_HEADER_SIZE
    disk_size = track_offset + sectors_per_track * (ucsd.D88_SECTOR_HEADER_SIZE + sector_size)
    disk = bytearray(disk_size)
    struct.pack_into('<I', disk, 0x1C, disk_size)
    struct.pack_into('<I', disk, 0x20, track_offset)
    struct.pack_into('<H', disk, track_offset + 4, sectors_per_track)
    disk[track_offset + 2] = 1
    struct.pack_into('<H', disk, track_offset + 14, sector_size)
    disk[track_offset + 16] = 0xA5
    return disk


class D88VolumeTests(unittest.TestCase):
    def test_loads_sectors_within_declared_file(self):
        disk = d88_disk()
        self.assertEqual([b''], ucsd._d88_volumes(disk))

    def test_rejects_truncated_header(self):
        with self.assertRaisesRegex(ValueError, 'Truncated D88 header'):
            ucsd._d88_volumes(bytes(ucsd.D88_HEADER_SIZE - 1))

    def test_rejects_disk_extending_past_file(self):
        disk = d88_disk()
        struct.pack_into('<I', disk, 0x1C, len(disk) + 1)
        with self.assertRaisesRegex(ValueError, 'extends past the end'):
            ucsd._d88_volumes(disk)

    def test_rejects_track_offset_inside_header(self):
        disk = d88_disk()
        struct.pack_into('<I', disk, 0x20, ucsd.D88_HEADER_SIZE - 1)
        with self.assertRaisesRegex(ValueError, 'Invalid D88 track'):
            ucsd._d88_volumes(disk)

    def test_rejects_sector_data_past_disk_end(self):
        disk = d88_disk()
        struct.pack_into('<H', disk, ucsd.D88_HEADER_SIZE + 14, 257)
        with self.assertRaisesRegex(ValueError, 'sector in track.*extends past'):
            ucsd._d88_volumes(disk)

    def test_rejects_second_truncated_disk(self):
        disk = d88_disk()
        with self.assertRaisesRegex(ValueError, 'Truncated D88 header'):
            ucsd._d88_volumes(disk + b'\0')


class WizPcodeArgumentsTests(unittest.TestCase):
    def assert_usage_for(self, argv):
        output = io.StringIO()
        with contextlib.redirect_stdout(output):
            self.assertEqual(1, wizpcode.main(argv))
        self.assertIn('Usage', output.getvalue())

    def test_rejects_missing_command_arguments_before_reading_image(self):
        with mock.patch.object(ucsd, 'load_volume') as load:
            self.assert_usage_for(['wizpcode.py', 'disasm', 'image.dsk', 'SEGMENT'])
            self.assert_usage_for(['wizpcode.py', 'field', 'image.dsk'])
            load.assert_not_called()

    def test_rejects_extra_command_arguments_before_reading_image(self):
        with mock.patch.object(ucsd, 'load_volume') as load:
            self.assert_usage_for(['wizpcode.py', 'segments', 'image.dsk', 'extra'])
            load.assert_not_called()

    def test_rejects_unknown_command_before_reading_image(self):
        with mock.patch.object(ucsd, 'load_volume') as load:
            self.assert_usage_for(['wizpcode.py', 'unknown', 'image.dsk'])
            load.assert_not_called()

    def test_accepts_exact_field_arguments(self):
        with mock.patch.object(ucsd, 'load_volume', return_value=b'image'), \
             mock.patch.object(ucsd, 'game_code', return_value=b'code'), \
             mock.patch.object(wizpcode, 'cmd_field') as command:
            self.assertEqual(0, wizpcode.main(['wizpcode.py', 'field', 'image.dsk', '100']))
            command.assert_called_once_with(b'code', '100')


if __name__ == '__main__':
    unittest.main()
