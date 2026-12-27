import math
import os
import struct
import zlib


def write_png_rgb(filepath, width, height, rgb_bytes):
    """Write a pure-Python zlib PNG (RGB, 8-bit) with zero external deps."""
    os.makedirs(os.path.dirname(filepath), exist_ok=True)
    raw_rows = bytearray()
    stride = width * 3
    for y in range(height):
        raw_rows.append(0)  # Filter type 0 (None)
        row_start = y * stride
        raw_rows.extend(rgb_bytes[row_start:row_start + stride])

    def chunk(tag, data):
        return (
            struct.pack(">I", len(data))
            + tag
            + data
            + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)
        )

    ihdr = struct.pack(">IIBBBBB", width, height, 8, 2, 0, 0, 0)
    compressed = zlib.compress(bytes(raw_rows), level=6)
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", ihdr) + chunk(b"IDAT", compressed) + chunk(b"IEND", b"")
    with open(filepath, "wb") as f:
        f.write(png)
    print(f"Generated HD sandy texture: {os.path.basename(filepath)} ({width}x{height})")


def hash2d(ix, iy, seed):
    n = (ix * 374761393 + iy * 668265263 + seed * 1442695041) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    return ((n ^ (n >> 16)) & 0xFFFF) / 65535.0


def value_noise_tileable(x, y, period, seed):
    x0 = int(math.floor(x))
    y0 = int(math.floor(y))
    fx = x - x0
    fy = y - y0
    ux = fx * fx * (3.0 - 2.0 * fx)
    uy = fy * fy * (3.0 - 2.0 * fy)

    ix0 = x0 % period
    iy0 = y0 % period
    ix1 = (x0 + 1) % period
    iy1 = (y0 + 1) % period

    v00 = hash2d(ix0, iy0, seed)
    v10 = hash2d(ix1, iy0, seed)
    v01 = hash2d(ix0, iy1, seed)
    v11 = hash2d(ix1, iy1, seed)

    a = v00 + (v10 - v00) * ux
    b = v01 + (v11 - v01) * ux
    return a + (b - a) * uy


def fbm_tile(u, v, base_period, octaves, seed):
    total = 0.0
    amp = 0.5
    norm = 0.0
    p = base_period
    for o in range(octaves):
        total += amp * value_noise_tileable(u * p, v * p, p, seed + o * 31)
        norm += amp
        amp *= 0.5
        p *= 2
    return total / norm


def clamp_byte(v):
    return max(0, min(255, int(v)))


def generate_all_terrain_textures(tex_dir):
    size = 512

    # 1. Warm Golden-Ochre Sandy Battlefield Road (tex_road_earth.png)
    # Wind-rippled desert sand, compacted wheel tracks, and pale sandstone pebbles
    buf = bytearray(size * size * 3)
    idx = 0
    for y in range(size):
        v = y / size
        for x in range(size):
            u = x / size
            n1 = fbm_tile(u, v, 8, 4, 11)
            n_fine = fbm_tile(u, v, 24, 3, 47)
            ripple = 0.5 + 0.5 * math.sin((v * 20.0 + u * 4.0 + n1 * 3.2) * math.pi)
            pebble = hash2d(x // 2, y // 2, 99)
            grit = (hash2d(x, y, 131) - 0.5) * 0.09
            pebble_delta = 0.14 if pebble > 0.91 else (-0.09 if pebble < 0.08 else 0.0)
            shade = 0.78 + 0.24 * n1 + 0.08 * n_fine + 0.06 * ripple + pebble_delta + grit
            buf[idx] = clamp_byte(196 * shade)
            buf[idx + 1] = clamp_byte(162 * shade)
            buf[idx + 2] = clamp_byte(108 * shade)
            idx += 3
    write_png_rgb(os.path.join(tex_dir, "tex_road_earth.png"), size, size, buf)

    # 2. Stratified Warm Ochre-Terracotta Sandstone Cliffs (tex_cliff_rock.png)
    buf = bytearray(size * size * 3)
    idx = 0
    for y in range(size):
        v = y / size
        for x in range(size):
            u = x / size
            n_base = fbm_tile(u, v, 6, 4, 202)
            n_detail = fbm_tile(u, v, 18, 3, 255)
            # Layered desert canyon sandstone strata & wind-eroded cracks
            strata = math.sin((v * 28.0 + n_base * 4.2) * math.pi)
            crack = 1.0 - pow(abs(strata), 0.36) * 0.30
            sand_dust = max(0.0, (n_detail - 0.52) * 1.4)
            grit = (hash2d(x, y, 77) - 0.5) * 0.10
            shade = (0.72 + 0.36 * n_base + grit) * crack
            r = (158 * (1.0 - sand_dust) + 206 * sand_dust) * shade
            g = (126 * (1.0 - sand_dust) + 174 * sand_dust) * shade
            b = (86 * (1.0 - sand_dust) + 122 * sand_dust) * shade
            buf[idx] = clamp_byte(r)
            buf[idx + 1] = clamp_byte(g)
            buf[idx + 2] = clamp_byte(b)
            idx += 3
    write_png_rgb(os.path.join(tex_dir, "tex_cliff_rock.png"), size, size, buf)

    # 3. Arid Sandy Steppe & Dry Yellow Sand with Sparse Scrub (tex_pine_grass.png)
    buf = bytearray(size * size * 3)
    idx = 0
    for y in range(size):
        v = y / size
        for x in range(size):
            u = x / size
            patch = fbm_tile(u, v, 6, 4, 303)
            dune = 0.5 + 0.5 * math.sin((u * 14.0 + v * 6.0 + patch * 3.5) * math.pi)
            grain = (hash2d(x, y, 404) - 0.5) * 0.12
            # Sparse dry olive-sage scrub only in small pockets; mostly warm desert sand!
            scrub_mix = max(0.0, (patch - 0.62) * 2.1)
            shade = 0.80 + 0.26 * patch + 0.07 * dune + grain
            r = (188 * (1.0 - scrub_mix) + 126 * scrub_mix) * shade
            g = (156 * (1.0 - scrub_mix) + 124 * scrub_mix) * shade
            b = (102 * (1.0 - scrub_mix) + 74 * scrub_mix) * shade
            buf[idx] = clamp_byte(r)
            buf[idx + 1] = clamp_byte(g)
            buf[idx + 2] = clamp_byte(b)
            idx += 3
    write_png_rgb(os.path.join(tex_dir, "tex_pine_grass.png"), size, size, buf)

    # 4. Sun-Baked Sandy-Ochre Ancient Fortress Stone Masonry (tex_fortress_brick.png)
    buf = bytearray(size * size * 3)
    rows = 16
    cols = 8
    row_h = size // rows
    col_w = size // cols
    idx = 0
    for y in range(size):
        r_idx = y // row_h
        ry = y % row_h
        offset_x = (col_w // 2) if (r_idx % 2 == 1) else 0
        for x in range(size):
            sx = (x + offset_x) % size
            c_idx = sx // col_w
            cx = sx % col_w
            is_mortar = (ry < 3) or (cx < 3)
            brick_var = 0.84 + 0.28 * hash2d(c_idx, r_idx, 505)
            grain = fbm_tile(x / size, y / size, 12, 3, 606) * 0.22
            if is_mortar:
                # Dusty sandy mortar joints
                val = 74 + int(grain * 42)
                buf[idx] = clamp_byte(val * 1.15)
                buf[idx + 1] = clamp_byte(val * 1.00)
                buf[idx + 2] = clamp_byte(val * 0.78)
            else:
                sh = brick_var + grain - 0.08
                buf[idx] = clamp_byte(148 * sh)
                buf[idx + 1] = clamp_byte(132 * sh)
                buf[idx + 2] = clamp_byte(106 * sh)
            idx += 3
    write_png_rgb(os.path.join(tex_dir, "tex_fortress_brick.png"), size, size, buf)

    # 5. Dusty Weathered Chinese Pavilion Dark Roof Tiles (tex_roof_tiles.png)
    buf = bytearray(size * size * 3)
    idx = 0
    for y in range(size):
        tile_row = (y % 32) / 32.0
        row_shadow = 0.72 + 0.28 * tile_row
        for x in range(size):
            u = x / size
            ridge = 0.5 + 0.5 * math.cos(u * math.pi * 32.0)
            dust = (1.0 - ridge) * 0.16
            sh = (0.58 + 0.44 * ridge) * row_shadow
            buf[idx] = clamp_byte((58 + 70 * dust) * sh)
            buf[idx + 1] = clamp_byte((60 + 58 * dust) * sh)
            buf[idx + 2] = clamp_byte((64 + 34 * dust) * sh)
            idx += 3
    write_png_rgb(os.path.join(tex_dir, "tex_roof_tiles.png"), size, size, buf)

    # 6. Sun-Bleached Weathered Ancient War Timber (tex_ancient_wood.png)
    buf = bytearray(size * size * 3)
    idx = 0
    for y in range(size):
        v = y / size
        plank_seam = 0.55 if (y % 64 < 3) else 1.0
        for x in range(size):
            u = x / size
            grain = fbm_tile(u * 0.25, v * 2.0, 8, 4, 808)
            rings = 0.5 + 0.5 * math.sin((v * 22.0 + grain * 4.0) * math.pi)
            sh = (0.74 + 0.28 * grain + 0.12 * rings) * plank_seam
            buf[idx] = clamp_byte(126 * sh)
            buf[idx + 1] = clamp_byte(86 * sh)
            buf[idx + 2] = clamp_byte(48 * sh)
            idx += 3
    write_png_rgb(os.path.join(tex_dir, "tex_ancient_wood.png"), size, size, buf)


if __name__ == "__main__":
    proj = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    generate_all_terrain_textures(os.path.join(proj, "Assets", "Resources", "Textures"))
