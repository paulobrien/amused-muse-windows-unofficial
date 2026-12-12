"""Generate the companion's multi-resolution Windows tray and taskbar icon."""
import math
import struct
import zlib


def png(size):
    def chunk(tag, data):
        return (struct.pack(">I", len(data)) + tag + data
                + struct.pack(">I", zlib.crc32(tag + data)))

    rows = bytearray()
    # Five rounded bars in a soft square. Distances in a 32-unit view box.
    unit = 32 / size
    bars = [(7, 17, 1.5), (11.5, 15, 5), (16, 16, 8),
            (20.5, 17, 5), (25, 15, 1.5)]
    for row in range(size):
        rows.append(0)
        for col in range(size):
            x, y = (col + .5) * unit, (row + .5) * unit
            corner = math.hypot(max(abs(x - 16) - 8, 0), max(abs(y - 16) - 8, 0))
            alpha = min(1, max(0, (7.5 - corner) / unit + .5))
            distance = min(math.hypot(x - cx, max(abs(y - cy) - h, 0))
                           for cx, cy, h in bars)
            mix = min(1, max(0, (1.43 - distance) / unit + .5))
            t = (x + y) / 64
            for color in (7 + 30*t, 184 - 90*t, 145 + 85*t):
                rows.append(round(color + (255 - color) * mix))
            rows.append(round(alpha * 255))
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", size, size, 8, 6, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(rows)) + chunk(b"IEND", b""))


def make_icon(path):
    sizes = (16, 20, 24, 32, 40, 48, 64, 128, 256)
    directory = bytearray(struct.pack("<HHH", 0, 1, len(sizes)))
    images = bytearray()
    for size in sizes:
        image = png(size)
        offset = 6 + len(sizes) * 16 + len(images)
        directory += struct.pack("<BBBBHHII", size % 256, size % 256, 0, 0, 1, 32, len(image), offset)
        images += image
    path.write_bytes(directory + images)
