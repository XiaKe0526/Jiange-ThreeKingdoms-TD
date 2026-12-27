import bpy
import bmesh
import json
import math
import os
import random
from mathutils import Vector, Matrix


PROJECT_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MODELS_DIR = os.path.join(PROJECT_ROOT, "Assets", "Resources", "Models")
CONFIG_DIR = os.path.join(PROJECT_ROOT, "Assets", "Resources", "Config")
BLEND_DIR = os.path.join(PROJECT_ROOT, "BlenderSource", "BlendFiles")

os.makedirs(MODELS_DIR, exist_ok=True)
os.makedirs(CONFIG_DIR, exist_ok=True)
os.makedirs(BLEND_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete(use_global=False)
    for block in list(bpy.data.meshes):
        if block.users == 0:
            bpy.data.meshes.remove(block)
    for mat in list(bpy.data.materials):
        if mat.users == 0:
            bpy.data.materials.remove(mat)


def make_mat(name, rgba, metallic=0.1, roughness=0.7):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    mat.diffuse_color = rgba
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = rgba
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
    return mat


def assign_mat(obj, mat):
    if len(obj.data.materials) == 0:
        obj.data.materials.append(mat)
    else:
        obj.data.materials[0] = mat


def set_smooth_shading(obj):
    if obj and obj.type == 'MESH' and obj.data:
        for p in obj.data.polygons:
            p.use_smooth = True


def add_box(name, size_xyz, loc_xyz, mat, parent=None, rot_xyz=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc_xyz, rotation=rot_xyz)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = size_xyz
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign_mat(obj, mat)
    if parent:
        obj.parent = parent
    return obj


def add_cyl(name, radius, depth, loc_xyz, mat, vertices=16, parent=None, rot_xyz=(0, 0, 0)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=loc_xyz, rotation=rot_xyz)
    obj = bpy.context.active_object
    obj.name = name
    assign_mat(obj, mat)
    if parent:
        obj.parent = parent
    return obj


def add_cone(name, r1, r2, depth, loc_xyz, mat, vertices=16, parent=None, rot_xyz=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=vertices, radius1=r1, radius2=r2, depth=depth, location=loc_xyz, rotation=rot_xyz)
    obj = bpy.context.active_object
    obj.name = name
    assign_mat(obj, mat)
    if parent:
        obj.parent = parent
    return obj


def add_sphere(name, radius, loc_xyz, mat, parent=None, scale_xyz=(1, 1, 1), segments=16, rings=12):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=radius, location=loc_xyz)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale_xyz
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign_mat(obj, mat)
    if parent:
        obj.parent = parent
    return obj


def add_marker(name, loc_xyz, parent=None):
    empty = bpy.data.objects.new(name, None)
    empty.empty_display_size = 0.5
    empty.location = loc_xyz
    bpy.context.collection.objects.link(empty)
    if parent:
        empty.parent = parent
    return empty


def export_fbx_and_blend(filename_base):
    blend_path = os.path.join(BLEND_DIR, filename_base + ".blend")
    fbx_path = os.path.join(MODELS_DIR, filename_base + ".fbx")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
        use_selection=False,
        apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',
        axis_up='Y',
        bake_space_transform=True,
        object_types={'EMPTY', 'MESH'},
        path_mode='AUTO'
    )
    print(f"Exported FBX: {fbx_path}")


# ==============================================================================
# HELPER: ORGANIC HIGH-POLY ANCIENT PINE/CYPRESS TREE & SANDSTONE BOULDERS
# ==============================================================================
def add_curved_tube_mesh(bm, points, radii, radial_segs=14, bark_amp=0.0, rng=None, mat_idx=0):
    """Build a smooth multi-ring tapered organic tube (trunk, root, or branch) into a BMesh."""
    rings = []
    n_pts = len(points)
    for i, (pt, rad) in enumerate(zip(points, radii)):
        p = Vector(pt)
        if i == 0:
            tangent = (Vector(points[1]) - p).normalized()
        elif i == n_pts - 1:
            tangent = (p - Vector(points[i - 1])).normalized()
        else:
            tangent = (Vector(points[i + 1]) - Vector(points[i - 1])).normalized()

        ref = Vector((0, 0, 1)) if abs(tangent.z) < 0.92 else Vector((1, 0, 0))
        side_a = tangent.cross(ref).normalized()
        side_b = tangent.cross(side_a).normalized()

        ring = []
        for s in range(radial_segs):
            ang = (2.0 * math.pi * s) / radial_segs
            flute = 1.0
            if bark_amp > 0.0:
                flute += bark_amp * math.sin(ang * 4.0 + i * 0.7)
                if rng is not None:
                    flute += (rng.random() - 0.5) * bark_amp * 0.6
            r_eff = max(0.015, rad * flute)
            v_pos = p + (side_a * math.cos(ang) + side_b * math.sin(ang)) * r_eff
            ring.append(bm.verts.new(v_pos))
        rings.append(ring)

    for i in range(n_pts - 1):
        r0 = rings[i]
        r1 = rings[i + 1]
        for s in range(radial_segs):
            sn = (s + 1) % radial_segs
            f = bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
            f.material_index = mat_idx
            f.smooth = True

    # Cap tip
    tip_center = bm.verts.new(Vector(points[-1]))
    last_ring = rings[-1]
    for s in range(radial_segs):
        sn = (s + 1) % radial_segs
        f = bm.faces.new((last_ring[s], last_ring[sn], tip_center))
        f.material_index = mat_idx
        f.smooth = True


def add_foliage_pad_to_bm(bm, center, rx, ry, rz, subdivisions, rng, mat_idx):
    """Build a sculpted, vertex-displaced multi-poly Chinese pine/cypress cloud foliage pad."""
    ret = bmesh.ops.create_icosphere(bm, subdivisions=subdivisions, radius=1.0)
    verts = ret["verts"]
    cx, cy, cz = center
    rot_z = rng.uniform(0, math.pi * 2.0)
    ca, sa = math.cos(rot_z), math.sin(rot_z)

    for v in verts:
        x, y, z = v.co.x, v.co.y, v.co.z
        # Flatten underside slightly like classic ancient Chinese pine boughs ("迎客松")
        if z < 0.0:
            z *= 0.58
        # Organic multi-lobe needle cluster silhouette
        lobe = (
            1.0
            + 0.20 * math.sin(math.atan2(y, x) * 5.0 + z * 3.0)
            + 0.14 * math.cos(math.atan2(y, x) * 3.0 - z * 4.5)
            + (rng.random() - 0.5) * 0.16
        )
        lx = x * rx * lobe
        ly = y * ry * lobe
        lz = z * rz * lobe
        wx = cx + lx * ca - ly * sa
        wy = cy + lx * sa + ly * ca
        wz = cz + lz
        v.co = Vector((wx, wy, wz))

    for v in verts:
        for f in v.link_faces:
            f.material_index = mat_idx
            f.smooth = True


def build_detailed_ancient_tree(name, loc_xyz, scale, seed, mat_trunk, mat_canopy_dark, mat_canopy_light, parent=None):
    """High-polygon (~2,000 tris) gnarled ancient pine / cliff cypress tree with roots, limbs & layered canopies."""
    rng = random.Random(seed)
    bm = bmesh.new()

    height = rng.uniform(3.9, 5.4) * scale
    lean_x = rng.uniform(-0.55, 0.55) * scale
    lean_y = rng.uniform(-0.55, 0.55) * scale
    base_r = 0.30 * scale

    # 1. Curved multi-ring main trunk (embedded -0.45m below surface so never floats on slopes)
    trunk_pts = []
    trunk_rads = []
    n_rings = 8
    for i in range(n_rings):
        t = i / (n_rings - 1)
        z = -0.45 * scale + t * (height + 0.45 * scale)
        sway_x = lean_x * (t ** 1.4) + 0.22 * scale * math.sin(t * math.pi * 1.6)
        sway_y = lean_y * (t ** 1.4) + 0.18 * scale * math.cos(t * math.pi * 1.3)
        # Flared base tapering organically to crown
        flare = 1.42 if i == 0 else (1.16 if i == 1 else 1.0)
        rad = base_r * flare * ((1.0 - 0.78 * t) ** 0.9)
        trunk_pts.append((sway_x, sway_y, z))
        trunk_rads.append(rad)

    add_curved_tube_mesh(bm, trunk_pts, trunk_rads, radial_segs=14, bark_amp=0.12, rng=rng, mat_idx=0)

    # 2. 4 Exposed gnarled surface roots gripping the sandstone slope
    for r_idx in range(4):
        ang = r_idx * (math.pi * 0.5) + rng.uniform(-0.35, 0.35)
        dx, dy = math.cos(ang), math.sin(ang)
        r_pts = [
            (dx * 0.10 * scale, dy * 0.10 * scale, 0.42 * scale),
            (dx * 0.48 * scale, dy * 0.48 * scale, 0.12 * scale),
            (dx * 0.88 * scale, dy * 0.88 * scale, -0.30 * scale),
        ]
        r_rads = [0.16 * scale, 0.10 * scale, 0.04 * scale]
        add_curved_tube_mesh(bm, r_pts, r_rads, radial_segs=8, bark_amp=0.08, rng=rng, mat_idx=0)

    # 3. 5-6 Sweeping primary & secondary limbs + rich tiered cloud foliage pads
    num_branches = 6
    golden_ang = 2.39996
    for b in range(num_branches):
        t_attach = 0.44 + 0.44 * (b / (num_branches - 1))
        idx_f = t_attach * (n_rings - 1)
        idx0 = min(n_rings - 2, int(idx_f))
        frac = idx_f - idx0
        p0 = Vector(trunk_pts[idx0]).lerp(Vector(trunk_pts[idx0 + 1]), frac)

        ang = b * golden_ang + rng.uniform(-0.28, 0.28)
        b_len = rng.uniform(1.35, 2.25) * scale * (1.18 - 0.42 * (b / num_branches))
        b_rise = rng.uniform(0.32, 0.78) * scale
        dx, dy = math.cos(ang), math.sin(ang)

        mid_pt = p0 + Vector((dx * b_len * 0.52, dy * b_len * 0.52, b_rise * 0.65))
        end_pt = p0 + Vector((dx * b_len, dy * b_len, b_rise))
        b_rads = [0.12 * scale * (1.0 - 0.3 * t_attach), 0.075 * scale, 0.032 * scale]
        add_curved_tube_mesh(bm, [tuple(p0), tuple(mid_pt), tuple(end_pt)], b_rads, radial_segs=9, bark_amp=0.06, rng=rng, mat_idx=0)

        # Two overlapping sculpted foliage pads per branch (dark inner + lighter sunlit crown)
        pad_r = rng.uniform(0.85, 1.25) * scale * (1.08 - 0.25 * (b / num_branches))
        add_foliage_pad_to_bm(bm, tuple(end_pt + Vector((0, 0, 0.22 * scale))), pad_r, pad_r * 0.88, pad_r * 0.46, 2, rng, 1)
        sub_offset = Vector((dx * 0.36 * scale, dy * 0.36 * scale, 0.42 * scale))
        add_foliage_pad_to_bm(bm, tuple(end_pt + sub_offset), pad_r * 0.74, pad_r * 0.68, pad_r * 0.38, 2, rng, 2)

    # 4. Lush Crown Top Canopies (3 tiered sculpted clusters)
    top_pt = Vector(trunk_pts[-1])
    add_foliage_pad_to_bm(bm, tuple(top_pt + Vector((0.0, 0.0, 0.25 * scale))), 1.48 * scale, 1.35 * scale, 0.64 * scale, 2, rng, 1)
    add_foliage_pad_to_bm(bm, tuple(top_pt + Vector((0.25 * scale, -0.18 * scale, 0.65 * scale))), 1.12 * scale, 1.02 * scale, 0.52 * scale, 2, rng, 2)
    add_foliage_pad_to_bm(bm, tuple(top_pt + Vector((-0.28 * scale, 0.22 * scale, 0.48 * scale))), 0.96 * scale, 0.90 * scale, 0.46 * scale, 2, rng, 1)

    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    # Planar/cylindrical UVs so Unity textures map cleanly onto bark & foliage
    uv_layer = mesh.uv_layers.new(name="UVMap")
    for poly in mesh.polygons:
        poly.use_smooth = True
        for loop_idx in poly.loop_indices:
            v = mesh.vertices[mesh.loops[loop_idx].vertex_index].co
            uv_layer.data[loop_idx].uv = ((v.x + v.y) * 0.45, v.z * 0.45)

    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc_xyz
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat_trunk)
    obj.data.materials.append(mat_canopy_dark)
    obj.data.materials.append(mat_canopy_light)
    if parent:
        obj.parent = parent
    return obj


def build_sandstone_rock(name, loc_xyz, scale_xyz, seed, mat_rock, parent=None):
    """High-detail stratified sandstone boulder / rock outcrop for desert canyon silhouettes."""
    rng = random.Random(seed)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0)
    for v in bm.verts:
        x, y, z = v.co.x, v.co.y, v.co.z
        # Angular wind-carved sandstone facets & horizontal strata ledges
        strata = 0.14 * math.sin(z * 7.5 + x * 2.2)
        crag = 1.0 + strata + 0.18 * math.sin(x * 3.8 + y * 4.1) + (rng.random() - 0.5) * 0.14
        if z < -0.25:
            z *= 0.65  # Broad planted base
        v.co = Vector((x * scale_xyz[0] * crag, y * scale_xyz[1] * crag, z * scale_xyz[2] * crag))

    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    uv_layer = mesh.uv_layers.new(name="UVMap")
    for poly in mesh.polygons:
        poly.use_smooth = True
        for loop_idx in poly.loop_indices:
            v = mesh.vertices[mesh.loops[loop_idx].vertex_index].co
            uv_layer.data[loop_idx].uv = ((v.x + v.y) * 0.35, v.z * 0.35)

    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc_xyz
    obj.rotation_euler = (rng.uniform(-0.12, 0.12), rng.uniform(-0.12, 0.12), rng.uniform(0, math.pi * 2))
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat_rock)
    if parent:
        obj.parent = parent
    return obj


# ==============================================================================
# 1. WINDING SANDY MOUNTAIN ROAD + HIGH CLIFF AMBUSH + CENTRAL GATE PASS + JIANGE
# ==============================================================================
def road_y(x):
    """Winding S-curve road Y(x) in Blender XY ground plane (X from -48 left to +42 right)."""
    if x <= -31.5:
        # Straight military approach road exiting directly out of Cao Wei Camp Gatehouse
        return 0.525
    elif x < -2.0:
        t = (x + 2.0) / -28.0
        t_clamped = max(0.0, min(1.0, t))
        envelope = math.sin(math.pi * min(1.0, (x + 34.0) / 32.0)) if x > -34.0 else 0.0
        return 6.8 * math.sin(t_clamped * 2.1 * math.pi) * max(0.25, envelope)
    elif x <= 3.0:
        return 0.0
    else:
        t = (x - 3.0) / 33.0
        return 4.6 * math.sin(t * 1.65 * math.pi)


MOUNTAIN_AMBUSH_PLATFORMS = [
    (-25.0, road_y(-25.0) + 5.6, 3.8, 2.7),
    (-20.0, road_y(-20.0) - 5.6, 3.8, 2.7),
    (-15.5, road_y(-15.5) + 5.8, 4.0, 2.7),
    (-11.0, road_y(-11.0) - 5.5, 4.0, 2.7),
    (-7.0,  road_y(-7.0)  + 5.4, 3.8, 2.6),
    (-4.5,  road_y(-4.5)  - 5.4, 3.8, 2.6),
]

JIANGE_AMBUSH_PLATFORMS = [
    (17.5, road_y(17.5) + 5.2, 3.6, 2.5),
    (22.0, road_y(22.0) - 5.2, 3.6, 2.5),
    (27.0, road_y(27.0) + 5.2, 3.8, 2.5),
    (31.5, road_y(31.5) - 5.0, 3.8, 2.5),
]

ALL_PLATFORMS = MOUNTAIN_AMBUSH_PLATFORMS + JIANGE_AMBUSH_PLATFORMS


def eval_terrain_height_and_type(vx, vy):
    """Exact height & material type function used for mesh vertices AND exact tree/rock/decor placement!"""
    ry = road_y(vx)
    dist_road = abs(vy - ry)

    for px, py, pz, pr in ALL_PLATFORMS:
        if math.hypot(vx - px, vy - py) <= pr:
            return pz, 3

    # 1. Flat compacted winding sandy mountain road ALWAYS flat at 0.0 (zero clipping, zero spikes!)
    if dist_road <= 2.35:
        return 0.0, 0

    # 2. Spacious flat sandy Cao Wei Military Camp plateau on far left (ZERO tent/tower burial!)
    if vx <= -31.8 and abs(vy - 0.525) <= 10.6:
        return 0.0, (0 if dist_road <= 3.4 else 2)
    elif -31.8 < vx <= -28.8 and abs(vy - 0.525) <= 10.6:
        # Smooth sand slope blending out of the Wei Camp clearing into the mountain valley
        blend = max(0.0, min(1.0, (vx + 31.8) / 3.0))
        blend_s = blend * blend * (3.0 - 2.0 * blend)
        if dist_road <= 4.35:
            t = max(0.0, min(1.0, (dist_road - 2.35) / 2.0))
            smooth_t = t * t * (3.0 - 2.0 * t)
            target_h = smooth_t * 3.8
        else:
            target_h = 3.8 + 1.8 * min(1.0, (dist_road - 4.35) / 5.8)
        return max(0.0, target_h * blend_s), (1 if blend_s > 0.35 else 2)
    elif vx <= -30.5 and 10.6 < abs(vy - 0.525) <= 13.0:
        # Smooth rim slope strictly OUTSIDE the flat camp plateau (clamped [0..1] -> max 3.9m!)
        rim_t = max(0.0, min(1.0, (abs(vy - 0.525) - 10.6) / 2.4))
        rim_s = rim_t * rim_t * (3.0 - 2.0 * rim_t)
        return max(0.0, rim_s * 3.9), 1
    elif 2.2 <= vx <= 13.5 and dist_road <= 5.5:
        # Inner city sandy courtyard just behind City Gate
        return 0.0, (0 if dist_road <= 2.4 else 2)
    elif dist_road <= 4.35:
        # Sculpted sandstone cliff slope with subtle wind-eroded strata ledges
        t = (dist_road - 2.35) / (4.35 - 2.35)
        smooth_t = t * t * (3.0 - 2.0 * t)
        ridge_base = 3.9 if (vx < -2.5 or vx > 14.5) else 1.55
        undulation = (
            0.48 * math.sin(vx * 0.42) * math.cos(vy * 0.48)
            + 0.22 * math.sin(vx * 0.95 + vy * 0.72)
        )
        raw_h = smooth_t * max(0.55, ridge_base + undulation)
        # Subtle canyon sandstone strata terrace step
        strata = 0.14 * math.sin(raw_h * 3.1) * smooth_t
        return max(0.0, raw_h + strata), 1
    else:
        # High arid sandstone mesas & dunes on Left (Shu Road) & Right (Jiange Canyon)
        if vx < -2.5:
            base_h = 4.0 + 2.1 * min(1.0, (dist_road - 4.35) / 5.8)
        elif vx > 14.5:
            base_h = 4.5 + 2.8 * min(1.0, (dist_road - 4.35) / 5.2)
        else:
            base_h = 1.75 + 1.65 * min(1.0, (dist_road - 4.35) / 6.0)
        ridge_noise = (
            0.65 * math.sin(vx * 0.35 + 0.5) * math.cos(vy * 0.41)
            + 0.30 * math.cos(vx * 0.78 - vy * 0.62)
            + 0.15 * math.sin(vx * 1.45 + vy * 1.15)
        )
        vz = max(0.85, base_h + ridge_noise)
        # Mesa top sandy scrub vs steeper cliff face
        vtype = 2 if vz > 4.05 else 1
        return vz, vtype


def build_terrain():
    clear_scene()
    root = add_marker("Terrain_JiangePass_Root", (0, 0, 0))

    # Warm sandy desert-pass Three Kingdoms material palette
    mat_road = make_mat("Mat_MountainRoadSand", (0.76, 0.63, 0.41, 1.0), 0.02, 0.93)
    mat_cliff = make_mat("Mat_CliffRockSandstone", (0.62, 0.49, 0.33, 1.0), 0.04, 0.88)
    mat_steppe = make_mat("Mat_SandySteppeScrub", (0.72, 0.60, 0.39, 1.0), 0.02, 0.90)
    mat_plat = make_mat("Mat_AmbushPlatform", (0.56, 0.47, 0.36, 1.0), 0.06, 0.82)
    mat_wall = make_mat("Mat_FortressStone", (0.54, 0.48, 0.39, 1.0), 0.08, 0.80)
    mat_wood = make_mat("Mat_AncientTimber", (0.42, 0.28, 0.15, 1.0), 0.04, 0.84)
    mat_roof = make_mat("Mat_DarkTileRoof", (0.20, 0.21, 0.22, 1.0), 0.18, 0.68)
    mat_tent = make_mat("Mat_WeiCampTent", (0.22, 0.26, 0.36, 1.0), 0.06, 0.80)
    mat_boulder = make_mat("Mat_SandstoneBoulder", (0.58, 0.45, 0.30, 1.0), 0.04, 0.86)
    mat_bronze = make_mat("Mat_BrazierBronze", (0.45, 0.35, 0.20, 1.0), 0.78, 0.42)
    mat_ember = make_mat("Mat_BrazierEmber", (1.0, 0.42, 0.08, 1.0), 0.0, 0.4)

    # Higher-resolution terrain mesh extending to x=-48 for full fortified Cao Wei Military Camp!
    nx, ny = 320, 154
    x_min, x_max = -48.0, 42.0
    y_min, y_max = -18.5, 18.5

    verts = []
    vert_types = []

    for iy in range(ny + 1):
        vy = y_min + (y_max - y_min) * (iy / ny)
        for ix in range(nx + 1):
            vx = x_min + (x_max - x_min) * (ix / nx)
            vz, vtype = eval_terrain_height_and_type(vx, vy)
            verts.append((vx, vy, vz))
            vert_types.append(vtype)

    faces = []
    face_mats = []
    stride = nx + 1
    for iy in range(ny):
        for ix in range(nx):
            i0 = iy * stride + ix
            i1 = i0 + 1
            i2 = i0 + stride + 1
            i3 = i0 + stride
            faces.append((i0, i1, i2, i3))
            types = (vert_types[i0], vert_types[i1], vert_types[i2], vert_types[i3])
            if all(t == 3 for t in types):
                face_mats.append(3)
            elif any(t == 0 for t in types) and all(t in (0, 2) for t in types):
                face_mats.append(0)
            elif types.count(1) >= 2:
                face_mats.append(1)
            elif types.count(2) >= 2:
                face_mats.append(2)
            else:
                face_mats.append(0)

    mesh = bpy.data.meshes.new("JiangeTerrainMesh")
    mesh.from_pydata(verts, [], faces)
    mesh.update()

    uv_layer = mesh.uv_layers.new(name="UVMap")
    for poly in mesh.polygons:
        poly.use_smooth = True
        for loop_idx in poly.loop_indices:
            v_idx = mesh.loops[loop_idx].vertex_index
            vx, vy, vz = verts[v_idx]
            uv_layer.data[loop_idx].uv = ((vx + 42.0) * 0.22, (vy + 18.0) * 0.22 + vz * 0.14)

    terrain_obj = bpy.data.objects.new("JiangeTerrainMesh", mesh)
    bpy.context.collection.objects.link(terrain_obj)
    terrain_obj.parent = root

    for m in (mat_road, mat_cliff, mat_steppe, mat_plat):
        terrain_obj.data.materials.append(m)

    for poly, m_idx in zip(terrain_obj.data.polygons, face_mats):
        poly.material_index = m_idx

    # Build Ambush Platform Wooden Parapets, Crossbeams, Support Pillars & War Braziers
    for idx, (px, py, pz, pr) in enumerate(ALL_PLATFORMS):
        add_cyl(f"AmbushDeck_{idx}", pr * 0.94, 0.26, (px, py, pz - 0.09), mat_plat, vertices=24, parent=root)
        for ang_i in range(6):
            ang = ang_i * (math.pi / 3.0)
            sx = px + math.cos(ang) * (pr * 0.74)
            sy = py + math.sin(ang) * (pr * 0.74)
            add_cyl(f"AmbushPillar_{idx}_{ang_i}", 0.14, pz, (sx, sy, pz * 0.5), mat_wood, vertices=10, parent=root)
        rail_side = 0.76 * pr if py < road_y(px) else -0.76 * pr
        add_box(f"AmbushRail_{idx}", (pr * 1.45, 0.16, 0.48), (px, py + rail_side, pz + 0.24), mat_wood, parent=root)
        # Small bronze watchfire brazier on edge of ambush platform
        bx = px + pr * 0.55
        by = py + rail_side * 0.85
        add_cyl(f"AmbushBrazierStand_{idx}", 0.16, 0.48, (bx, by, pz + 0.24), mat_bronze, vertices=10, parent=root)
        add_cone(f"AmbushBrazierBowl_{idx}", 0.16, 0.28, 0.22, (bx, by, pz + 0.54), mat_bronze, vertices=12, parent=root)
        add_sphere(f"AmbushBrazierEmber_{idx}", 0.18, (bx, by, pz + 0.62), mat_ember, parent=root, scale_xyz=(1.0, 1.0, 0.55))

    # Build Central Flanking Fortress Stone Walls at X = 0 (leaving central gate gap |Y| <= 2.9m)
    for side_idx, sign in enumerate((-1.0, 1.0)):
        wall_cy = sign * 10.4
        add_box(f"CentralCityWall_{side_idx}", (2.8, 14.8, 5.2), (0.0, wall_cy, 2.6), mat_wall, parent=root)
        # Stone buttresses along front of fortress wall for stronger silhouette
        for b_i in range(4):
            by = sign * (4.8 + b_i * 3.8)
            add_box(f"WallButtress_{side_idx}_{b_i}", (0.65, 0.85, 4.8), (-1.55, by, 2.4), mat_wall, parent=root)
        for c in range(7):
            cy = sign * (4.2 + c * 1.95)
            add_box(f"WallMerlon_{side_idx}_{c}", (0.55, 0.95, 0.72), (-1.12, cy, 5.56), mat_wall, parent=root)

    # Gate Top Command Terraces flanking central pavilion at Z = 5.25m
    add_box("GateTopDeck_N", (3.1, 2.4, 0.5), (0.0, 3.55, 5.00), mat_wall, parent=root)
    add_box("GateTopDeck_S", (3.1, 2.4, 0.5), (0.0, -3.55, 5.00), mat_wall, parent=root)

    # ==========================================================================
    # FULL FORTIFIED CAO WEI MILITARY CAMP ("曹魏大营" on Far Left: X = -44.5 .. -32.8)
    # ==========================================================================
    mat_wei_banner = make_mat("Mat_WeiCampBanner", (0.12, 0.19, 0.34, 1.0), 0.12, 0.72)
    mat_wei_gold = make_mat("Mat_WeiCampGold", (0.82, 0.66, 0.28, 1.0), 0.85, 0.32)
    mat_crate = make_mat("Mat_CampSupplyWood", (0.48, 0.33, 0.18, 1.0), 0.04, 0.86)
    camp_cy = 0.525

    # 1) Open Fortified Wooden Camp Entrance flanked by Twin Gate Watchtowers at X = -33.2
    # (Center roadway kept completely open with NO middle archway beam so units & rams march cleanly without clipping!)
    gate_x = -33.2
    for sign, tag in ((1.0, "N"), (-1.0, "S")):
        ty = camp_cy + sign * 4.15
        # Flanking Timber Gate Watchtowers (clear 6.2m open central roadway!)
        add_box(f"WeiCampGateTowerBase_{tag}", (2.1, 1.9, 4.2), (gate_x, ty, 2.1), mat_wood, parent=root)
        add_box(f"WeiCampGateTowerDeck_{tag}", (2.45, 2.25, 0.34), (gate_x, ty, 4.35), mat_wood, parent=root)
        add_cone(f"WeiCampGateTowerRoof_{tag}", 1.95, 0.25, 1.40, (gate_x, ty, 5.22), mat_roof, vertices=4, parent=root, rot_xyz=(0, 0, math.pi / 4))
        for ox in (-0.80, 0.80):
            for oy in (-0.72, 0.72):
                add_cyl(f"WeiTowerPost_{tag}_{ox:.1f}_{oy:.1f}", 0.11, 4.4, (gate_x + ox, ty + oy, 2.2), mat_wood, vertices=8, parent=root)
        # War Brazier flaming cleanly outside each gate flank
        add_cyl(f"WeiGateBrazier_{tag}", 0.22, 0.55, (gate_x + 1.35, camp_cy + sign * 3.05, 0.28), mat_bronze, vertices=10, parent=root)
        add_cone(f"WeiGateBrazierBowl_{tag}", 0.20, 0.38, 0.28, (gate_x + 1.35, camp_cy + sign * 3.05, 0.66), mat_bronze, vertices=12, parent=root)
        add_sphere(f"WeiGateBrazierFire_{tag}", 0.26, (gate_x + 1.35, camp_cy + sign * 3.05, 0.78), mat_ember, parent=root, scale_xyz=(1.0, 1.0, 0.65))

    # 2) Enclosed Perimeter Wooden Palisade Walls (East front flanks, North, South, West rear)
    for sign, tag in ((1.0, "N"), (-1.0, "S")):
        for st_i in range(7):
            sy = camp_cy + sign * (5.35 + st_i * 0.65)
            add_cone(f"WeiFrontStake_{tag}_{st_i}", 0.16, 0.04, 2.35, (gate_x, sy, 1.15), mat_wood, vertices=8, parent=root)
        add_box(f"WeiFrontRail_{tag}", (0.24, 4.2, 0.26), (gate_x, camp_cy + sign * 7.35, 1.25), mat_wood, parent=root)

    for side_name, py_val in (("N", camp_cy + 9.4), ("S", camp_cy - 9.4)):
        for st_i in range(18):
            sx = -44.2 + st_i * 0.64
            add_cone(f"WeiPalisadeStake_{side_name}_{st_i}", 0.17, 0.04, 2.25, (sx, py_val, 1.10), mat_wood, vertices=8, parent=root)
        add_box(f"WeiPalisadeRail_{side_name}", (11.4, 0.24, 0.26), (-38.7, py_val, 1.18), mat_wood, parent=root)

    for st_i in range(30):
        sy = (camp_cy - 9.2) + st_i * 0.63
        add_cone(f"WeiRearStake_{st_i}", 0.17, 0.04, 2.35, (-44.2, sy, 1.15), mat_wood, vertices=8, parent=root)
    add_box("WeiRearRail", (0.24, 18.8, 0.26), (-44.2, camp_cy, 1.22), mat_wood, parent=root)

    # 2 Rear Corner Watchtowers
    for sign, tag in ((1.0, "NW"), (-1.0, "SW")):
        wy = camp_cy + sign * 8.4
        add_cyl(f"WeiRearTowerLeg_{tag}", 0.95, 3.8, (-43.2, wy, 1.9), mat_wood, vertices=8, parent=root)
        add_cone(f"WeiRearTowerRoof_{tag}", 1.75, 0.15, 1.25, (-43.2, wy, 4.4), mat_roof, vertices=6, parent=root)

    # 3) Grand Central Cao Wei Command Pavilion Tent ("中军主帅大帐") at X = -41.5, Y = camp_cy
    add_box("WeiCmdTentBase", (3.6, 5.4, 2.0), (-41.5, camp_cy, 1.0), mat_tent, parent=root)
    add_cone("WeiCmdTentRoof", 4.1, 0.25, 2.35, (-41.5, camp_cy, 3.15), mat_wei_banner, vertices=6, parent=root)
    add_sphere("WeiCmdTentFinial", 0.24, (-41.5, camp_cy, 4.42), mat_wei_gold, parent=root)
    mat_dark_interior = make_mat("Mat_CampShadowDoor", (0.04, 0.04, 0.06, 1.0), 0.0, 0.98)
    add_box("WeiCmdTentDoorway", (0.35, 2.6, 1.95), (-39.65, camp_cy, 0.98), mat_dark_interior, parent=root)

    # 4) 4 Flanking Soldier Barracks Tents & Supply Crates / War Drums inside the flat camp yard
    tent_coords = [(-39.6, camp_cy + 5.8, 2.2), (-39.6, camp_cy - 5.8, 2.2), (-36.0, camp_cy + 6.4, 1.95), (-36.0, camp_cy - 6.4, 1.95)]
    for idx_t, (tx, ty, tr) in enumerate(tent_coords):
        add_cone(f"WeiSoldierTent_{idx_t}", tr, 0.14, 2.65, (tx, ty, 1.32), mat_tent, vertices=8, parent=root)
        add_sphere(f"WeiTentKnob_{idx_t}", 0.12, (tx, ty, 2.72), mat_wei_gold, parent=root)

    for ci, (cx, cy) in enumerate([(-37.8, camp_cy + 3.6), (-37.2, camp_cy + 4.2), (-37.6, camp_cy - 3.6), (-35.4, camp_cy - 3.9)]):
        add_box(f"WeiSupplyCrate_{ci}", (0.85, 0.85, 0.72), (cx, cy, 0.36), mat_crate, parent=root, rot_xyz=(0, 0, ci * 0.45))
    add_cyl("WeiCampWarDrum", 0.62, 0.95, (-35.2, camp_cy + 3.8, 0.82), mat_wood, vertices=14, parent=root, rot_xyz=(0, math.pi / 2, 0))
    add_box("WeiCampDrumStand", (0.9, 0.8, 0.55), (-35.2, camp_cy + 3.8, 0.28), mat_wood, parent=root)

    # Build Jiange Final Pass Archway on Far Right (X = +36.5)
    jy = road_y(36.5)
    add_box("JiangeArch_PillarL", (1.6, 1.4, 5.4), (36.5, jy + 2.7, 2.7), mat_wall, parent=root)
    add_box("JiangeArch_PillarR", (1.6, 1.4, 5.4), (36.5, jy - 2.7, 2.7), mat_wall, parent=root)
    add_box("JiangeArch_Beam", (1.8, 7.2, 1.2), (36.5, jy, 5.6), mat_wood, parent=root)
    add_cone("JiangeArch_Roof", 4.6, 1.2, 1.6, (36.5, jy, 6.9), mat_roof, vertices=4, parent=root, rot_xyz=(0, 0, math.pi / 4))

    # Add Sculpted Sandstone Rock Outcrops & Boulders across Cliffs and Valley Shoulders
    boulder_specs = [
        (-45.5, 11.8, (2.2, 1.6, 1.5)), (-45.0, -11.5, (2.0, 1.5, 1.4)),
        (-34.5, 13.8, (1.8, 1.4, 1.3)), (-29.5, -11.8, (2.2, 1.5, 1.6)),
        (-26.8, -8.5, (1.4, 1.1, 0.9)), (-22.5, 9.8, (2.4, 1.7, 1.8)),
        (-18.2, 11.8, (1.9, 1.5, 1.4)), (-17.5, -10.2, (2.1, 1.6, 1.5)),
        (-13.0, -11.5, (2.5, 1.8, 1.7)), (-9.2, 12.6, (2.2, 1.6, 1.6)),
        (-5.5, 13.8, (1.7, 1.4, 1.3)),  (-3.8, -11.8, (2.0, 1.6, 1.5)),
        (5.5, 11.2, (1.9, 1.5, 1.4)),   (7.2, -10.8, (2.3, 1.6, 1.6)),
        (12.2, -9.5, (1.8, 1.4, 1.2)),  (14.0, 12.2, (2.5, 1.8, 1.8)),
        (18.5, -10.6, (2.4, 1.7, 1.7)), (21.5, 11.5, (2.6, 1.9, 1.9)),
        (25.2, -11.8, (2.2, 1.6, 1.7)), (29.5, 12.4, (2.7, 1.8, 2.0)),
        (33.8, -11.4, (2.4, 1.8, 1.9)), (37.5, 9.6, (2.2, 1.6, 1.8)),
        # Smaller roadside sandy rocks (strictly clear of road ribbon |y - ry| >= 3.2)
        (-28.0, 4.2, (0.75, 0.65, 0.48)), (-16.8, -5.0, (0.85, 0.70, 0.52)),
        (-8.6, -1.2, (0.72, 0.58, 0.45)), (6.5, -4.4, (0.90, 0.72, 0.55)),
        (15.2, -2.5, (0.82, 0.65, 0.50)), (24.5, 4.8, (0.88, 0.74, 0.56)),
    ]
    for bi, (bx, by, bscale) in enumerate(boulder_specs):
        bz, _ = eval_terrain_height_and_type(bx, by)
        build_sandstone_rock(f"SandstoneBoulder_{bi:02d}", (bx, by, bz + bscale[2] * 0.25), bscale, 1000 + bi * 37, mat_boulder, parent=root)

    # Add High-Polygon Gnarled Ancient Pines & Cliff Cypresses on Ridges (away from roads & platforms!)
    mat_trunk = make_mat("Mat_AncientTreeTrunkBark", (0.31, 0.20, 0.11, 1.0), 0.0, 0.92)
    mat_canopy_dark = make_mat("Mat_PineNeedlesCanopyDark", (0.18, 0.28, 0.14, 1.0), 0.0, 0.85)
    mat_canopy_light = make_mat("Mat_PineNeedlesCanopyLight", (0.32, 0.40, 0.20, 1.0), 0.0, 0.84)

    tree_specs = [
        (-45.8,  14.2, 1.12), (-45.2, -13.8, 1.15), (-37.5,  14.4, 1.10),
        (-36.0, -14.2, 1.14), (-28.0,  12.2, 1.22),
        (-23.0, -13.2, 1.10), (-19.2,  13.4, 1.18), (-14.2,  12.8, 1.24),
        (-13.8, -13.6, 1.05), ( -8.2, -12.6, 1.16), ( -4.2,  14.2, 1.08),
        (  5.8,  12.6, 1.14), (  7.8, -12.4, 1.18), ( 11.4,  13.8, 1.12),
        ( 13.5, -13.2, 1.20), ( 19.6,  12.8, 1.25), ( 22.8, -13.4, 1.16),
        ( 26.2, -12.2, 1.12), ( 29.8,  13.2, 1.22), ( 33.6,  11.4, 1.18),
        ( 35.2, -13.0, 1.14),
    ]
    for ti, (tx, ty, tscale) in enumerate(tree_specs):
        tz, _ = eval_terrain_height_and_type(tx, ty)
        build_detailed_ancient_tree(
            f"AncientPineTree_{ti:02d}",
            (tx, ty, tz),
            tscale,
            seed=2026 + ti * 73,
            mat_trunk=mat_trunk,
            mat_canopy_dark=mat_canopy_dark,
            mat_canopy_light=mat_canopy_light,
            parent=root,
        )

    # Create Exact Marker Child Empties & JSON Layout!
    road_waypoints = []
    num_wp = 40
    for i in range(num_wp + 1):
        wx = -38.5 + (75.0 * i / num_wp)  # -38.5 (inside Wei Camp!) -> +36.5 (Jiange Exit!)
        wy = road_y(wx)
        add_marker(f"Marker_RoadWP_{i:02d}", (wx, wy, 0.0), parent=root)
        road_waypoints.append({"x": round(wx, 3), "y": 0.0, "z": round(wy, 3)})

    # Marker_WeiCamp sits inside the fortified Cao Wei Camp behind the Camp Gatehouse (X=-33.2) so armies march OUT!
    add_marker("Marker_WeiCamp", (-38.5, road_y(-38.5), 0.0), parent=root)
    add_marker("Marker_WeiCampGate", (-33.2, road_y(-33.2), 0.0), parent=root)
    add_marker("Marker_CityGate", (0.0, 0.0, 0.0), parent=root)
    add_marker("Marker_JiangeExit", (36.5, road_y(36.5), 0.0), parent=root)

    m_ambush_json = []
    for i, (px, py, pz, pr) in enumerate(MOUNTAIN_AMBUSH_PLATFORMS):
        add_marker(f"Marker_MountainAmbush_{i}", (px, py, pz + 0.05), parent=root)
        m_ambush_json.append({"x": round(px, 3), "y": round(pz + 0.05, 3), "z": round(py, 3)})

    j_ambush_json = []
    for i, (px, py, pz, pr) in enumerate(JIANGE_AMBUSH_PLATFORMS):
        add_marker(f"Marker_JiangeAmbush_{i}", (px, py, pz + 0.05), parent=root)
        j_ambush_json.append({"x": round(px, 3), "y": round(pz + 0.05, 3), "z": round(py, 3)})

    gate_top_heroes = [(-0.20, 3.55, 5.26), (-0.20, -3.55, 5.26)]
    gate_hero_json = []
    for i, (hx, hy, hz) in enumerate(gate_top_heroes):
        add_marker(f"Marker_GateTopHero_{i}", (hx, hy, hz), parent=root)
        gate_hero_json.append({"x": round(hx, 3), "y": round(hz, 3), "z": round(hy, 3)})

    city_wall_slots = []
    for sign in (1.0, -1.0):
        for c in range(7):
            wy = sign * (5.1 + c * 1.75)
            city_wall_slots.append((-0.25, wy, 5.22))
    wall_slots_json = []
    for i, (wx, wy, wz) in enumerate(city_wall_slots):
        add_marker(f"Marker_CityWallSlot_{i:02d}", (wx, wy, wz), parent=root)
        wall_slots_json.append({"x": round(wx, 3), "y": round(wz, 3), "z": round(wy, 3)})

    ground_garrisons = [
        (8.5, road_y(8.5) + 1.1, 0.0),   (8.5, road_y(8.5) - 1.1, 0.0),
        (12.5, road_y(12.5) + 1.0, 0.0), (12.5, road_y(12.5) - 1.0, 0.0),
        (19.5, road_y(19.5) + 1.0, 0.0), (19.5, road_y(19.5) - 1.0, 0.0),
        (25.0, road_y(25.0) + 1.0, 0.0), (25.0, road_y(25.0) - 1.0, 0.0),
        (30.5, road_y(30.5) + 0.9, 0.0), (33.5, road_y(33.5) - 0.8, 0.0),
    ]
    garrison_json = []
    for i, (gx, gy, gz) in enumerate(ground_garrisons):
        add_marker(f"Marker_GroundGarrison_{i:02d}", (gx, gy, gz), parent=root)
        garrison_json.append({"x": round(gx, 3), "y": 0.0, "z": round(gy, 3)})

    # Exact surface-sampled markers for Ground Decor (Armor piles, Fallen Flags) & Wall-Base Barricades (拒马)
    armor_xy = [
        (-30.2, 4.6), (-30.5, -4.4), (-23.5, road_y(-23.5) + 2.85),
        (-16.5, road_y(-16.5) - 2.95), (-11.2, road_y(-11.2) + 2.85),
        (-5.2, 3.85), (-5.8, -2.55), (5.4, road_y(5.4) - 3.35),
        (9.6, road_y(9.6) - 3.45), (12.4, road_y(12.4) + 3.25),
        (21.2, road_y(21.2) + 2.90), (29.8, road_y(29.8) + 2.95),
    ]
    for i, (ax, ay) in enumerate(armor_xy):
        az, _ = eval_terrain_height_and_type(ax, ay)
        add_marker(f"Marker_DecorArmor_{i:02d}", (ax, ay, az), parent=root)

    flag_xy = [
        (-30.8, -5.2), (-26.5, road_y(-26.5) + 2.95), (-18.5, road_y(-18.5) + 2.90),
        (-13.2, road_y(-13.2) - 3.05), (-6.8, -2.40), (-3.6, 4.35),
        (4.6, road_y(4.6) - 3.25), (10.8, road_y(10.8) + 3.15),
        (16.4, road_y(16.4) - 3.00), (25.5, road_y(25.5) + 2.95),
    ]
    for i, (fx, fy) in enumerate(flag_xy):
        fz, _ = eval_terrain_height_and_type(fx, fy)
        add_marker(f"Marker_DecorFlag_{i:02d}", (fx, fy, fz), parent=root)

    # Wall-flank Cheval-de-Frise (拒马阵) below the North & South Fortress Walls (clearing AmbushPlatform 5!)
    wall_juma_xy = [
        (-2.45,  5.6), (-2.45,  8.1), (-2.45, 10.6), (-2.45, 13.1),
        (-2.45, -7.8), (-2.45, -10.3), (-2.45, -12.8),
    ]
    for i, (jx, jy_pos) in enumerate(wall_juma_xy):
        jz, _ = eval_terrain_height_and_type(jx, jy_pos)
        add_marker(f"Marker_WallJuma_{i:02d}", (jx, jy_pos, jz), parent=root)

    layout_data = {
        "weiCamp": {"x": -38.5, "y": 0.0, "z": round(road_y(-38.5), 3)},
        "cityGate": {"x": 0.0, "y": 0.0, "z": 0.0},
        "jiangeExit": {"x": 36.5, "y": 0.0, "z": round(road_y(36.5), 3)},
        "roadWaypoints": road_waypoints,
        "mountainAmbushSlots": m_ambush_json,
        "gateTopHeroSlots": gate_hero_json,
        "cityWallSlots": wall_slots_json,
        "jiangeAmbushSlots": j_ambush_json,
        "groundGarrisonSlots": garrison_json
    }
    with open(os.path.join(CONFIG_DIR, "terrain_layout.json"), "w", encoding="utf-8") as f:
        json.dump(layout_data, f, indent=2)

    export_fbx_and_blend("Terrain_JiangePass")


# ==============================================================================
# 2. CENTRAL CITY GATE (HP 20,000, WITH DOORS & DESTRUCTIBLE DEBRIS CHUNKS)
# ==============================================================================
def build_city_gate():
    clear_scene()
    root = add_marker("Prop_CityGate_Root", (0, 0, 0))

    mat_stone = make_mat("Mat_GateStone", (0.54, 0.48, 0.39, 1.0), 0.08, 0.82)
    mat_door = make_mat("Mat_GateCrimsonDoor", (0.42, 0.12, 0.09, 1.0), 0.14, 0.66)
    mat_gold = make_mat("Mat_GateBronzeStud", (0.82, 0.65, 0.28, 1.0), 0.85, 0.32)
    mat_wood = make_mat("Mat_GateTimber", (0.38, 0.24, 0.13, 1.0), 0.05, 0.78)
    mat_roof = make_mat("Mat_GateRoofTile", (0.18, 0.19, 0.21, 1.0), 0.22, 0.62)

    add_box("GatePillar_L", (3.0, 1.7, 5.2), (0.0, 2.75, 2.6), mat_stone, parent=root)
    add_box("GatePillar_R", (3.0, 1.7, 5.2), (0.0, -2.75, 2.6), mat_stone, parent=root)
    add_box("GateUpperLintels", (3.0, 7.2, 1.5), (0.0, 0.0, 4.75), mat_stone, parent=root)

    for py in (-2.4, -0.8, 0.8, 2.4):
        for px in (-0.9, 0.9):
            add_cyl(f"PavilionCol_{px:.1f}_{py:.1f}", 0.14, 1.8, (px, py, 6.4), mat_door, vertices=12, parent=root)
    add_box("PavilionCore", (1.5, 4.4, 1.5), (0.0, 0.0, 6.3), mat_wood, parent=root)
    add_cone("PavilionRoofLower", 4.2, 1.8, 1.1, (0.0, 0.0, 7.6), mat_roof, vertices=4, parent=root, rot_xyz=(0, 0, math.pi / 4))
    add_cone("PavilionRoofUpper", 3.1, 0.4, 1.0, (0.0, 0.0, 8.4), mat_roof, vertices=4, parent=root, rot_xyz=(0, 0, math.pi / 4))

    door_l = add_box("GateDoor_L", (0.38, 1.88, 3.95), (-0.1, 0.95, 1.98), mat_door, parent=root)
    door_r = add_box("GateDoor_R", (0.38, 1.88, 3.95), (-0.1, -0.95, 1.98), mat_door, parent=root)
    for r in range(3):
        for c in range(2):
            add_sphere(f"StudL_{r}_{c}", 0.08, (-0.30, 0.45 + c * 0.9, 0.9 + r * 1.0), mat_gold, parent=door_l)
            add_sphere(f"StudR_{r}_{c}", 0.08, (-0.30, -0.45 - c * 0.9, 0.9 + r * 1.0), mat_gold, parent=door_r)

    for d in range(8):
        dy = -1.4 + (d % 4) * 0.95
        dz = 0.8 + (d // 4) * 1.6
        m = mat_wood if d % 2 == 0 else mat_stone
        add_box(f"GateDebris_{d}", (0.45, 0.55, 0.35), (0.0, dy, dz), m, parent=root)

    export_fbx_and_blend("Prop_CityGate")


# ==============================================================================
# 3. FACTION BATTLE FLAGS ("魏" AND "蜀")
# ==============================================================================
def build_flag(faction_name, cloth_rgba, accent_rgba):
    clear_scene()
    root = add_marker(f"Prop_Flag_{faction_name}_Root", (0, 0, 0))
    mat_pole = make_mat(f"Mat_Pole_{faction_name}", (0.34, 0.22, 0.11, 1.0), 0.1, 0.72)
    mat_bronze = make_mat(f"Mat_Bronze_{faction_name}", (0.80, 0.65, 0.28, 1.0), 0.88, 0.3)
    mat_cloth = make_mat(f"Mat_FlagCloth_{faction_name}", cloth_rgba, 0.05, 0.75)
    mat_trim = make_mat(f"Mat_FlagTrim_{faction_name}", accent_rgba, 0.6, 0.4)

    add_cyl("FlagBase", 0.32, 0.14, (0, 0, 0.07), mat_bronze, vertices=14, parent=root)
    add_cyl("FlagPole", 0.055, 3.2, (0, 0, 1.65), mat_pole, vertices=12, parent=root)
    add_cone("FlagSpearTip", 0.11, 0.0, 0.38, (0, 0, 3.42), mat_bronze, vertices=10, parent=root)
    add_cyl("FlagCrossbar", 0.04, 1.15, (0, 0, 2.98), mat_bronze, vertices=10, parent=root, rot_xyz=(math.pi / 2, 0, 0))

    bpy.ops.mesh.primitive_plane_add(size=1.0, location=(0.06, 0.0, 2.15), rotation=(0, math.pi / 2, 0))
    cloth = bpy.context.active_object
    cloth.name = "BannerCloth"
    cloth.scale = (1.55, 0.96, 1.0)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    assign_mat(cloth, mat_cloth)
    cloth.parent = root

    add_box("BannerTrimTop", (0.04, 1.02, 0.08), (0.06, 0.0, 2.93), mat_trim, parent=root)
    add_box("BannerTrimBot", (0.04, 1.02, 0.08), (0.06, 0.0, 1.37), mat_trim, parent=root)

    export_fbx_and_blend(f"Prop_Flag_{faction_name}")


# ==============================================================================
# 4. NEW BATTLEFIELD PROPS: CHEVAL-DE-FRISE (拒马), FALLEN FLAGS, BATTLE ARMOR
# ==============================================================================
def build_barricade_juma():
    """Three Kingdoms Iron-Tipped Cheval-de-Frise (铁尖木拒马) facing -X toward oncoming Cao Wei forces."""
    clear_scene()
    root = add_marker("Prop_Barricade_Juma_Root", (0, 0, 0))

    mat_timber = make_mat("Mat_JumaTimberWood", (0.38, 0.25, 0.13, 1.0), 0.04, 0.86)
    mat_iron = make_mat("Mat_JumaForgedIron", (0.26, 0.28, 0.32, 1.0), 0.82, 0.38)
    mat_rope = make_mat("Mat_JumaHempRope", (0.64, 0.52, 0.34, 1.0), 0.02, 0.92)

    # Heavy horizontal central beam running along Y (width ~2.2m) at Z = 0.62m
    beam = add_cyl("JumaMainBeam", 0.135, 2.25, (0.0, 0.0, 0.62), mat_timber, vertices=16, parent=root, rot_xyz=(math.pi / 2, 0, 0))
    set_smooth_shading(beam)
    # Iron end caps & lashing bands along main beam
    for by in (-1.02, -0.45, 0.45, 1.02):
        band = add_cyl(f"JumaIronBand_{by:.2f}", 0.148, 0.09, (0.0, by, 0.62), mat_iron, vertices=16, parent=root, rot_xyz=(math.pi / 2, 0, 0))
        set_smooth_shading(band)

    # Ground base runner skids touching Z = 0.0 solidly
    for sy in (-0.82, 0.82):
        add_box(f"JumaBaseSkid_{sy:.2f}", (1.18, 0.13, 0.12), (0.0, sy, 0.06), mat_timber, parent=root)

    # 4 pairs of crossed X-frame sharpened wooden stakes with forged iron spear tips!
    stake_ys = (-0.82, -0.28, 0.28, 0.82)
    for idx, sy in enumerate(stake_ys):
        # Stake A: angled forward-up toward -X (enemy side) and anchored backward-down (+X)
        tilt = 0.72  # ~41 deg
        s_a = add_cyl(f"JumaStakeA_{idx}", 0.062, 1.72, (-0.04, sy, 0.64), mat_timber, vertices=12, parent=root, rot_xyz=(0, -tilt, 0))
        set_smooth_shading(s_a)
        tip_a = add_cone(f"JumaTipA_{idx}", 0.064, 0.0, 0.36, (-0.04 - math.sin(tilt) * 1.02, sy, 0.64 + math.cos(tilt) * 1.02), mat_iron, vertices=8, parent=root, rot_xyz=(0, -tilt, 0))
        set_smooth_shading(tip_a)

        # Stake B: angled backward-up (+X) & anchored forward-down (-X)
        s_b = add_cyl(f"JumaStakeB_{idx}", 0.062, 1.65, (0.04, sy, 0.62), mat_timber, vertices=12, parent=root, rot_xyz=(0, tilt, 0))
        set_smooth_shading(s_b)
        tip_b = add_cone(f"JumaTipB_{idx}", 0.064, 0.0, 0.32, (0.04 + math.sin(tilt) * 0.96, sy, 0.62 + math.cos(tilt) * 0.96), mat_iron, vertices=8, parent=root, rot_xyz=(0, tilt, 0))
        set_smooth_shading(tip_b)

        # Forward low-angle anti-cavalry spear jutting straight out toward -X!
        s_c = add_cyl(f"JumaForwardPike_{idx}", 0.052, 1.38, (-0.28, sy, 0.56), mat_timber, vertices=10, parent=root, rot_xyz=(0, -1.16, 0))
        set_smooth_shading(s_c)
        tip_c = add_cone(f"JumaForwardTip_{idx}", 0.055, 0.0, 0.34, (-0.28 - math.sin(1.16) * 0.84, sy, 0.56 + math.cos(1.16) * 0.84), mat_iron, vertices=8, parent=root, rot_xyz=(0, -1.16, 0))
        set_smooth_shading(tip_c)

        # Hemp rope lashing collar around each X intersection
        add_sphere(f"JumaRopeKnot_{idx}", 0.155, (0.0, sy, 0.62), mat_rope, parent=root, scale_xyz=(1.1, 0.85, 1.1))

    export_fbx_and_blend("Prop_Barricade_Juma")


def build_decor_battle_armor():
    """Discarded Three Kingdoms lamellar armor, fallen crested helmet, arrow-pierced shield & broken sword on sand."""
    clear_scene()
    root = add_marker("Prop_Decor_BattleArmor_Root", (0, 0, 0))

    mat_sand = make_mat("Mat_DecorSandMound", (0.76, 0.63, 0.41, 1.0), 0.02, 0.94)
    mat_iron = make_mat("Mat_DecorArmorIron", (0.30, 0.32, 0.36, 1.0), 0.80, 0.40)
    mat_bronze = make_mat("Mat_DecorArmorBronze", (0.74, 0.57, 0.25, 1.0), 0.84, 0.36)
    mat_crimson = make_mat("Mat_DecorCrimsonCloth", (0.56, 0.13, 0.11, 1.0), 0.08, 0.78)
    mat_wood = make_mat("Mat_DecorShieldTimber", (0.36, 0.22, 0.11, 1.0), 0.04, 0.82)
    mat_steel = make_mat("Mat_DecorBladeSteel", (0.72, 0.75, 0.80, 1.0), 0.90, 0.26)

    # Low wind-blown sand mound anchoring all relic pieces cleanly to Z = 0.0
    mound = add_sphere("SandRelicMound", 0.85, (0.0, 0.0, 0.04), mat_sand, parent=root, scale_xyz=(1.35, 1.15, 0.16), segments=18, rings=10)
    set_smooth_shading(mound)

    # 1. Discarded Lamellar Breastplate (札甲胸甲) resting half-buried in sand
    cuirass_root = add_marker("DiscardedCuirass", (-0.18, 0.15, 0.22), parent=root)
    cuirass_root.rotation_euler = (1.18, 0.22, 0.45)
    add_box("CuirassCore", (0.48, 0.30, 0.56), (0, 0, 0), mat_iron, parent=cuirass_root)
    # Layered lamellar horizontal armor bands & chest bronze mirror plate (护心镜)
    for l_i in range(4):
        add_box(f"LamellarBand_{l_i}", (0.51, 0.33, 0.08), (0, 0, -0.18 + l_i * 0.12), mat_iron, parent=cuirass_root)
    mirror = add_cyl("ChestBronzeMirror", 0.12, 0.05, (0, -0.16, 0.06), mat_bronze, vertices=16, parent=cuirass_root, rot_xyz=(math.pi / 2, 0, 0))
    set_smooth_shading(mirror)
    # Detached shoulder pauldrons
    p_l = add_sphere("RelicPauldronL", 0.16, (-0.28, 0.0, 0.20), mat_bronze, parent=cuirass_root, scale_xyz=(1.1, 0.9, 1.2))
    p_r = add_sphere("RelicPauldronR", 0.16, (0.28, -0.04, 0.16), mat_bronze, parent=cuirass_root, scale_xyz=(1.1, 0.9, 1.2))
    set_smooth_shading(p_l)
    set_smooth_shading(p_r)

    # 2. Tumbled War Helmet (兜鍪) lying on its side with crimson plume
    helm_root = add_marker("FallenHelmet", (0.46, 0.34, 0.18), parent=root)
    helm_root.rotation_euler = (1.15, -0.45, 0.9)
    h_dome = add_sphere("HelmetDome", 0.19, (0, 0, 0), mat_iron, parent=helm_root, scale_xyz=(1.0, 1.0, 1.12))
    set_smooth_shading(h_dome)
    h_rim = add_cyl("HelmetRim", 0.21, 0.06, (0, 0, -0.08), mat_bronze, vertices=16, parent=helm_root)
    set_smooth_shading(h_rim)
    h_crest = add_cone("HelmetSpire", 0.06, 0.01, 0.18, (0, 0, 0.26), mat_bronze, vertices=10, parent=helm_root)
    h_plume = add_cone("HelmetPlume", 0.09, 0.02, 0.28, (0, -0.05, 0.34), mat_crimson, vertices=10, parent=helm_root, rot_xyz=(0.45, 0, 0))
    set_smooth_shading(h_crest)
    set_smooth_shading(h_plume)

    # 3. Cracked Wooden Tower Shield propped diagonally in sand with 2 arrows lodged in it
    shield_root = add_marker("FallenShield", (0.34, -0.34, 0.24), parent=root)
    shield_root.rotation_euler = (0.78, -0.35, -0.65)
    add_box("RelicShieldBoard", (0.09, 0.64, 0.96), (0, 0, 0), mat_wood, parent=shield_root)
    add_box("RelicShieldRimTop", (0.11, 0.68, 0.09), (0, 0, 0.45), mat_iron, parent=shield_root)
    add_box("RelicShieldRimBot", (0.11, 0.68, 0.09), (0, 0, -0.45), mat_iron, parent=shield_root)
    boss = add_sphere("RelicShieldBoss", 0.13, (0.06, 0, 0.02), mat_bronze, parent=shield_root, scale_xyz=(0.65, 1.0, 1.0))
    set_smooth_shading(boss)
    # 2 embedded battlefield arrows sticking out of shield face
    for ai, (ay, az, rot_y) in enumerate([(-0.14, 0.18, 0.38), (0.12, -0.12, 0.52)]):
        add_cyl(f"LodgedArrowShaft_{ai}", 0.016, 0.62, (0.28, ay, az), mat_wood, vertices=8, parent=shield_root, rot_xyz=(0, math.pi / 2 - rot_y, 0))
        add_cone(f"LodgedArrowFletch_{ai}", 0.045, 0.01, 0.14, (0.54, ay, az + 0.10), mat_crimson, vertices=6, parent=shield_root, rot_xyz=(0, math.pi / 2 - rot_y, 0))

    # 4. Half-buried Broadsword thrust diagonally into sand
    sword_root = add_marker("StuckSword", (-0.52, -0.32, 0.34), parent=root)
    sword_root.rotation_euler = (0.25, 0.48, 0.3)
    add_box("RelicBlade", (0.04, 0.10, 0.74), (0, 0, -0.10), mat_steel, parent=sword_root)
    add_box("RelicCrossguard", (0.07, 0.24, 0.06), (0, 0, 0.28), mat_bronze, parent=sword_root)
    add_cyl("RelicGrip", 0.028, 0.22, (0, 0, 0.40), mat_crimson, vertices=10, parent=sword_root)
    add_sphere("RelicPommel", 0.05, (0, 0, 0.52), mat_bronze, parent=sword_root)

    export_fbx_and_blend("Prop_Decor_BattleArmor")


def build_decor_fallen_flag():
    """Battle-scarred slanted war banner stuck into a sandy mound with waving cloth & broken spear."""
    clear_scene()
    root = add_marker("Prop_Decor_FallenFlag_Root", (0, 0, 0))

    mat_sand = make_mat("Mat_FallenFlagSand", (0.76, 0.63, 0.41, 1.0), 0.02, 0.94)
    mat_pole = make_mat("Mat_FallenFlagTimber", (0.36, 0.23, 0.12, 1.0), 0.05, 0.82)
    mat_bronze = make_mat("Mat_FallenFlagBronze", (0.78, 0.62, 0.26, 1.0), 0.86, 0.34)
    mat_cloth = make_mat("Mat_FallenFlagCloth", (0.50, 0.12, 0.10, 1.0), 0.04, 0.78)
    mat_iron = make_mat("Mat_FallenSpearIron", (0.34, 0.36, 0.40, 1.0), 0.82, 0.36)

    # Sandy anchor mound
    mound = add_sphere("FlagSandMound", 0.62, (0.0, 0.0, 0.04), mat_sand, parent=root, scale_xyz=(1.25, 1.10, 0.22), segments=16, rings=10)
    set_smooth_shading(mound)

    # Slanted war banner pole (~32 deg dramatic tilt)
    pole_pivot = add_marker("SlantedPolePivot", (0.0, 0.0, 0.05), parent=root)
    pole_pivot.rotation_euler = (0.18, 0.52, 0.0)

    pole = add_cyl("DecorFlagPole", 0.05, 2.55, (0, 0, 1.25), mat_pole, vertices=12, parent=pole_pivot)
    set_smooth_shading(pole)
    tip = add_cone("DecorFlagTip", 0.095, 0.0, 0.34, (0, 0, 2.66), mat_bronze, vertices=10, parent=pole_pivot)
    set_smooth_shading(tip)
    add_cyl("DecorFlagCrossbar", 0.035, 0.96, (0, 0, 2.26), mat_bronze, vertices=10, parent=pole_pivot, rot_xyz=(math.pi / 2, 0, 0))

    # Multi-segment wind-rippled BannerCloth with clean UVs (named BannerCloth so Unity applies flag_shu/flag_wei!)
    bm = bmesh.new()
    rows, cols = 8, 5
    w_span, h_span = 0.88, 1.32
    grid = []
    for r in range(rows + 1):
        tv = r / rows
        z = 2.22 - tv * h_span
        row_v = []
        for c in range(cols + 1):
            tu = c / cols
            y = (tu - 0.5) * w_span
            # Gentle wind wave & sag on lower edge
            x = 0.06 + 0.14 * math.sin(tv * math.pi * 1.4 + tu * 1.2) * (0.25 + 0.75 * tv)
            row_v.append(bm.verts.new((x, y, z)))
        grid.append(row_v)
    for r in range(rows):
        for c in range(cols):
            f = bm.faces.new((grid[r][c], grid[r][c + 1], grid[r + 1][c + 1], grid[r + 1][c]))
            f.smooth = True

    cloth_mesh = bpy.data.meshes.new("BannerCloth_Mesh")
    bm.to_mesh(cloth_mesh)
    bm.free()
    uv_layer = cloth_mesh.uv_layers.new(name="UVMap")
    for poly in cloth_mesh.polygons:
        poly.use_smooth = True
        for loop_idx in poly.loop_indices:
            co = cloth_mesh.vertices[cloth_mesh.loops[loop_idx].vertex_index].co
            u = (co.y / w_span) + 0.5
            v = (co.z - (2.22 - h_span)) / h_span
            uv_layer.data[loop_idx].uv = (u, v)

    cloth_obj = bpy.data.objects.new("BannerCloth", cloth_mesh)
    bpy.context.collection.objects.link(cloth_obj)
    assign_mat(cloth_obj, mat_cloth)
    cloth_obj.parent = pole_pivot

    # Broken secondary spear lying crossed beside the fallen banner
    spear = add_cyl("BrokenSpearShaft", 0.032, 1.65, (0.24, -0.34, 0.26), mat_pole, vertices=10, parent=root, rot_xyz=(0.85, 1.22, 0.4))
    set_smooth_shading(spear)
    add_cone("BrokenSpearHead", 0.062, 0.0, 0.30, (0.95, -0.62, 0.55), mat_iron, vertices=8, parent=root, rot_xyz=(0.85, 1.22, 0.4))

    export_fbx_and_blend("Prop_Decor_FallenFlag")


# ==============================================================================
# 5. HIGH-POLY SCULPTED FIVE TROOP TYPES (3-6K TRIS) & GENERAL (12-18K TRIS)
# ==============================================================================
def apply_smooth_subsurf(obj, levels=1, bevel_width=0.0, bevel_segs=1):
    """Apply smooth shading + optional Bevel + Subdivision Surface to sculpt crisp high-poly silhouettes."""
    if obj is None or obj.type != 'MESH':
        return obj
    bpy.context.view_layer.objects.active = obj
    if bevel_width > 0.0:
        bev = obj.modifiers.new(name="Bevel", type='BEVEL')
        bev.width = bevel_width
        bev.segments = bevel_segs
        bpy.ops.object.modifier_apply(modifier=bev.name)
    if levels > 0:
        sub = obj.modifiers.new(name="Subsurf", type='SUBSURF')
        sub.levels = levels
        sub.render_levels = levels
        bpy.ops.object.modifier_apply(modifier=sub.name)
    set_smooth_shading(obj)
    return obj


def count_scene_triangles():
    total = 0
    for o in bpy.data.objects:
        if o.type == 'MESH' and o.data:
            for p in o.data.polygons:
                total += max(1, len(p.vertices) - 2)
    return total


def add_sculpted_cloth(name, rows, cols, width, height, loc_xyz, mat, wave_amp=0.08, parent=None, rot_xyz=(0, 0, 0)):
    """Build a smoothly flowing multi-fold cloth mesh (Heroic Cape / Pennon / Horse Barding)."""
    bm = bmesh.new()
    grid = []
    for r in range(rows + 1):
        tv = r / rows
        z = -tv * height
        row_v = []
        for c in range(cols + 1):
            tu = c / cols
            y = (tu - 0.5) * width * (1.0 + 0.35 * tv)
            x = -0.14 * (tv ** 1.3) + wave_amp * math.sin(tu * math.pi * 3.0 + tv * 1.4) * (0.15 + 0.85 * tv)
            row_v.append(bm.verts.new((x, y, z)))
        grid.append(row_v)
    for r in range(rows):
        for c in range(cols):
            f = bm.faces.new((grid[r][c], grid[r][c + 1], grid[r + 1][c + 1], grid[r + 1][c]))
            f.smooth = True
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc_xyz
    obj.rotation_euler = rot_xyz
    bpy.context.collection.objects.link(obj)
    assign_mat(obj, mat)
    # Give cloth subtle thickness via Solidify so it renders cleanly from every camera angle!
    bpy.context.view_layer.objects.active = obj
    sol = obj.modifiers.new(name="Solidify", type='SOLIDIFY')
    sol.thickness = 0.025
    bpy.ops.object.modifier_apply(modifier=sol.name)
    set_smooth_shading(obj)
    if parent:
        obj.parent = parent
    return obj


def build_humanoid_soldier(root, armor_mat, trim_mat, skin_mat, base_z=0.0, scale=1.0, is_general=False):
    """High-polygon Three Kingdoms armored warrior (~3.2k-4.5k tris soldier, ~7.5k tris heroic general)."""
    seg = 20 if is_general else 12
    sph_seg = 20 if is_general else 12
    sph_ring = 14 if is_general else 8
    sub_lvl = 1
    mat_gold = make_mat("Mat_HeroGoldTrim", (0.86, 0.70, 0.30, 1.0), 0.88, 0.28)
    mat_dark = make_mat("Mat_LeatherBoot", (0.16, 0.12, 0.09, 1.0), 0.12, 0.72)

    # 1. Articulated Armored Legs, Greaves, Knee Guards & Iron-Shod Boots (exact ground contact Z=base_z!)
    for sign, tag in ((1, "L"), (-1, "R")):
        ly = sign * 0.115 * scale
        boot = add_box(f"Boot_{tag}", (0.20 * scale, 0.11 * scale, 0.10 * scale), (0.04 * scale, ly, base_z + 0.05 * scale), mat_dark, parent=root)
        apply_smooth_subsurf(boot, 1 if is_general else 0, 0.015 * scale, 1)
        shin = add_cyl(f"Leg_{tag}", 0.072 * scale, 0.36 * scale, (0, ly, base_z + 0.24 * scale), armor_mat, vertices=seg, parent=root)
        set_smooth_shading(shin)
        knee = add_sphere(f"KneeGuard_{tag}", 0.078 * scale, (0.045 * scale, ly, base_z + 0.38 * scale), trim_mat, parent=root, scale_xyz=(0.85, 0.95, 1.15), segments=sph_seg, rings=sph_ring)
        set_smooth_shading(knee)
        thigh = add_cyl(f"Thigh_{tag}", 0.088 * scale, 0.26 * scale, (0, ly, base_z + 0.50 * scale), armor_mat, vertices=seg, parent=root)
        set_smooth_shading(thigh)

    # 2. Multi-Tiered Han Lamellar Armor Skirt ("札甲裙甲") + Waist Belt & Gold Buckle
    skirt = add_cone("ArmorSkirt", 0.31 * scale, 0.20 * scale, 0.38 * scale, (0, 0, base_z + 0.62 * scale), trim_mat, vertices=seg, parent=root)
    set_smooth_shading(skirt)
    # Overlapping lamellar tasset plates around waist
    tasset_count = 10 if is_general else 6
    for ti in range(tasset_count):
        ang = (2.0 * math.pi * ti) / tasset_count
        tx = math.cos(ang) * 0.23 * scale
        ty = math.sin(ang) * 0.23 * scale
        plate = add_box(f"LamellarTasset_{ti}", (0.045 * scale, 0.11 * scale, 0.26 * scale), (tx, ty, base_z + 0.61 * scale), armor_mat if ti % 2 == 0 else trim_mat, parent=root, rot_xyz=(0, -0.18, ang))
        apply_smooth_subsurf(plate, 1 if is_general else 0, 0.008 * scale, 1)
    belt = add_cyl("WaistBelt", 0.22 * scale, 0.085 * scale, (0, 0, base_z + 0.78 * scale), mat_dark, vertices=seg, parent=root)
    set_smooth_shading(belt)
    buckle = add_sphere("BeltBuckle", 0.072 * scale, (0.21 * scale, 0, base_z + 0.78 * scale), mat_gold, parent=root, scale_xyz=(0.55, 1.15, 0.95), segments=sph_seg, rings=sph_ring)
    set_smooth_shading(buckle)

    # 3. Sculpted Armored Cuirass ("山文甲胸甲") + Bronze Heart-Mirror ("护心镜")
    torso = add_box("TorsoArmor", (0.30 * scale, 0.41 * scale, 0.48 * scale), (0, 0, base_z + 1.00 * scale), armor_mat, parent=root)
    apply_smooth_subsurf(torso, sub_lvl, 0.03 * scale)
    mirror = add_cyl("ChestHeartMirror", 0.105 * scale, 0.045 * scale, (0.155 * scale, 0, base_z + 1.05 * scale), mat_gold, vertices=seg, parent=root, rot_xyz=(0, math.pi / 2, 0))
    set_smooth_shading(mirror)
    collar = add_cyl("ArmorCollar", 0.155 * scale, 0.085 * scale, (0, 0, base_z + 1.24 * scale), trim_mat, vertices=seg, parent=root)
    set_smooth_shading(collar)

    # 4. Layered Ornate Pauldrons ("披膊肩甲") & Articulated Armored Arms/Gauntlets
    for sign, tag in ((1, "L"), (-1, "R")):
        p1 = add_sphere(f"Pauldron_{tag}", 0.145 * scale, (0, sign * 0.255 * scale, base_z + 1.15 * scale), trim_mat, parent=root, scale_xyz=(1.05, 0.92, 1.18), segments=sph_seg, rings=sph_ring)
        set_smooth_shading(p1)
        p2 = add_sphere(f"PauldronLower_{tag}", 0.115 * scale, (0, sign * 0.285 * scale, base_z + 1.02 * scale), armor_mat, parent=root, scale_xyz=(0.95, 0.78, 0.95), segments=sph_seg, rings=sph_ring)
        set_smooth_shading(p2)
        arm = add_cyl(f"UpperArm_{tag}", 0.068 * scale, 0.28 * scale, (0.04 * scale, sign * 0.27 * scale, base_z + 0.92 * scale), armor_mat, vertices=seg, parent=root, rot_xyz=(sign * 0.12, -0.25, 0))
        set_smooth_shading(arm)
        bracer = add_cyl(f"Gauntlet_{tag}", 0.058 * scale, 0.24 * scale, (0.14 * scale, sign * 0.24 * scale, base_z + 0.85 * scale), mat_gold if is_general else trim_mat, vertices=seg, parent=root, rot_xyz=(0, 1.15, 0))
        set_smooth_shading(bracer)

    # 5. Sculpted Head, Neck & Ornate Han/Three Kingdoms Helmet ("兜鍪") with Neck-Guard & Plumes!
    neck = add_cyl("Neck", 0.072 * scale, 0.12 * scale, (0.01 * scale, 0, base_z + 1.27 * scale), skin_mat, vertices=seg, parent=root)
    set_smooth_shading(neck)
    head = add_sphere("Head", 0.135 * scale, (0.02 * scale, 0, base_z + 1.37 * scale), skin_mat, parent=root, scale_xyz=(0.96, 0.88, 1.06), segments=sph_seg, rings=sph_ring)
    set_smooth_shading(head)
    helmet_dome = add_sphere("Helmet", 0.155 * scale, (0.01 * scale, 0, base_z + 1.43 * scale), trim_mat, parent=root, scale_xyz=(1.04, 0.96, 0.92), segments=sph_seg, rings=sph_ring)
    set_smooth_shading(helmet_dome)
    helmet_brim = add_cyl("HelmetBrim", 0.168 * scale, 0.042 * scale, (0.01 * scale, 0, base_z + 1.41 * scale), mat_gold, vertices=seg, parent=root)
    set_smooth_shading(helmet_brim)
    neck_guard = add_cone("HelmetNeckGuard", 0.185 * scale, 0.155 * scale, 0.16 * scale, (-0.03 * scale, 0, base_z + 1.32 * scale), armor_mat, vertices=seg, parent=root)
    set_smooth_shading(neck_guard)
    spire = add_cone("HelmetSpire", 0.048 * scale, 0.008 * scale, 0.18 * scale, (0.01 * scale, 0, base_z + 1.60 * scale), mat_gold, vertices=seg, parent=root)
    set_smooth_shading(spire)

    if is_general:
        # Heroic Phoenix-Wing Helmet Crests + Twin Long Sweeping Pheasant-Tail Plumes ("紫金冠雉尾")!
        mat_plume = make_mat("Mat_HeroPlumeRed", (0.78, 0.14, 0.10, 1.0), 0.12, 0.58)
        for sign, tag in ((1, "L"), (-1, "R")):
            wing = add_box(f"HelmetWing_{tag}", (0.16 * scale, 0.03 * scale, 0.18 * scale), (0.03 * scale, sign * 0.155 * scale, base_z + 1.50 * scale), mat_gold, parent=root, rot_xyz=(sign * 0.35, -0.30, sign * 0.25))
            apply_smooth_subsurf(wing, 1, 0.006 * scale)
            # Sweeping curved multi-segment pheasant plume!
            bm_p = bmesh.new()
            pts = [
                (0.01 * scale, sign * 0.04 * scale, base_z + 1.64 * scale),
                (-0.14 * scale, sign * 0.18 * scale, base_z + 1.84 * scale),
                (-0.42 * scale, sign * 0.32 * scale, base_z + 1.92 * scale),
                (-0.72 * scale, sign * 0.38 * scale, base_z + 1.82 * scale),
                (-0.92 * scale, sign * 0.40 * scale, base_z + 1.66 * scale),
            ]
            rads = [0.022 * scale, 0.026 * scale, 0.022 * scale, 0.015 * scale, 0.005 * scale]
            add_curved_tube_mesh(bm_p, pts, rads, radial_segs=10, mat_idx=0)
            pm = bpy.data.meshes.new(f"HeroPlume_{tag}_Mesh")
            bm_p.to_mesh(pm)
            bm_p.free()
            po = bpy.data.objects.new(f"HeroPlume_{tag}", pm)
            bpy.context.collection.objects.link(po)
            assign_mat(po, mat_plume)
            po.parent = root
    else:
        tassel = add_cone("HelmetCrest", 0.065 * scale, 0.015 * scale, 0.18 * scale, (-0.06 * scale, 0, base_z + 1.62 * scale), make_mat("Mat_SoldierCrest", (0.72, 0.14, 0.11, 1.0), 0.1, 0.65), vertices=12, parent=root, rot_xyz=(0, -0.55, 0))
        set_smooth_shading(tassel)


def build_horse(root, coat_mat, armor_mat, scale=1.0, is_general=False):
    """High-polygon sculpted Three Kingdoms armored warhorse (~2.4k tris cavalry, ~7.5k tris heroic steed)."""
    seg = 18 if is_general else 10
    sph_seg = 22 if is_general else 14
    sph_ring = 14 if is_general else 10
    mat_hoof = make_mat("Mat_HorseHoof", (0.12, 0.10, 0.09, 1.0), 0.25, 0.55)
    mat_gold = make_mat("Mat_HorseGoldTrim", (0.85, 0.68, 0.28, 1.0), 0.86, 0.30)
    mat_mane = make_mat("Mat_HorseMane", (0.14, 0.11, 0.09, 1.0) if not is_general else (0.72, 0.68, 0.62, 1.0), 0.05, 0.78)

    # 1. Articulated Muscular Warhorse Legs (Hoof touching Z=0.0, Cannon, Knee Joint, Upper Thigh!)
    leg_h = 0.68 * scale
    for lx, ly, nm in [
        (0.38 * scale,  0.16 * scale, "Leg_FL"),
        (0.38 * scale, -0.16 * scale, "Leg_FR"),
        (-0.38 * scale,  0.16 * scale, "Leg_RL"),
        (-0.38 * scale, -0.16 * scale, "Leg_RR"),
    ]:
        hoof = add_cone(nm + "_Hoof", 0.066 * scale, 0.050 * scale, 0.09 * scale, (lx, ly, 0.045 * scale), mat_hoof, vertices=seg, parent=root)
        set_smooth_shading(hoof)
        cannon = add_cyl(nm + "_Lower", 0.046 * scale, 0.30 * scale, (lx, ly, 0.22 * scale), coat_mat, vertices=seg, parent=root)
        set_smooth_shading(cannon)
        joint = add_sphere(nm + "_Knee", 0.062 * scale, (lx, ly, 0.38 * scale), coat_mat, parent=root, segments=12 if is_general else 8, rings=8 if is_general else 6)
        set_smooth_shading(joint)
        upper = add_cyl(nm, 0.082 * scale, 0.34 * scale, (lx, ly, 0.54 * scale), coat_mat, vertices=seg, parent=root)
        set_smooth_shading(upper)

    # 2. Sculpted Muscular Torso + Armored Chest Barding + Layered Side Barding ("具装马铠")
    body = add_sphere("HorseBody", 0.35 * scale, (0, 0, 0.83 * scale), coat_mat, parent=root, scale_xyz=(1.82, 0.86, 0.94), segments=sph_seg, rings=sph_ring)
    set_smooth_shading(body)
    chest = add_sphere("HorseChestArmor", 0.30 * scale, (0.42 * scale, 0, 0.84 * scale), armor_mat, parent=root, scale_xyz=(0.95, 0.92, 0.95), segments=sph_seg, rings=sph_ring)
    set_smooth_shading(chest)
    rump = add_sphere("HorseRumpArmor", 0.31 * scale, (-0.38 * scale, 0, 0.84 * scale), armor_mat, parent=root, scale_xyz=(1.05, 0.92, 0.96), segments=sph_seg, rings=sph_ring)
    set_smooth_shading(rump)

    # Draped Armored Horse Barding Skirts on both flanks!
    for sign, tag in ((1, "L"), (-1, "R")):
        bard = add_box(f"HorseBarding_{tag}", (1.05 * scale, 0.045 * scale, 0.38 * scale), (0.0, sign * 0.31 * scale, 0.72 * scale), armor_mat, parent=root, rot_xyz=(sign * 0.14, 0, 0))
        apply_smooth_subsurf(bard, 1 if is_general else 0, 0.012 * scale, 1)

    # Ornate Saddle with High Front Pommel & Rear Cantle
    saddle = add_box("HorseSaddle", (0.46 * scale, 0.52 * scale, 0.16 * scale), (-0.02 * scale, 0, 1.07 * scale), armor_mat, parent=root)
    apply_smooth_subsurf(saddle, 1 if is_general else 0, 0.02 * scale, 1)
    pommel = add_box("SaddlePommel", (0.08 * scale, 0.36 * scale, 0.18 * scale), (0.20 * scale, 0, 1.18 * scale), mat_gold, parent=root, rot_xyz=(0, -0.22, 0))
    apply_smooth_subsurf(pommel, 1 if is_general else 0, 0.012 * scale, 1)
    cantle = add_box("SaddleCantle", (0.08 * scale, 0.38 * scale, 0.18 * scale), (-0.24 * scale, 0, 1.18 * scale), mat_gold, parent=root, rot_xyz=(0, 0.25, 0))
    apply_smooth_subsurf(cantle, 1 if is_general else 0, 0.012 * scale, 1)

    # 3. Sculpted Arched Neck + Flowing Mane + Anatomical Head + Ornate Chamfron ("面帘") + Ears
    neck = add_cyl("HorseNeck", 0.145 * scale, 0.58 * scale, (0.50 * scale, 0, 1.14 * scale), coat_mat, vertices=seg, parent=root, rot_xyz=(0, 0.52, 0))
    set_smooth_shading(neck)
    # Flowing multi-tuft horse mane along crest of neck
    for mi in range(5 if is_general else 3):
        mt = mi / max(1, (4 if is_general else 2))
        mane = add_sphere(f"HorseMane_{mi}", 0.085 * scale, ((0.36 + mt * 0.26) * scale, 0, (1.06 + mt * 0.36) * scale), mat_mane, parent=root, scale_xyz=(1.4, 0.55, 0.9), segments=12 if is_general else 8, rings=8 if is_general else 6)
        set_smooth_shading(mane)
    head = add_box("HorseHead", (0.38 * scale, 0.19 * scale, 0.21 * scale), (0.72 * scale, 0, 1.34 * scale), coat_mat, parent=root, rot_xyz=(0, 0.36, 0))
    apply_smooth_subsurf(head, 1, 0.025 * scale, 1)
    chamfron = add_box("HorseChamfron", (0.32 * scale, 0.21 * scale, 0.10 * scale), (0.75 * scale, 0, 1.40 * scale), mat_gold if is_general else armor_mat, parent=root, rot_xyz=(0, 0.36, 0))
    apply_smooth_subsurf(chamfron, 1 if is_general else 0, 0.015 * scale, 1)
    for sign, tag in ((1, "L"), (-1, "R")):
        ear = add_cone(f"HorseEar_{tag}", 0.032 * scale, 0.006 * scale, 0.12 * scale, (0.62 * scale, sign * 0.075 * scale, 1.48 * scale), coat_mat, vertices=10, parent=root, rot_xyz=(sign * 0.18, 0.15, 0))
        set_smooth_shading(ear)

    # 4. Multi-Segment Flowing Curved Horse Tail!
    bm_t = bmesh.new()
    tail_pts = [
        (-0.56 * scale, 0, 0.94 * scale),
        (-0.74 * scale, 0, 0.84 * scale),
        (-0.84 * scale, 0, 0.62 * scale),
        (-0.88 * scale, 0, 0.38 * scale),
        (-0.82 * scale, 0, 0.18 * scale),
    ]
    tail_rads = [0.065 * scale, 0.095 * scale, 0.088 * scale, 0.055 * scale, 0.015 * scale]
    add_curved_tube_mesh(bm_t, tail_pts, tail_rads, radial_segs=16 if is_general else 10, mat_idx=0)
    tm = bpy.data.meshes.new("HorseTail_Mesh")
    bm_t.to_mesh(tm)
    bm_t.free()
    to = bpy.data.objects.new("HorseTail", tm)
    bpy.context.collection.objects.link(to)
    assign_mat(to, mat_mane)
    to.parent = root


def get_unit_mats():
    return (
        make_mat("Mat_UnitIron", (0.34, 0.36, 0.40, 1.0), 0.78, 0.34),
        make_mat("Mat_UnitBronze", (0.76, 0.60, 0.28, 1.0), 0.84, 0.32),
        make_mat("Mat_UnitSkin", (0.78, 0.60, 0.46, 1.0), 0.0, 0.75),
        make_mat("Mat_UnitWood", (0.35, 0.21, 0.10, 1.0), 0.05, 0.78),
        make_mat("Mat_BladeSteel", (0.82, 0.85, 0.90, 1.0), 0.94, 0.20),
        make_mat("Mat_TasselRed", (0.72, 0.13, 0.10, 1.0), 0.10, 0.62),
        make_mat("Mat_HorseBay", (0.35, 0.19, 0.10, 1.0), 0.05, 0.70),
        make_mat("Mat_HorseHero", (0.86, 0.83, 0.78, 1.0), 0.08, 0.62),
    )


def build_units():
    # 1) Unit_Shield (~3,500-4,500 tris)
    clear_scene()
    mat_iron, mat_bronze, mat_skin, mat_wood, mat_steel, mat_crimson, mat_horse_bay, mat_horse_white = get_unit_mats()
    root = add_marker("Unit_Shield_Root", (0, 0, 0))
    build_humanoid_soldier(root, mat_iron, mat_bronze, mat_skin)
    sh = add_box("TowerShield", (0.10, 0.64, 1.04), (0.32, 0.16, 0.78), mat_wood, parent=root)
    apply_smooth_subsurf(sh, 1, 0.02, 1)
    rim_t = add_box("ShieldRimTop", (0.12, 0.68, 0.10), (0.32, 0.16, 1.26), mat_iron, parent=root)
    apply_smooth_subsurf(rim_t, 0, 0.015, 1)
    rim_b = add_box("ShieldRimBot", (0.12, 0.68, 0.10), (0.32, 0.16, 0.30), mat_iron, parent=root)
    apply_smooth_subsurf(rim_b, 0, 0.015, 1)
    boss = add_sphere("ShieldBoss", 0.12, (0.38, 0.16, 0.78), mat_bronze, parent=root, scale_xyz=(0.65, 1.0, 1.0), segments=14, rings=10)
    set_smooth_shading(boss)
    weapon = add_marker("WeaponArm", (0.14, -0.26, 0.92), parent=root)
    blade = add_box("BroadSword", (0.76, 0.045, 0.095), (0.38, 0, 0.04), mat_steel, parent=weapon)
    apply_smooth_subsurf(blade, 0, 0.012, 1)
    guard = add_box("SwordGuard", (0.05, 0.18, 0.14), (0.02, 0, 0.04), mat_bronze, parent=weapon)
    apply_smooth_subsurf(guard, 0, 0.01, 1)
    print(f"Unit_Shield triangles: {count_scene_triangles()}")
    export_fbx_and_blend("Unit_Shield")

    # 2) Unit_Spearman (~3,500-4,500 tris)
    clear_scene()
    mat_iron, mat_bronze, mat_skin, mat_wood, mat_steel, mat_crimson, mat_horse_bay, mat_horse_white = get_unit_mats()
    root = add_marker("Unit_Spearman_Root", (0, 0, 0))
    build_humanoid_soldier(root, mat_iron, mat_crimson, mat_skin)
    weapon = add_marker("WeaponArm", (0.05, -0.22, 0.92), parent=root)
    shaft = add_cyl("LongSpearShaft", 0.032, 2.40, (0.65, 0, 0.05), mat_wood, vertices=16, parent=weapon, rot_xyz=(0, math.pi / 2, 0))
    set_smooth_shading(shaft)
    collar = add_cyl("SpearCollar", 0.045, 0.12, (1.72, 0, 0.05), mat_bronze, vertices=16, parent=weapon, rot_xyz=(0, math.pi / 2, 0))
    set_smooth_shading(collar)
    tassel = add_cone("SpearTassel", 0.09, 0.03, 0.22, (1.66, 0, 0.05), mat_crimson, vertices=16, parent=weapon, rot_xyz=(0, math.pi / 2, 0))
    set_smooth_shading(tassel)
    tip = add_cone("SpearTip", 0.068, 0.0, 0.42, (1.96, 0, 0.05), mat_steel, vertices=16, parent=weapon, rot_xyz=(0, math.pi / 2, 0))
    set_smooth_shading(tip)
    print(f"Unit_Spearman triangles: {count_scene_triangles()}")
    export_fbx_and_blend("Unit_Spearman")

    # 3) Unit_Archer (~3,500-4,500 tris)
    clear_scene()
    mat_iron, mat_bronze, mat_skin, mat_wood, mat_steel, mat_crimson, mat_horse_bay, mat_horse_white = get_unit_mats()
    root = add_marker("Unit_Archer_Root", (0, 0, 0))
    build_humanoid_soldier(root, mat_wood, mat_bronze, mat_skin)
    quiv = add_cyl("BackQuiver", 0.085, 0.56, (-0.19, 0.10, 1.02), mat_wood, vertices=16, parent=root, rot_xyz=(0.25, 0, 0))
    set_smooth_shading(quiv)
    for qi in range(4):
        add_cyl(f"QuiverArrow_{qi}", 0.012, 0.28, (-0.21 + (qi % 2) * 0.03, 0.07 + (qi // 2) * 0.04, 1.32), mat_crimson, vertices=8, parent=root, rot_xyz=(0.25, 0, 0))
    weapon = add_marker("WeaponArm", (0.26, 0.0, 0.98), parent=root)
    # Curved Recurve Composite Bow built with curved tube!
    bm_b = bmesh.new()
    bow_pts = [(0.02, 0, -0.52), (0.14, 0, -0.30), (0.18, 0, 0.0), (0.14, 0, 0.30), (0.02, 0, 0.52)]
    bow_rads = [0.018, 0.026, 0.030, 0.026, 0.018]
    add_curved_tube_mesh(bm_b, bow_pts, bow_rads, radial_segs=12, mat_idx=0)
    bm_mesh = bpy.data.meshes.new("RecurveBow_Mesh")
    bm_b.to_mesh(bm_mesh)
    bm_b.free()
    bow_obj = bpy.data.objects.new("CompositeBow", bm_mesh)
    bpy.context.collection.objects.link(bow_obj)
    assign_mat(bow_obj, mat_bronze)
    bow_obj.parent = weapon
    add_cyl("BowString", 0.006, 1.02, (0.02, 0, 0.0), mat_skin, vertices=8, parent=weapon)
    add_cyl("ArrowLoaded", 0.016, 0.78, (0.20, 0, 0.0), mat_wood, vertices=10, parent=weapon, rot_xyz=(0, math.pi / 2, 0))
    add_cone("ArrowLoadedHead", 0.032, 0.0, 0.12, (0.60, 0, 0.0), mat_steel, vertices=8, parent=weapon, rot_xyz=(0, math.pi / 2, 0))
    print(f"Unit_Archer triangles: {count_scene_triangles()}")
    export_fbx_and_blend("Unit_Archer")

    # 4) Unit_Cavalry (~5,500-6,800 tris)
    clear_scene()
    mat_iron, mat_bronze, mat_skin, mat_wood, mat_steel, mat_crimson, mat_horse_bay, mat_horse_white = get_unit_mats()
    root = add_marker("Unit_Cavalry_Root", (0, 0, 0))
    build_horse(root, mat_horse_bay, mat_iron, scale=1.0, is_general=False)
    build_humanoid_soldier(root, mat_iron, mat_bronze, mat_skin, base_z=0.88, scale=0.88, is_general=False)
    weapon = add_marker("WeaponArm", (0.10, -0.26, 1.72), parent=root)
    lance = add_cyl("CavalryLance", 0.034, 2.35, (0.62, 0, 0.0), mat_wood, vertices=16, parent=weapon, rot_xyz=(0, math.pi / 2, 0))
    set_smooth_shading(lance)
    c_blade = add_cone("CavalryBlade", 0.072, 0.0, 0.42, (1.88, 0, 0.0), mat_steel, vertices=16, parent=weapon, rot_xyz=(0, math.pi / 2, 0))
    set_smooth_shading(c_blade)
    print(f"Unit_Cavalry triangles: {count_scene_triangles()}")
    export_fbx_and_blend("Unit_Cavalry")

    # 5) Unit_SiegeRam (~4,000-5,500 tris — Spoked Wheels, Iron Bands & Horned Iron Ram-Head!)
    clear_scene()
    mat_iron, mat_bronze, mat_skin, mat_wood, mat_steel, mat_crimson, mat_horse_bay, mat_horse_white = get_unit_mats()
    root = add_marker("Unit_SiegeRam_Root", (0, 0, 0))
    wheel_r = 0.40
    for wi, (wx, wy) in enumerate([(0.88, 0.78), (0.88, -0.78), (-0.88, 0.78), (-0.88, -0.78)]):
        w_rim = add_cyl(f"Wheel_{wi}", wheel_r, 0.16, (wx, wy, wheel_r), mat_wood, vertices=20, parent=root, rot_xyz=(math.pi / 2, 0, 0))
        apply_smooth_subsurf(w_rim, 0, 0.015, 2)
        w_hub = add_cyl(f"WheelHub_{wi}", 0.13, 0.22, (wx, wy, wheel_r), mat_iron, vertices=14, parent=root, rot_xyz=(math.pi / 2, 0, 0))
        set_smooth_shading(w_hub)
        # 4 crossed spokes on each wheel
        for sp_i in range(4):
            add_box(f"WheelSpoke_{wi}_{sp_i}", (wheel_r * 1.75, 0.06, 0.08), (wx, wy, wheel_r), mat_iron, parent=w_rim, rot_xyz=(0, sp_i * math.pi / 4.0, 0))
    chassis = add_box("RamChassis", (2.52, 1.42, 0.24), (0, 0, 0.46), mat_wood, parent=root)
    apply_smooth_subsurf(chassis, 1, 0.02, 1)
    for px in (-0.98, 0.0, 0.98):
        for py in (-0.60, 0.60):
            post = add_box(f"RamPost_{px:.1f}_{py:.1f}", (0.15, 0.15, 1.18), (px, py, 1.12), mat_wood, parent=root)
            apply_smooth_subsurf(post, 0, 0.015, 1)
    roof_l = add_box("RamRoof_L", (2.72, 1.02, 0.14), (0, 0.40, 1.90), mat_wood, parent=root, rot_xyz=(-0.58, 0, 0))
    roof_r = add_box("RamRoof_R", (2.72, 1.02, 0.14), (0, -0.40, 1.90), mat_wood, parent=root, rot_xyz=(0.58, 0, 0))
    apply_smooth_subsurf(roof_l, 1, 0.02, 1)
    apply_smooth_subsurf(roof_r, 1, 0.02, 1)
    ridge = add_box("RamRoofRidge", (2.78, 0.20, 0.20), (0, 0, 2.18), mat_iron, parent=root)
    apply_smooth_subsurf(ridge, 0, 0.02, 1)

    ram_pivot = add_marker("RamLog", (0.0, 0.0, 1.05), parent=root)
    rlog = add_cyl("RamTimberBeam", 0.22, 2.90, (0.22, 0, 0), mat_wood, vertices=20, parent=ram_pivot, rot_xyz=(0, math.pi / 2, 0))
    set_smooth_shading(rlog)
    for bx in (-0.6, 0.2, 1.0):
        band = add_cyl(f"RamBand_{bx:.1f}", 0.24, 0.10, (bx, 0, 0), mat_iron, vertices=20, parent=ram_pivot, rot_xyz=(0, math.pi / 2, 0))
        set_smooth_shading(band)
    rhead = add_cone("RamIronHead", 0.29, 0.11, 0.56, (1.84, 0, 0), mat_iron, vertices=20, parent=ram_pivot, rot_xyz=(0, math.pi / 2, 0))
    set_smooth_shading(rhead)
    # Sculpted curved bronze ram horns on the siege ram head!
    for sign, tag in ((1, "L"), (-1, "R")):
        horn = add_cone(f"RamHorn_{tag}", 0.08, 0.015, 0.34, (1.68, sign * 0.22, 0.14), mat_bronze, vertices=12, parent=ram_pivot, rot_xyz=(sign * 0.75, -0.45, 0))
        set_smooth_shading(horn)
    print(f"Unit_SiegeRam triangles: {count_scene_triangles()}")
    export_fbx_and_blend("Unit_SiegeRam")

    # 6) Unit_General (~13,000-18,000 tris! Heroic Sculpted Three Kingdoms Mounted Commander!)
    clear_scene()
    mat_iron, mat_bronze, mat_skin, mat_wood, mat_steel, mat_crimson, mat_horse_bay, mat_horse_white = get_unit_mats()
    root = add_marker("Unit_General_Root", (0, 0, 0))
    build_horse(root, mat_horse_white, mat_bronze, scale=1.24, is_general=True)
    build_humanoid_soldier(root, mat_bronze, mat_crimson, mat_skin, base_z=1.08, scale=1.08, is_general=True)

    # Flowing sculpted multi-fold Heroic Commander Cape ("披风")
    add_sculpted_cloth("GeneralCape", rows=12, cols=8, width=0.68, height=1.05, loc_xyz=(-0.22, 0, 2.34), mat=mat_crimson, wave_amp=0.075, parent=root)

    # Twin Command Back Pennons ("靠旗") with waved multi-segment cloth & golden finials
    for sign, nm in [(1, "BackFlag_L"), (-1, "BackFlag_R")]:
        pole = add_cyl(nm, 0.026, 1.15, (-0.22, sign * 0.19, 2.65), mat_bronze, vertices=12, parent=root, rot_xyz=(sign * 0.25, -0.22, 0))
        set_smooth_shading(pole)
        tip = add_cone(nm + "_Tip", 0.055, 0.0, 0.18, (-0.34, sign * 0.32, 3.24), mat_bronze, vertices=12, parent=root, rot_xyz=(sign * 0.25, -0.22, 0))
        set_smooth_shading(tip)
        add_sculpted_cloth(nm + "_Cloth", rows=6, cols=4, width=0.30, height=0.46, loc_xyz=(-0.34, sign * 0.29, 3.12), mat=mat_crimson, wave_amp=0.035, parent=root, rot_xyz=(0, 0, math.pi / 2))

    # Heroic Sculpted Green Dragon Crescent Glaive ("青龙偃月刀")
    weapon = add_marker("WeaponArm", (0.15, -0.34, 2.12), parent=root)
    g_shaft = add_cyl("HeroGlaiveShaft", 0.042, 2.75, (0.65, 0, 0), mat_wood, vertices=18, parent=weapon, rot_xyz=(0, math.pi / 2, 0))
    set_smooth_shading(g_shaft)
    g_collar = add_sphere("HeroGlaiveDragonCollar", 0.095, (1.82, 0, 0.02), mat_bronze, parent=weapon, scale_xyz=(1.4, 0.9, 1.1), segments=18, rings=12)
    set_smooth_shading(g_collar)
    g_blade = add_box("HeroCrescentBlade", (0.86, 0.045, 0.28), (2.26, 0, 0.08), mat_steel, parent=weapon)
    apply_smooth_subsurf(g_blade, 1, 0.015, 2)
    g_hook = add_cone("HeroBladeHook", 0.055, 0.008, 0.22, (2.22, 0, -0.10), mat_bronze, vertices=12, parent=weapon, rot_xyz=(0, 2.4, 0))
    set_smooth_shading(g_hook)
    g_pommel = add_cone("HeroGlaiveButt", 0.055, 0.008, 0.26, (-0.78, 0, 0), mat_bronze, vertices=14, parent=weapon, rot_xyz=(0, -math.pi / 2, 0))
    set_smooth_shading(g_pommel)
    print(f"Unit_General triangles: {count_scene_triangles()}")
    export_fbx_and_blend("Unit_General")


if __name__ == "__main__":
    build_terrain()
    build_city_gate()
    build_flag("Wei", (0.08, 0.11, 0.20, 1.0), (0.82, 0.68, 0.36, 1.0))
    build_flag("Shu", (0.48, 0.10, 0.09, 1.0), (0.90, 0.74, 0.36, 1.0))
    build_barricade_juma()
    build_decor_battle_armor()
    build_decor_fallen_flag()
    build_units()
    print("=== ALL 13 BLENDER 3D MODELS AND SANDY TERRAIN LAYOUT GENERATED SUCCESSFULLY ===")
