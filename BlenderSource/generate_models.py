import bpy
import bmesh
import json
import math
import os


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


def add_sphere(name, radius, loc_xyz, mat, parent=None, scale_xyz=(1, 1, 1)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=14, ring_count=10, radius=radius, location=loc_xyz)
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
# 1. WINDING MOUNTAIN ROAD + HIGH CLIFF AMBUSH + CENTRAL GATE PASS + JIANGE
# ==============================================================================
def road_y(x):
    """Winding S-curve road Y(x) in Blender XY ground plane (X from -40 left to +40 right)."""
    # Smoothly passes (0, 0) at the Central City Gate!
    if x < -2.0:
        # Winding Shu Mountain Road on left: strong S-curves for cliff ambushes
        t = (x + 2.0) / -28.0  # 0 at gate approach, 1 at x=-30
        t_clamped = max(0.0, min(1.0, t))
        envelope = math.sin(math.pi * min(1.0, (x + 34.0) / 32.0)) if x > -34.0 else 0.0
        return 6.8 * math.sin(t_clamped * 2.1 * math.pi) * max(0.25, envelope)
    elif x <= 3.0:
        return 0.0
    else:
        # Inner fortress -> winding narrow Jiange cliff pass on right
        t = (x - 3.0) / 33.0
        return 4.6 * math.sin(t * 1.65 * math.pi)


def build_terrain():
    clear_scene()
    root = add_marker("Terrain_JiangePass_Root", (0, 0, 0))

    mat_road = make_mat("Mat_MountainRoad", (0.44, 0.35, 0.23, 1.0), 0.02, 0.92)
    mat_cliff = make_mat("Mat_CliffRock", (0.25, 0.24, 0.22, 1.0), 0.05, 0.88)
    mat_grass = make_mat("Mat_ShuPineGrass", (0.18, 0.28, 0.16, 1.0), 0.02, 0.85)
    mat_plat = make_mat("Mat_AmbushPlatform", (0.36, 0.31, 0.25, 1.0), 0.08, 0.80)
    mat_wall = make_mat("Mat_FortressStone", (0.31, 0.30, 0.32, 1.0), 0.12, 0.78)
    mat_wood = make_mat("Mat_AncientTimber", (0.28, 0.17, 0.09, 1.0), 0.05, 0.82)
    mat_roof = make_mat("Mat_DarkTileRoof", (0.14, 0.16, 0.19, 1.0), 0.20, 0.65)
    mat_tent = make_mat("Mat_WeiCampTent", (0.18, 0.22, 0.32, 1.0), 0.08, 0.78)

    # High-ground ambush platform definitions: (x, y, z_height, radius)
    mountain_ambush_platforms = [
        (-25.0, road_y(-25.0) + 5.6, 3.8, 2.7),
        (-20.0, road_y(-20.0) - 5.6, 3.8, 2.7),
        (-15.5, road_y(-15.5) + 5.8, 4.0, 2.7),
        (-11.0, road_y(-11.0) - 5.5, 4.0, 2.7),
        (-7.0,  road_y(-7.0)  + 5.4, 3.8, 2.6),
        (-4.5,  road_y(-4.5)  - 5.4, 3.8, 2.6),
    ]

    jiange_ambush_platforms = [
        (17.5, road_y(17.5) + 5.2, 3.6, 2.5),
        (22.0, road_y(22.0) - 5.2, 3.6, 2.5),
        (27.0, road_y(27.0) + 5.2, 3.8, 2.5),
        (31.5, road_y(31.5) - 5.0, 3.8, 2.5),
    ]

    all_platforms = mountain_ambush_platforms + jiange_ambush_platforms

    nx, ny = 264, 132
    x_min, x_max = -42.0, 42.0
    y_min, y_max = -18.0, 18.0

    verts = []
    vert_types = []  # 0=road, 1=cliff, 2=grass, 3=platform

    for iy in range(ny + 1):
        vy = y_min + (y_max - y_min) * (iy / ny)
        for ix in range(nx + 1):
            vx = x_min + (x_max - x_min) * (ix / nx)
            ry = road_y(vx)
            dist_road = abs(vy - ry)

            # Check if inside any flat high-cliff ambush platform
            in_plat = False
            plat_h = 0.0
            for px, py, pz, pr in all_platforms:
                d = math.hypot(vx - px, vy - py)
                if d <= pr:
                    in_plat = True
                    plat_h = pz
                    break

            if in_plat:
                vz = plat_h
                vtype = 3
            elif vx <= -30.5 and abs(vy) <= 8.5:
                # Cao Wei Camp flat assembly ground on far left
                vz = 0.0
                vtype = 0 if dist_road <= 3.5 else 2
            elif 2.2 <= vx <= 13.5 and dist_road <= 5.5:
                # Inner city courtyard flat area just behind City Gate
                vz = 0.0
                vtype = 0 if dist_road <= 2.4 else 2
            elif dist_road <= 2.35:
                # Flat compacted winding mountain road (zero bumps so units never clip!)
                vz = 0.0
                vtype = 0
            elif dist_road <= 4.1:
                # Smooth cliff slope transition from road edge up to mountain ridge
                t = (dist_road - 2.35) / (4.1 - 2.35)
                smooth_t = t * t * (3.0 - 2.0 * t)
                ridge_base = 3.7 if (vx < -2.5 or vx > 14.5) else 1.4
                undulation = 0.45 * math.sin(vx * 0.45) * math.cos(vy * 0.5)
                vz = smooth_t * max(0.5, ridge_base + undulation)
                vtype = 1
            else:
                # High mountain cliffs on Left (Shu Road) & Right (Jiange Canyon)
                if vx < -2.5:
                    base_h = 3.8 + 1.6 * min(1.0, (dist_road - 4.1) / 6.0)
                elif vx > 14.5:
                    base_h = 4.2 + 2.2 * min(1.0, (dist_road - 4.1) / 5.5)
                else:
                    base_h = 1.6 + 1.4 * min(1.0, (dist_road - 4.1) / 6.0)
                ridge_noise = 0.55 * math.sin(vx * 0.37 + 0.5) * math.cos(vy * 0.43)
                vz = max(0.8, base_h + ridge_noise)
                vtype = 2 if vz > 3.9 else 1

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

    # Add tiled world-space UV coordinates & Smooth Shading so HD textures render crisp without faceted sawtooth triangles!
    uv_layer = mesh.uv_layers.new(name="UVMap")
    for poly in mesh.polygons:
        poly.use_smooth = True
        for loop_idx in poly.loop_indices:
            v_idx = mesh.loops[loop_idx].vertex_index
            vx, vy, vz = verts[v_idx]
            uv_layer.data[loop_idx].uv = ((vx + 42.0) * 0.22, (vy + 18.0) * 0.22 + vz * 0.12)

    terrain_obj = bpy.data.objects.new("JiangeTerrainMesh", mesh)
    bpy.context.collection.objects.link(terrain_obj)
    terrain_obj.parent = root

    for m in (mat_road, mat_cliff, mat_grass, mat_plat):
        terrain_obj.data.materials.append(m)

    for poly, m_idx in zip(terrain_obj.data.polygons, face_mats):
        poly.material_index = m_idx

    # Build Ambush Platform Wooden Parapets & Support Pillars
    for idx, (px, py, pz, pr) in enumerate(all_platforms):
        plat_disc = add_cyl(f"AmbushDeck_{idx}", pr * 0.92, 0.24, (px, py, pz - 0.08), mat_plat, vertices=20, parent=root)
        # Support timber pillars into cliffside
        for ang in (0, 1.57, 3.14, 4.71):
            sx = px + math.cos(ang) * (pr * 0.72)
            sy = py + math.sin(ang) * (pr * 0.72)
            add_cyl(f"AmbushPillar_{idx}_{ang:.1f}", 0.14, pz, (sx, sy, pz * 0.5), mat_wood, vertices=8, parent=root)
        # Low wooden railing facing away/around edge
        add_box(f"AmbushRail_{idx}", (pr * 1.4, 0.14, 0.45), (px, py + (0.75 * pr if py < road_y(px) else -0.75 * pr), pz + 0.22), mat_wood, parent=root)

    # Build Central Flanking Fortress Stone Walls at X = 0 (leaving central gate gap |Y| <= 2.9m)
    # Include a continuous elevated stone battlement deck at Z = 5.20m across Gate & Walls so 2 Shu Generals + 14 Wall Soldiers stand on top!
    for side_idx, sign in enumerate((-1.0, 1.0)):
        wall_cy = sign * 10.4
        add_box(f"CentralCityWall_{side_idx}", (2.8, 14.8, 5.2), (0.0, wall_cy, 2.6), mat_wall, parent=root)
        for c in range(7):
            cy = sign * (4.2 + c * 1.95)
            add_box(f"WallMerlon_{side_idx}_{c}", (0.55, 0.95, 0.72), (-1.12, cy, 5.56), mat_wall, parent=root)

    # Gate Top Command Terraces flanking the central pavilion at Z = 5.25m (for the 2 Shu Generals on top of the City Gate!)
    add_box("GateTopDeck_N", (3.1, 2.4, 0.5), (0.0, 3.55, 5.00), mat_wall, parent=root)
    add_box("GateTopDeck_S", (3.1, 2.4, 0.5), (0.0, -3.55, 5.00), mat_wall, parent=root)

    # Build Cao Wei Military Camp on Far Left (X = -38 to -32)
    for ty in (-5.2, 5.2):
        add_cone(f"WeiTent_{ty:.0f}", 2.3, 0.15, 2.6, (-36.5, ty, 1.3), mat_tent, vertices=6, parent=root)
        add_cyl(f"WeiWatchtowerLeg_{ty:.0f}", 0.9, 3.4, (-32.0, ty * 0.9, 1.7), mat_wood, vertices=6, parent=root)
        add_cone(f"WeiWatchtowerRoof_{ty:.0f}", 1.5, 0.1, 1.1, (-32.0, ty * 0.9, 3.95), mat_roof, vertices=6, parent=root)
    # Camp wooden palisades
    add_box("WeiPalisade_N", (8.0, 0.35, 1.6), (-35.5, 8.2, 0.8), mat_wood, parent=root)
    add_box("WeiPalisade_S", (8.0, 0.35, 1.6), (-35.5, -8.2, 0.8), mat_wood, parent=root)

    # Build Jiange Final Pass Archway on Far Right (X = +36.5)
    jy = road_y(36.5)
    add_box("JiangeArch_PillarL", (1.6, 1.4, 5.4), (36.5, jy + 2.7, 2.7), mat_wall, parent=root)
    add_box("JiangeArch_PillarR", (1.6, 1.4, 5.4), (36.5, jy - 2.7, 2.7), mat_wall, parent=root)
    add_box("JiangeArch_Beam", (1.8, 7.2, 1.2), (36.5, jy, 5.6), mat_wood, parent=root)
    add_cone("JiangeArch_Roof", 4.6, 1.2, 1.6, (36.5, jy, 6.9), mat_roof, vertices=4, parent=root, rot_xyz=(0, 0, math.pi / 4))

    # Add Decorative Pine Trees on High Ridges (away from roads & platforms)
    mat_trunk = make_mat("Mat_PineTrunk", (0.24, 0.15, 0.08, 1.0), 0.0, 0.9)
    mat_pine = make_mat("Mat_PineNeedles", (0.11, 0.24, 0.13, 1.0), 0.0, 0.85)
    tree_coords = [(-28, 11), (-22, -12), (-14, 12.5), (-8, -11.5), (8, 10.5), (10, -10.5), (20, 12), (26, -12), (33, 11)]
    for ti, (tx, ty) in enumerate(tree_coords):
        tz = 4.2
        add_cyl(f"PineTrunk_{ti}", 0.22, 1.8, (tx, ty, tz + 0.8), mat_trunk, vertices=7, parent=root)
        add_cone(f"PineCrownA_{ti}", 1.3, 0.1, 1.9, (tx, ty, tz + 2.2), mat_pine, vertices=8, parent=root)
        add_cone(f"PineCrownB_{ti}", 1.0, 0.1, 1.6, (tx, ty, tz + 3.2), mat_pine, vertices=8, parent=root)

    # Create Exact Marker Child Empties & JSON Layout!
    road_waypoints = []
    num_wp = 40
    for i in range(num_wp + 1):
        wx = -35.0 + (71.5 * i / num_wp)  # -35.0 -> +36.5
        wy = road_y(wx)
        add_marker(f"Marker_RoadWP_{i:02d}", (wx, wy, 0.0), parent=root)
        road_waypoints.append({"x": round(wx, 3), "y": 0.0, "z": round(wy, 3)})

    add_marker("Marker_WeiCamp", (-35.5, road_y(-35.5), 0.0), parent=root)
    add_marker("Marker_CityGate", (0.0, 0.0, 0.0), parent=root)
    add_marker("Marker_JiangeExit", (36.5, road_y(36.5), 0.0), parent=root)

    m_ambush_json = []
    for i, (px, py, pz, pr) in enumerate(mountain_ambush_platforms):
        add_marker(f"Marker_MountainAmbush_{i}", (px, py, pz + 0.05), parent=root)
        m_ambush_json.append({"x": round(px, 3), "y": round(pz + 0.05, 3), "z": round(py, 3)})

    j_ambush_json = []
    for i, (px, py, pz, pr) in enumerate(jiange_ambush_platforms):
        add_marker(f"Marker_JiangeAmbush_{i}", (px, py, pz + 0.05), parent=root)
        j_ambush_json.append({"x": round(px, 3), "y": round(pz + 0.05, 3), "z": round(py, 3)})

    # 2 Hero Command Slots right ON TOP of the Central City Gate battlements!
    gate_top_heroes = [
        (-0.20, 3.55, 5.26),
        (-0.20, -3.55, 5.26),
    ]
    gate_hero_json = []
    for i, (hx, hy, hz) in enumerate(gate_top_heroes):
        add_marker(f"Marker_GateTopHero_{i}", (hx, hy, hz), parent=root)
        gate_hero_json.append({"x": round(hx, 3), "y": round(hz, 3), "z": round(hy, 3)})

    # 14 City Wall Battlement Defender Slots (7 North Wall + 7 South Wall at Z = 5.22m!)
    city_wall_slots = []
    for sign in (1.0, -1.0):
        for c in range(7):
            wy = sign * (5.1 + c * 1.75)
            city_wall_slots.append((-0.25, wy, 5.22))
    wall_slots_json = []
    for i, (wx, wy, wz) in enumerate(city_wall_slots):
        add_marker(f"Marker_CityWallSlot_{i:02d}", (wx, wy, wz), parent=root)
        wall_slots_json.append({"x": round(wx, 3), "y": round(wz, 3), "z": round(wy, 3)})

    # Ground Garrison Slots (Shu infantry/cavalry blocking inside inner city & Jiange pass AFTER gate breaks)
    ground_garrisons = [
        (8.5, road_y(8.5) + 1.1, 0.0),
        (8.5, road_y(8.5) - 1.1, 0.0),
        (12.5, road_y(12.5) + 1.0, 0.0),
        (12.5, road_y(12.5) - 1.0, 0.0),
        (19.5, road_y(19.5) + 1.0, 0.0),
        (19.5, road_y(19.5) - 1.0, 0.0),
        (25.0, road_y(25.0) + 1.0, 0.0),
        (25.0, road_y(25.0) - 1.0, 0.0),
        (30.5, road_y(30.5) + 0.9, 0.0),
        (33.5, road_y(33.5) - 0.8, 0.0),
    ]
    garrison_json = []
    for i, (gx, gy, gz) in enumerate(ground_garrisons):
        add_marker(f"Marker_GroundGarrison_{i:02d}", (gx, gy, gz), parent=root)
        garrison_json.append({"x": round(gx, 3), "y": 0.0, "z": round(gy, 3)})

    layout_data = {
        "weiCamp": {"x": -35.5, "y": 0.0, "z": round(road_y(-35.5), 3)},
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

    mat_stone = make_mat("Mat_GateStone", (0.33, 0.32, 0.34, 1.0), 0.1, 0.8)
    mat_door = make_mat("Mat_GateCrimsonDoor", (0.36, 0.11, 0.09, 1.0), 0.15, 0.65)
    mat_gold = make_mat("Mat_GateBronzeStud", (0.78, 0.62, 0.26, 1.0), 0.85, 0.32)
    mat_wood = make_mat("Mat_GateTimber", (0.28, 0.16, 0.09, 1.0), 0.05, 0.75)
    mat_roof = make_mat("Mat_GateRoofTile", (0.13, 0.15, 0.18, 1.0), 0.25, 0.6)

    # Left & Right Massive Stone Pillars (spanning road along Y: -2.8 to +2.8)
    add_box("GatePillar_L", (3.0, 1.7, 5.2), (0.0, 2.75, 2.6), mat_stone, parent=root)
    add_box("GatePillar_R", (3.0, 1.7, 5.2), (0.0, -2.75, 2.6), mat_stone, parent=root)
    add_box("GateUpperLintels", (3.0, 7.2, 1.5), (0.0, 0.0, 4.75), mat_stone, parent=root)

    # Gatehouse Watchtower Pavilion on top (Z = 5.5 -> 8.6)
    for py in (-2.4, -0.8, 0.8, 2.4):
        for px in (-0.9, 0.9):
            add_cyl(f"PavilionCol_{px:.1f}_{py:.1f}", 0.14, 1.8, (px, py, 6.4), mat_door, vertices=10, parent=root)
    add_box("PavilionCore", (1.5, 4.4, 1.5), (0.0, 0.0, 6.3), mat_wood, parent=root)
    add_cone("PavilionRoofLower", 4.2, 1.8, 1.1, (0.0, 0.0, 7.6), mat_roof, vertices=4, parent=root, rot_xyz=(0, 0, math.pi / 4))
    add_cone("PavilionRoofUpper", 3.1, 0.4, 1.0, (0.0, 0.0, 8.4), mat_roof, vertices=4, parent=root, rot_xyz=(0, 0, math.pi / 4))

    # Heavy Double Wooden Doors (GateDoor_L, GateDoor_R) hinged at inner pillar edges!
    door_l = add_box("GateDoor_L", (0.38, 1.88, 3.95), (-0.1, 0.95, 1.98), mat_door, parent=root)
    door_r = add_box("GateDoor_R", (0.38, 1.88, 3.95), (-0.1, -0.95, 1.98), mat_door, parent=root)
    for r in range(3):
        for c in range(2):
            add_sphere(f"StudL_{r}_{c}", 0.08, (-0.30, 0.45 + c * 0.9, 0.9 + r * 1.0), mat_gold, parent=door_l)
            add_sphere(f"StudR_{r}_{c}", 0.08, (-0.30, -0.45 - c * 0.9, 0.9 + r * 1.0), mat_gold, parent=door_r)

    # Pre-built Destructible Debris Chunks (for Gate Collapse physics/VFX)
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
    mat_pole = make_mat(f"Mat_Pole_{faction_name}", (0.26, 0.16, 0.08, 1.0), 0.1, 0.7)
    mat_bronze = make_mat(f"Mat_Bronze_{faction_name}", (0.80, 0.65, 0.28, 1.0), 0.88, 0.3)
    mat_cloth = make_mat(f"Mat_FlagCloth_{faction_name}", cloth_rgba, 0.05, 0.75)
    mat_trim = make_mat(f"Mat_FlagTrim_{faction_name}", accent_rgba, 0.6, 0.4)

    add_cyl("FlagBase", 0.32, 0.14, (0, 0, 0.07), mat_bronze, vertices=12, parent=root)
    add_cyl("FlagPole", 0.055, 3.2, (0, 0, 1.65), mat_pole, vertices=10, parent=root)
    add_cone("FlagSpearTip", 0.11, 0.0, 0.38, (0, 0, 3.42), mat_bronze, vertices=8, parent=root)
    add_cyl("FlagCrossbar", 0.04, 1.15, (0, 0, 2.98), mat_bronze, vertices=8, parent=root, rot_xyz=(math.pi / 2, 0, 0))

    # Banner cloth with clean UV plane so Unity applies flag_wei.png / flag_shu.png!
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
# 4. FIVE TROOP TYPES + GENERAL MOUNTED MODEL (GROUND PIVOT AT Z = 0.0)
# ==============================================================================
def build_humanoid_soldier(root, armor_mat, trim_mat, skin_mat, base_z=0.0, scale=1.0):
    # Boots & Legs (touching Z = base_z exactly!)
    add_cyl("Leg_L", 0.085 * scale, 0.56 * scale, (0, 0.11 * scale, base_z + 0.28 * scale), armor_mat, vertices=10, parent=root)
    add_cyl("Leg_R", 0.085 * scale, 0.56 * scale, (0, -0.11 * scale, base_z + 0.28 * scale), armor_mat, vertices=10, parent=root)
    # Armored Torso & Lamellar Skirt
    add_cone("ArmorSkirt", 0.28 * scale, 0.20 * scale, 0.34 * scale, (0, 0, base_z + 0.62 * scale), trim_mat, vertices=12, parent=root)
    add_box("TorsoArmor", (0.28 * scale, 0.38 * scale, 0.46 * scale), (0, 0, base_z + 0.96 * scale), armor_mat, parent=root)
    # Pauldrons
    add_sphere("Pauldron_L", 0.13 * scale, (0, 0.24 * scale, base_z + 1.12 * scale), trim_mat, parent=root)
    add_sphere("Pauldron_R", 0.13 * scale, (0, -0.24 * scale, base_z + 1.12 * scale), trim_mat, parent=root)
    # Head & Helmet
    add_sphere("Head", 0.135 * scale, (0.02 * scale, 0, base_z + 1.33 * scale), skin_mat, parent=root)
    add_cone("Helmet", 0.165 * scale, 0.03 * scale, 0.22 * scale, (0, 0, base_z + 1.44 * scale), trim_mat, vertices=12, parent=root)


def build_horse(root, coat_mat, armor_mat, scale=1.0):
    # 4 Horse Legs touching Z = 0.0 exactly!
    leg_h = 0.68 * scale
    for lx, ly, nm in [
        (0.36 * scale, 0.15 * scale, "Leg_FL"),
        (0.36 * scale, -0.15 * scale, "Leg_FR"),
        (-0.36 * scale, 0.15 * scale, "Leg_RL"),
        (-0.36 * scale, -0.15 * scale, "Leg_RR"),
    ]:
        add_cyl(nm, 0.065 * scale, leg_h, (lx, ly, leg_h * 0.5), coat_mat, vertices=8, parent=root)
    # Barrel Body
    add_sphere("HorseBody", 0.34 * scale, (0, 0, 0.82 * scale), coat_mat, parent=root, scale_xyz=(1.75, 0.85, 0.92))
    add_box("HorseSaddle", (0.44 * scale, 0.48 * scale, 0.18 * scale), (-0.02 * scale, 0, 1.06 * scale), armor_mat, parent=root)
    # Neck & Head facing +X forward!
    add_cyl("HorseNeck", 0.13 * scale, 0.52 * scale, (0.48 * scale, 0, 1.12 * scale), coat_mat, vertices=10, parent=root, rot_xyz=(0, 0.55, 0))
    add_box("HorseHead", (0.34 * scale, 0.18 * scale, 0.20 * scale), (0.68 * scale, 0, 1.32 * scale), coat_mat, parent=root, rot_xyz=(0, 0.35, 0))
    add_box("HorseChamfron", (0.28 * scale, 0.20 * scale, 0.10 * scale), (0.72 * scale, 0, 1.37 * scale), armor_mat, parent=root, rot_xyz=(0, 0.35, 0))
    add_cone("HorseTail", 0.09 * scale, 0.02 * scale, 0.52 * scale, (-0.64 * scale, 0, 0.78 * scale), coat_mat, vertices=8, parent=root, rot_xyz=(0, -0.45, 0))


def get_unit_mats():
    return (
        make_mat("Mat_UnitIron", (0.34, 0.36, 0.40, 1.0), 0.78, 0.36),
        make_mat("Mat_UnitBronze", (0.74, 0.58, 0.26, 1.0), 0.82, 0.34),
        make_mat("Mat_UnitSkin", (0.78, 0.60, 0.46, 1.0), 0.0, 0.75),
        make_mat("Mat_UnitWood", (0.32, 0.19, 0.09, 1.0), 0.05, 0.78),
        make_mat("Mat_BladeSteel", (0.78, 0.81, 0.85, 1.0), 0.92, 0.22),
        make_mat("Mat_TasselRed", (0.68, 0.12, 0.10, 1.0), 0.1, 0.65),
        make_mat("Mat_HorseBay", (0.33, 0.18, 0.10, 1.0), 0.05, 0.72),
        make_mat("Mat_HorseHero", (0.82, 0.80, 0.76, 1.0), 0.08, 0.65),
    )


def build_units():
    # 1) Unit_Shield (盾兵 - HP 200)
    clear_scene()
    mat_iron, mat_bronze, mat_skin, mat_wood, mat_steel, mat_crimson, mat_horse_bay, mat_horse_white = get_unit_mats()
    root = add_marker("Unit_Shield_Root", (0, 0, 0))
    build_humanoid_soldier(root, mat_iron, mat_bronze, mat_skin)
    shield = add_box("TowerShield", (0.10, 0.62, 1.02), (0.30, 0.16, 0.76), mat_wood, parent=root)
    add_box("ShieldRim", (0.12, 0.66, 0.10), (0.30, 0.16, 1.24), mat_iron, parent=root)
    add_sphere("ShieldBoss", 0.11, (0.35, 0.16, 0.78), mat_bronze, parent=root)
    weapon = add_marker("WeaponArm", (0.14, -0.26, 0.92), parent=root)
    add_box("BroadSword", (0.68, 0.05, 0.09), (0.32, 0, 0.04), mat_steel, parent=weapon)
    export_fbx_and_blend("Unit_Shield")

    # 2) Unit_Spearman (枪兵 - HP 150)
    clear_scene()
    mat_iron, mat_bronze, mat_skin, mat_wood, mat_steel, mat_crimson, mat_horse_bay, mat_horse_white = get_unit_mats()
    root = add_marker("Unit_Spearman_Root", (0, 0, 0))
    build_humanoid_soldier(root, mat_iron, mat_crimson, mat_skin)
    weapon = add_marker("WeaponArm", (0.05, -0.22, 0.92), parent=root)
    add_cyl("LongSpearShaft", 0.032, 2.35, (0.65, 0, 0.05), mat_wood, vertices=8, parent=weapon, rot_xyz=(0, math.pi / 2, 0))
    add_cone("SpearTassel", 0.08, 0.03, 0.18, (1.68, 0, 0.05), mat_crimson, vertices=8, parent=weapon, rot_xyz=(0, math.pi / 2, 0))
    add_cone("SpearTip", 0.065, 0.0, 0.34, (1.92, 0, 0.05), mat_steel, vertices=8, parent=weapon, rot_xyz=(0, math.pi / 2, 0))
    export_fbx_and_blend("Unit_Spearman")

    # 3) Unit_Archer (弓兵 - HP 80)
    clear_scene()
    mat_iron, mat_bronze, mat_skin, mat_wood, mat_steel, mat_crimson, mat_horse_bay, mat_horse_white = get_unit_mats()
    root = add_marker("Unit_Archer_Root", (0, 0, 0))
    build_humanoid_soldier(root, mat_wood, mat_bronze, mat_skin)
    add_cyl("BackQuiver", 0.08, 0.55, (-0.18, 0.10, 1.02), mat_wood, vertices=8, parent=root, rot_xyz=(0.25, 0, 0))
    weapon = add_marker("WeaponArm", (0.26, 0.0, 0.98), parent=root)
    add_cyl("CompositeBowUpper", 0.028, 0.55, (0.10, 0, 0.24), mat_bronze, vertices=8, parent=weapon, rot_xyz=(0, -0.32, 0))
    add_cyl("CompositeBowLower", 0.028, 0.55, (0.10, 0, -0.24), mat_bronze, vertices=8, parent=weapon, rot_xyz=(0, 0.32, 0))
    add_cyl("ArrowLoaded", 0.018, 0.72, (0.18, 0, 0.0), mat_wood, vertices=6, parent=weapon, rot_xyz=(0, math.pi / 2, 0))
    export_fbx_and_blend("Unit_Archer")

    # 4) Unit_Cavalry (骑兵 - HP 100)
    clear_scene()
    mat_iron, mat_bronze, mat_skin, mat_wood, mat_steel, mat_crimson, mat_horse_bay, mat_horse_white = get_unit_mats()
    root = add_marker("Unit_Cavalry_Root", (0, 0, 0))
    build_horse(root, mat_horse_bay, mat_iron, scale=1.0)
    build_humanoid_soldier(root, mat_iron, mat_bronze, mat_skin, base_z=0.88, scale=0.88)
    weapon = add_marker("WeaponArm", (0.10, -0.26, 1.72), parent=root)
    add_cyl("CavalryLance", 0.032, 2.25, (0.62, 0, 0.0), mat_wood, vertices=8, parent=weapon, rot_xyz=(0, math.pi / 2, 0))
    add_cone("CavalryBlade", 0.07, 0.0, 0.36, (1.86, 0, 0.0), mat_steel, vertices=8, parent=weapon, rot_xyz=(0, math.pi / 2, 0))
    export_fbx_and_blend("Unit_Cavalry")

    # 5) Unit_SiegeRam (器械/攻城冲车 - HP 1000, hits City Gate 2000 dmg x 10)
    clear_scene()
    mat_iron, mat_bronze, mat_skin, mat_wood, mat_steel, mat_crimson, mat_horse_bay, mat_horse_white = get_unit_mats()
    root = add_marker("Unit_SiegeRam_Root", (0, 0, 0))
    wheel_r = 0.38
    for wi, (wx, wy) in enumerate([(0.88, 0.76), (0.88, -0.76), (-0.88, 0.76), (-0.88, -0.76)]):
        add_cyl(f"Wheel_{wi}", wheel_r, 0.16, (wx, wy, wheel_r), mat_wood, vertices=14, parent=root, rot_xyz=(math.pi / 2, 0, 0))
        add_cyl(f"WheelHub_{wi}", 0.12, 0.20, (wx, wy, wheel_r), mat_iron, vertices=10, parent=root, rot_xyz=(math.pi / 2, 0, 0))
    # Chassis & Protective Pitched Timber Roof
    add_box("RamChassis", (2.45, 1.38, 0.22), (0, 0, 0.44), mat_wood, parent=root)
    for px in (-0.95, 0.0, 0.95):
        for py in (-0.58, 0.58):
            add_box(f"RamPost_{px:.1f}_{py:.1f}", (0.14, 0.14, 1.15), (px, py, 1.10), mat_wood, parent=root)
    add_box("RamRoof_L", (2.65, 0.98, 0.12), (0, 0.38, 1.88), mat_wood, parent=root, rot_xyz=(-0.58, 0, 0))
    add_box("RamRoof_R", (2.65, 0.98, 0.12), (0, -0.38, 1.88), mat_wood, parent=root, rot_xyz=(0.58, 0, 0))
    add_box("RamRoofRidge", (2.70, 0.18, 0.18), (0, 0, 2.16), mat_iron, parent=root)

    # Swinging Battering Ram Log (`RamLog` child pivot so Unity swings it forward!)
    ram_pivot = add_marker("RamLog", (0.0, 0.0, 1.05), parent=root)
    add_cyl("RamTimberBeam", 0.21, 2.85, (0.22, 0, 0), mat_wood, vertices=12, parent=ram_pivot, rot_xyz=(0, math.pi / 2, 0))
    add_cone("RamIronHead", 0.27, 0.10, 0.52, (1.82, 0, 0), mat_iron, vertices=12, parent=ram_pivot, rot_xyz=(0, math.pi / 2, 0))
    export_fbx_and_blend("Unit_SiegeRam")

    # 6) Unit_General (大将 - HP 2000, Heroic Mounted Commander with Twin Back Flags!)
    clear_scene()
    mat_iron, mat_bronze, mat_skin, mat_wood, mat_steel, mat_crimson, mat_horse_bay, mat_horse_white = get_unit_mats()
    root = add_marker("Unit_General_Root", (0, 0, 0))
    build_horse(root, mat_horse_white, mat_bronze, scale=1.24)
    build_humanoid_soldier(root, mat_bronze, mat_crimson, mat_skin, base_z=1.08, scale=1.06)
    # Heroic Flowing Cape & Twin Command Back Pennons ("靠旗")
    add_box("GeneralCape", (0.08, 0.52, 0.82), (-0.28, 0, 1.78), mat_crimson, parent=root, rot_xyz=(0, -0.32, 0))
    for sign, nm in [(1, "BackFlag_L"), (-1, "BackFlag_R")]:
        add_cyl(nm, 0.025, 1.05, (-0.22, sign * 0.18, 2.55), mat_bronze, vertices=6, parent=root, rot_xyz=(sign * 0.25, -0.2, 0))
        add_box(nm + "_Cloth", (0.26, 0.03, 0.38), (-0.34, sign * 0.28, 2.82), mat_crimson, parent=root)
    weapon = add_marker("WeaponArm", (0.15, -0.34, 2.08), parent=root)
    add_cyl("HeroGlaiveShaft", 0.04, 2.65, (0.65, 0, 0), mat_wood, vertices=10, parent=weapon, rot_xyz=(0, math.pi / 2, 0))
    add_box("HeroCrescentBlade", (0.72, 0.04, 0.22), (2.15, 0, 0.05), mat_steel, parent=weapon)
    export_fbx_and_blend("Unit_General")


if __name__ == "__main__":
    build_terrain()
    build_city_gate()
    build_flag("Wei", (0.08, 0.11, 0.20, 1.0), (0.82, 0.68, 0.36, 1.0))
    build_flag("Shu", (0.48, 0.10, 0.09, 1.0), (0.90, 0.74, 0.36, 1.0))
    build_units()
    print("=== ALL 10 BLENDER 3D MODELS AND TERRAIN LAYOUT GENERATED SUCCESSFULLY ===")
